using System.Collections.Generic;
using PiyaElite.Core.Geometry;
using PiyaElite.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PiyaElite.EditorTools
{
    /// <summary>Collects generated meshes into one .asset file (first mesh is the main asset, the rest are sub-assets).</summary>
    public sealed class MeshAssetSink
    {
        readonly string path;
        Mesh main;
        public int Count { get; private set; }

        public MeshAssetSink(string assetPath)
        {
            path = assetPath;
            ProjectPaths.Ensure(System.IO.Path.GetDirectoryName(assetPath).Replace('\\', '/'));
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
        }

        public void Add(Mesh m)
        {
            if (main == null) { main = m; AssetDatabase.CreateAsset(m, path); }
            else AssetDatabase.AddObjectToAsset(m, main);
            Count++;
        }
    }

    public static class MeshWriter
    {
        public const StaticEditorFlags InteriorStatic = StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;
        public const StaticEditorFlags ProbeLitStatic = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;
        public const StaticEditorFlags InstancedStatic = StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;

        /// <summary>Core mesh (already in Unity space) -> UnityEngine.Mesh.</summary>
        public static Mesh ToMesh(MeshData m, string name, bool lightmapUVs)
        {
            int n = m.VertexCount;
            var mesh = new Mesh { name = name };
            if (n > 65000) mesh.indexFormat = IndexFormat.UInt32;
            var v = new Vector3[n]; var nr = new Vector3[n]; var uv = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                var p = m.Pos[i]; var q = m.Nrm[i]; var t = m.Uv[i];
                v[i] = new Vector3((float)p.x, (float)p.y, (float)p.z);
                nr[i] = new Vector3((float)q.x, (float)q.y, (float)q.z);
                uv[i] = new Vector2((float)t.x, (float)t.y);
            }
            mesh.vertices = v; mesh.normals = nr; mesh.uv = uv;
            mesh.subMeshCount = Mathf.Max(1, m.Slots.Count);
            for (int s = 0; s < m.Slots.Count; s++) mesh.SetTriangles(m.Slots[s], s, false);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            if (lightmapUVs)
            {
                UnwrapParam.SetDefaults(out var up);
                up.packMargin = 4f / 1024f;
                Unwrapping.GenerateSecondaryUVSet(mesh, up);
            }
            return mesh;
        }

        /// <summary>Finds or creates a nested child by "A/B/C" path.</summary>
        public static Transform EnsurePath(Transform root, string path)
        {
            var t = root;
            foreach (var part in path.Split('/'))
            {
                if (string.IsNullOrEmpty(part)) continue;
                var c = t.Find(part);
                if (c == null) { c = new GameObject(part).transform; c.SetParent(t, false); }
                t = c;
            }
            return t;
        }

        /// <summary>Creates a renderer object for a batch under <paramref name="parent"/>.</summary>
        public static GameObject EmitBatch(Batch b, Transform parent, string name, MeshAssetSink sink, bool staticInterior)
        {
            bool lightmapped = b.Gi == GiMode.Lightmaps && staticInterior;
            var mesh = ToMesh(b.Mesh, name, lightmapped);
            sink.Add(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = MaterialLibrary.Get(b.Mats);
            r.shadowCastingMode = b.ShadowOnly ? ShadowCastingMode.ShadowsOnly : b.CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveGI = lightmapped ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes;
            if (b.Collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            GameObjectUtility.SetStaticEditorFlags(go, lightmapped ? InteriorStatic : ProbeLitStatic);
            return go;
        }

        /// <summary>Emits a combine result under <paramref name="root"/>: batches by group path, kept objects under "Objects".</summary>
        public static void Emit(CombineResult res, Transform root, MeshAssetSink sink, bool staticInterior)
        {
            var names = new Dictionary<string, int>();
            foreach (var b in res.Batches)
            {
                int slash = b.Name.LastIndexOf('/');
                var parent = slash > 0 ? EnsurePath(root, b.Name.Substring(0, slash)) : root;
                string leaf = slash > 0 ? b.Name.Substring(slash + 1) : b.Name;
                names[b.Name] = names.TryGetValue(b.Name, out int k) ? k + 1 : 1;
                if (names[b.Name] > 1) leaf += $" ({names[b.Name]})";
                if (b.Gi == GiMode.Probes && staticInterior) leaf += " [probe lit]";
                EmitBatch(b, parent, leaf, sink, staticInterior);
            }
            if (res.Objects.Count == 0) return;
            var objects = EnsurePath(root, "Objects");
            foreach (var o in res.Objects)
            {
                var go = new GameObject(o.Name);
                go.transform.SetParent(objects, false);
                go.transform.localPosition = new Vector3((float)o.Pos.x, (float)o.Pos.y, (float)o.Pos.z);
                go.transform.localRotation = new Quaternion((float)o.Rot.x, (float)o.Rot.y, (float)o.Rot.z, (float)o.Rot.w);
                go.transform.localScale = new Vector3((float)o.Scale.x, (float)o.Scale.y, (float)o.Scale.z);
                bool dynamic = o.Kind == NodeKind.Dynamic;
                for (int i = 0; i < o.Batches.Count; i++)
                {
                    var child = EmitBatch(o.Batches[i], go.transform, o.Batches.Count == 1 ? o.Name + "_Mesh" : $"{o.Name}_Mesh{i}", sink, staticInterior && !dynamic);
                    if (dynamic) GameObjectUtility.SetStaticEditorFlags(child, 0);
                }
                if (!string.IsNullOrEmpty(o.Tag) || o.Meta != null)
                {
                    var role = go.AddComponent<GeneratedRole>();
                    role.role = o.Tag;
                    if (o.Meta != null) foreach (var kv in o.Meta) role.Set(kv.Key, kv.Value);
                }
                if (!dynamic && staticInterior) GameObjectUtility.SetStaticEditorFlags(go, InteriorStatic);
            }
        }

        /// <summary>Unity-space point from a Core V3 already converted with UnitySpace.</summary>
        public static Vector3 V(PiyaElite.Core.Math3.V3 p) => new Vector3((float)p.x, (float)p.y, (float)p.z);
    }
}
