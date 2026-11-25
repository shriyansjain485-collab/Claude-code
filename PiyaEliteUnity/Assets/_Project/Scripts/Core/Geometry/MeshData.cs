// Engine-neutral mesh buffers in build space (feet, right-handed). UVs are in metres so tiled materials keep real-world scale.
using System;
using System.Collections.Generic;
using PiyaElite.Core.Math3;

namespace PiyaElite.Core.Geometry
{
    public static class Units
    {
        public const double FT = 0.3048;   // feet -> metres
    }

    public sealed class MeshData
    {
        public readonly List<V3> Pos = new List<V3>();
        public readonly List<V3> Nrm = new List<V3>();
        public readonly List<V2> Uv = new List<V2>();
        public readonly List<List<int>> Slots = new List<List<int>>();   // triangle lists per material slot

        public int VertexCount => Pos.Count;
        public int TriangleCount { get { int n = 0; foreach (var s in Slots) n += s.Count / 3; return n; } }

        public List<int> Slot(int i) { while (Slots.Count <= i) Slots.Add(new List<int>()); return Slots[i]; }

        public int V(V3 p, V3 n, V2 uv) { Pos.Add(p); Nrm.Add(n); Uv.Add(uv); return Pos.Count - 1; }
        public void Tri(int a, int b, int c, int slot = 0) { var s = Slot(slot); s.Add(a); s.Add(b); s.Add(c); }

        /// <summary>Adds a triangle whose front faces <paramref name="outward"/> (CCW seen from the front, as in three.js).</summary>
        public void TriFacing(int a, int b, int c, V3 outward, int slot = 0)
        {
            var n = V3.Cross(Pos[b] - Pos[a], Pos[c] - Pos[a]);
            if (V3.Dot(n, outward) >= 0) Tri(a, b, c, slot); else Tri(a, c, b, slot);
        }

        /// <summary>Quad with a single flat normal; UVs projected on the two axes other than the dominant normal axis (metres).</summary>
        public void Quad(V3 p0, V3 p1, V3 p2, V3 p3, V3 n, int slot = 0)
        {
            int ax = DominantAxis(n);
            int a = V(p0, n, Project(p0, ax)), b = V(p1, n, Project(p1, ax)), c = V(p2, n, Project(p2, ax)), d = V(p3, n, Project(p3, ax));
            TriFacing(a, b, c, n, slot); TriFacing(a, c, d, n, slot);
        }

        public static int DominantAxis(V3 n)
        {
            double x = Math.Abs(n.x), y = Math.Abs(n.y), z = Math.Abs(n.z);
            return x >= y && x >= z ? 0 : y >= z ? 1 : 2;
        }

        public static V2 Project(V3 p, int axis)
        {
            switch (axis)
            {
                case 0: return new V2(p.z * Units.FT, p.y * Units.FT);
                case 1: return new V2(p.x * Units.FT, p.z * Units.FT);
                default: return new V2(p.x * Units.FT, p.y * Units.FT);
            }
        }

        /// <summary>Appends <paramref name="src"/> transformed by <paramref name="m"/>, remapping its slots.</summary>
        public void Append(MeshData src, M4 m, int[] slotMap)
        {
            int baseIdx = Pos.Count;
            bool mirror = m.Mirrors;
            for (int i = 0; i < src.Pos.Count; i++)
            {
                Pos.Add(m.Point(src.Pos[i]));
                Nrm.Add(m.Normal(src.Nrm[i]));
                Uv.Add(src.Uv[i]);
            }
            for (int s = 0; s < src.Slots.Count; s++)
            {
                var dst = Slot(slotMap != null && s < slotMap.Length ? slotMap[s] : s);
                var t = src.Slots[s];
                for (int i = 0; i < t.Count; i += 3)
                {
                    if (mirror) { dst.Add(baseIdx + t[i]); dst.Add(baseIdx + t[i + 2]); dst.Add(baseIdx + t[i + 1]); }
                    else { dst.Add(baseIdx + t[i]); dst.Add(baseIdx + t[i + 1]); dst.Add(baseIdx + t[i + 2]); }
                }
            }
        }

        /// <summary>Smooth vertex normals from indexed triangles (like computeVertexNormals on indexed geometry).</summary>
        public void ComputeSmoothNormals()
        {
            var acc = new V3[Pos.Count];
            foreach (var s in Slots)
                for (int i = 0; i < s.Count; i += 3)
                {
                    var n = V3.Cross(Pos[s[i + 1]] - Pos[s[i]], Pos[s[i + 2]] - Pos[s[i]]);
                    acc[s[i]] += n; acc[s[i + 1]] += n; acc[s[i + 2]] += n;
                }
            for (int i = 0; i < Pos.Count; i++) Nrm[i] = acc[i].Normalized;
        }

        public void Bounds(out V3 min, out V3 max)
        {
            min = new V3(double.MaxValue, double.MaxValue, double.MaxValue); max = -min;
            foreach (var p in Pos)
            {
                if (p.x < min.x) min.x = p.x; if (p.y < min.y) min.y = p.y; if (p.z < min.z) min.z = p.z;
                if (p.x > max.x) max.x = p.x; if (p.y > max.y) max.y = p.y; if (p.z > max.z) max.z = p.z;
            }
        }
    }

    /// <summary>Axis-aligned box in build space (feet).</summary>
    public struct Box
    {
        public double x0, y0, z0, x1, y1, z1;
        public Box(double x0, double y0, double z0, double x1, double y1, double z1)
        {
            this.x0 = Math.Min(x0, x1); this.x1 = Math.Max(x0, x1);
            this.y0 = Math.Min(y0, y1); this.y1 = Math.Max(y0, y1);
            this.z0 = Math.Min(z0, z1); this.z1 = Math.Max(z0, z1);
        }
        public V3 Min => new V3(x0, y0, z0);
        public V3 Max => new V3(x1, y1, z1);
        public V3 Center => new V3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2);
        public V3 Size => new V3(x1 - x0, y1 - y0, z1 - z0);
        public bool Valid => x1 - x0 > 1e-6 && y1 - y0 > 1e-6 && z1 - z0 > 1e-6;
    }

    /// <summary>A single flat quad with its outward normal (wall finish faces).</summary>
    public struct FaceQuad
    {
        public V3 a, b, c, d, n;
        public FaceQuad(V3 a, V3 b, V3 c, V3 d, V3 n) { this.a = a; this.b = b; this.c = c; this.d = d; this.n = n; }
    }
}
