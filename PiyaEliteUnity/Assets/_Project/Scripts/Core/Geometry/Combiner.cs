// Flattens a Node tree into merged batches (one mesh per combine group, one submesh per material) and kept objects,
// converting build space (feet, right-handed) into Unity space (metres, left-handed) on the way out.
using System;
using System.Collections.Generic;
using PiyaElite.Core.Math3;

namespace PiyaElite.Core.Geometry
{
    /// <summary>
    /// Handedness conversion. three.js is right-handed, Unity left-handed, both Y-up.
    /// Plan grid (x right, y down the drawing) -> three (X = x, Z = y) -> Unity (X = x, Z = -y).
    /// Seen in Unity's Top view (X right, Z up the screen) the plan therefore reads exactly like the drawing: not mirrored.
    /// A z-flip is a reflection, so triangle winding is reversed and rotations become q' = (-x, -y, z, w).
    /// </summary>
    public static class UnitySpace
    {
        public static V3 Point(V3 p) => new V3(p.x * Units.FT, p.y * Units.FT, -p.z * Units.FT);
        public static V3 Dir(V3 n) => new V3(n.x, n.y, -n.z);
        public static Q4 Rot(Q4 q) => new Q4(-q.x, -q.y, q.z, q.w);
        /// <summary>Yaw in radians (three, CCW seen from above) -> Unity Euler Y in degrees (CW seen from above).</summary>
        public static double YawDeg(double threeYaw) => -threeYaw * 180.0 / Math.PI;

        public static MeshData Mesh(MeshData src)
        {
            var m = new MeshData();
            for (int i = 0; i < src.Pos.Count; i++) m.V(Point(src.Pos[i]), Dir(src.Nrm[i]), src.Uv[i]);
            for (int s = 0; s < src.Slots.Count; s++)
            {
                var t = src.Slots[s]; var d = m.Slot(s);
                for (int i = 0; i < t.Count; i += 3) { d.Add(t[i]); d.Add(t[i + 2]); d.Add(t[i + 1]); }
            }
            return m;
        }
    }

    public sealed class Batch
    {
        public string Name;
        public readonly List<string> Mats = new List<string>();
        public MeshData Mesh = new MeshData();   // Unity space after Finish()
        public GiMode Gi;
        public bool Collider, CastShadows, ShadowOnly;
    }

    public sealed class KeptObject
    {
        public string Name, Tag;
        public NodeKind Kind;
        public V3 Pos;            // Unity space
        public Q4 Rot;            // Unity space
        public V3 Scale;
        public readonly List<Batch> Batches = new List<Batch>();
        public Dictionary<string, string> Meta;
    }

    public sealed class CombineResult
    {
        public readonly List<Batch> Batches = new List<Batch>();
        public readonly List<KeptObject> Objects = new List<KeptObject>();
        public int Triangles
        {
            get
            {
                int n = 0;
                foreach (var b in Batches) n += b.Mesh.TriangleCount;
                foreach (var o in Objects) foreach (var b in o.Batches) n += b.Mesh.TriangleCount;
                return n;
            }
        }
    }

    public static class Combiner
    {
        struct Inherit { public string Group; public GiMode Gi; public bool Collider, Shadows, ShadowOnly; }

        public static CombineResult Combine(Node root, string defaultGroup = "Misc")
        {
            var res = new CombineResult();
            var rootMap = new Dictionary<string, Batch>();
            Walk(root, M4.Identity, new Inherit { Group = defaultGroup, Gi = GiMode.Lightmaps, Shadows = true }, rootMap, res.Batches, res, V3.Zero, Q4.Identity, V3.One);
            for (int i = 0; i < res.Batches.Count; i++) res.Batches[i].Mesh = UnitySpace.Mesh(res.Batches[i].Mesh);
            foreach (var o in res.Objects) for (int i = 0; i < o.Batches.Count; i++) o.Batches[i].Mesh = UnitySpace.Mesh(o.Batches[i].Mesh);
            res.Batches.RemoveAll(b => b.Mesh.VertexCount == 0);
            return res;
        }

        static void Walk(Node n, M4 parent, Inherit inh, Dictionary<string, Batch> map, List<Batch> outList, CombineResult res, V3 wPos, Q4 wRot, V3 wScl)
        {
            if (n == null || !n.Visible) return;
            var local = n.Local;
            // world TRS (approximate composition, valid without shear) for kept objects
            var cPos = wPos + wRot.Rotate(V3.Mul(wScl, n.Pos));
            var cRot = wRot * n.Rot;
            var cScl = V3.Mul(wScl, n.Scale);
            var inherit = new Inherit
            {
                Group = n.Combine ?? inh.Group,
                Gi = n.Gi ?? inh.Gi,
                Collider = n.Collider ?? inh.Collider,
                Shadows = n.CastShadows ?? inh.Shadows,
                ShadowOnly = n.ShadowOnly ?? inh.ShadowOnly
            };

            if (n.Kind != NodeKind.Static && IsNewKeep(map))
            {
                var ko = new KeptObject
                {
                    Name = n.Name ?? n.Tag ?? "Object", Tag = n.Tag, Kind = n.Kind, Meta = n.Meta,
                    Pos = UnitySpace.Point(cPos), Rot = UnitySpace.Rot(cRot), Scale = cScl
                };
                if (n.Kind == NodeKind.Dynamic) inherit.Gi = GiMode.Probes;
                res.Objects.Add(ko);
                var kmap = new Dictionary<string, Batch> { [InKeep] = null };
                // children (and own mesh) are emitted relative to this node: local frame = identity
                EmitMesh(n, M4.Identity, inherit, kmap, ko.Batches);
                foreach (var c in n.Children) Walk(c, M4.Identity, inherit, kmap, ko.Batches, res, V3.Zero, Q4.Identity, V3.One);
                return;
            }

            var world = parent * local;
            EmitMesh(n, world, inherit, map, outList);
            foreach (var c in n.Children) Walk(c, world, inherit, map, outList, res, cPos, cRot, cScl);
        }

        // A kept node nested inside another kept node is merged into the outer one (single level of objects).
        const string InKeep = "__inKeep__";
        static bool IsNewKeep(Dictionary<string, Batch> map) => !map.ContainsKey(InKeep);

        static void EmitMesh(Node n, M4 world, Inherit inh, Dictionary<string, Batch> map, List<Batch> outList)
        {
            if (n.Mesh == null || n.Mesh.VertexCount == 0) return;
            string key = inh.Group + "|" + inh.Gi + "|" + inh.Collider + "|" + inh.Shadows + "|" + inh.ShadowOnly;
            if (!map.TryGetValue(key, out var b))
            {
                b = new Batch { Name = inh.Group, Gi = inh.Gi, Collider = inh.Collider, CastShadows = inh.Shadows, ShadowOnly = inh.ShadowOnly };
                map[key] = b; outList.Add(b);
            }
            var slotMap = new int[n.Mesh.Slots.Count];
            for (int s = 0; s < slotMap.Length; s++)
            {
                string mat = n.Mats == null || n.Mats.Length == 0 ? "default" : n.Mats[Math.Min(s, n.Mats.Length - 1)];
                int idx = b.Mats.IndexOf(mat);
                if (idx < 0) { b.Mats.Add(mat); idx = b.Mats.Count - 1; }
                slotMap[s] = idx;
            }
            b.Mesh.Append(n.Mesh, world, slotMap);
        }
    }
}
