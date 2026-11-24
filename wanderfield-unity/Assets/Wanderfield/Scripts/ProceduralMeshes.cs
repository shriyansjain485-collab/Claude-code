using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wanderfield
{
    /// <summary>Accumulates vertices for a mesh with several submeshes (one per material).</summary>
    public sealed class MeshBuilder
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector3> n = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int>[] subs;

        public MeshBuilder(int submeshes)
        {
            subs = new List<int>[submeshes];
            for (int i = 0; i < submeshes; i++) subs[i] = new List<int>();
        }

        public int Vert(Vector3 p, Vector3 nrm, Vector2 t) { v.Add(p); n.Add(nrm); uv.Add(t); return v.Count - 1; }
        public void Tri(int sub, int a, int b, int c) { subs[sub].Add(a); subs[sub].Add(b); subs[sub].Add(c); }

        /// <summary>Tapered cylinder from a to b with radial normals and wrapped UVs.</summary>
        public void Cylinder(int sub, Vector3 a, Vector3 b, float ra, float rb, int seg, float vScale = 0.5f)
        {
            Vector3 dir = (b - a).normalized;
            Vector3 side = Mathf.Abs(Vector3.Dot(dir, Vector3.up)) > 0.95f ? Vector3.right : Vector3.up;
            Vector3 x = Vector3.Cross(dir, side).normalized, z = Vector3.Cross(dir, x);
            float len = Vector3.Distance(a, b);
            int start = v.Count;
            for (int i = 0; i <= seg; i++)
            {
                float ang = i / (float)seg * Mathf.PI * 2f;
                Vector3 radial = x * Mathf.Cos(ang) + z * Mathf.Sin(ang);
                Vert(a + radial * ra, radial, new Vector2(i / (float)seg, 0));
                Vert(b + radial * rb, radial, new Vector2(i / (float)seg, len * vScale));
            }
            for (int i = 0; i < seg; i++)
            {
                int i0 = start + i * 2, i1 = i0 + 1, i2 = i0 + 2, i3 = i0 + 3;
                Tri(sub, i0, i2, i1);
                Tri(sub, i2, i3, i1);
            }
        }

        /// <summary>Double-sided quad. Both faces share one normal so foliage lights evenly from either side.</summary>
        public void Quad(int sub, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 normal,
                         Vector2 t0, Vector2 t1, Vector2 t2, Vector2 t3)
        {
            int a = Vert(p0, normal, t0), b = Vert(p1, normal, t1), c = Vert(p2, normal, t2), d = Vert(p3, normal, t3);
            Tri(sub, a, b, c); Tri(sub, a, c, d);
            int e = Vert(p0, normal, t0), f = Vert(p1, normal, t1), g = Vert(p2, normal, t2), h = Vert(p3, normal, t3);
            Tri(sub, e, g, f); Tri(sub, e, h, g);
        }

        /// <summary>Card centred at c, spanning ±right along U and ±up along V.</summary>
        public void Card(int sub, Vector3 c, Vector3 right, Vector3 up, Vector3 normal)
        {
            Quad(sub, c - right - up, c - right + up, c + right + up, c + right - up, normal,
                 new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
        }

        /// <summary>Flat-shaded tapered box (obelisks, pillars). Base centred at origin.</summary>
        public void Frustum(int sub, Vector3 baseCenter, float w0, float d0, float w1, float d1, float h)
        {
            Vector3[] lo =
            {
                baseCenter + new Vector3(-w0, 0, -d0), baseCenter + new Vector3(w0, 0, -d0),
                baseCenter + new Vector3(w0, 0, d0), baseCenter + new Vector3(-w0, 0, d0)
            };
            Vector3[] hi =
            {
                baseCenter + new Vector3(-w1, h, -d1), baseCenter + new Vector3(w1, h, -d1),
                baseCenter + new Vector3(w1, h, d1), baseCenter + new Vector3(-w1, h, d1)
            };
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                Vector3 nrm = Vector3.Cross(hi[i] - lo[i], lo[j] - lo[i]).normalized;
                float uw = Vector3.Distance(lo[i], lo[j]) * 0.5f;
                int a = Vert(lo[i], nrm, new Vector2(0, 0)), b = Vert(hi[i], nrm, new Vector2(0, h * 0.5f));
                int c = Vert(hi[j], nrm, new Vector2(uw, h * 0.5f)), d = Vert(lo[j], nrm, new Vector2(uw, 0));
                Tri(sub, a, b, c); Tri(sub, a, c, d);
            }
            int t0 = Vert(hi[0], Vector3.up, new Vector2(0, 0)), t1 = Vert(hi[1], Vector3.up, new Vector2(1, 0));
            int t2 = Vert(hi[2], Vector3.up, new Vector2(1, 1)), t3 = Vert(hi[3], Vector3.up, new Vector2(0, 1));
            Tri(sub, t0, t2, t1); Tri(sub, t0, t3, t2);
        }

        /// <summary>Triangular prism roof along X: width (X), depth (Z), ridge height above base.</summary>
        public void Roof(int sub, Vector3 baseCenter, float width, float depth, float height, float overhang)
        {
            float w = width * 0.5f + overhang, d = depth * 0.5f + overhang;
            Vector3 o = baseCenter;
            Vector3 ridgeA = o + new Vector3(-w, height, 0), ridgeB = o + new Vector3(w, height, 0);
            Vector3 fa = o + new Vector3(-w, 0, -d), fb = o + new Vector3(w, 0, -d);
            Vector3 ba = o + new Vector3(-w, 0, d), bb = o + new Vector3(w, 0, d);
            float slope = Mathf.Sqrt(d * d + height * height) * 0.5f;
            Vector3 nf = Vector3.Cross(ridgeA - fa, fb - fa).normalized;
            Vector3 nb = Vector3.Cross(bb - ba, ridgeA - ba).normalized;
            Quad(sub, fa, ridgeA, ridgeB, fb, nf, new Vector2(0, 0), new Vector2(0, slope), new Vector2(w, slope), new Vector2(w, 0));
            Quad(sub, bb, ridgeB, ridgeA, ba, nb, new Vector2(0, 0), new Vector2(0, slope), new Vector2(w, slope), new Vector2(w, 0));
            // gables
            int a = Vert(fa, Vector3.left, new Vector2(0, 0)), b = Vert(ba, Vector3.left, new Vector2(d, 0)), c = Vert(ridgeA, Vector3.left, new Vector2(d * 0.5f, height * 0.5f));
            Tri(sub, a, b, c);
            a = Vert(fb, Vector3.right, new Vector2(0, 0)); b = Vert(bb, Vector3.right, new Vector2(d, 0)); c = Vert(ridgeB, Vector3.right, new Vector2(d * 0.5f, height * 0.5f));
            Tri(sub, a, c, b);
        }

        /// <summary>Noise-displaced icosphere for rocks. Normals are recalculated at build.</summary>
        public void Blob(int sub, Vector3 center, Vector3 radii, int subdiv, float roughness, int seed)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            Vector3[] baseV =
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            foreach (var bv in baseV) verts.Add(bv.normalized);
            int[] f =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            tris.AddRange(f);
            for (int s = 0; s < subdiv; s++)
            {
                var cache = new Dictionary<long, int>();
                var nt = new List<int>();
                int Mid(int i, int j)
                {
                    long key = i < j ? ((long)i << 32) | (uint)j : ((long)j << 32) | (uint)i;
                    if (cache.TryGetValue(key, out int idx)) return idx;
                    verts.Add(((verts[i] + verts[j]) * 0.5f).normalized);
                    cache[key] = verts.Count - 1;
                    return verts.Count - 1;
                }
                for (int k = 0; k < tris.Count; k += 3)
                {
                    int a = tris[k], b = tris[k + 1], c = tris[k + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    nt.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                tris = nt;
            }
            var noise = new Simplex(new Rng((uint)seed));
            int start = v.Count;
            foreach (var p in verts)
            {
                float d = 1f + roughness * (noise.Eval(p.x * 1.4f + p.z * 0.6f, p.y * 1.4f - p.z * 0.8f) * 0.7f
                                           + noise.Eval(p.x * 3.1f - p.y, p.z * 3.1f + p.y) * 0.3f);
                var q = Vector3.Scale(p * d, radii);
                if (q.y < -radii.y * 0.35f) q.y = -radii.y * 0.35f; // flatten the buried base
                Vert(center + q, p, new Vector2(q.x + q.z, q.y) * 0.5f);
            }
            for (int k = 0; k < tris.Count; k += 3) Tri(sub, start + tris[k], start + tris[k + 1], start + tris[k + 2]);
        }

        public Mesh Build(string name, bool recalcNormals = false)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(0, uv);
            m.subMeshCount = subs.Length;
            for (int i = 0; i < subs.Length; i++) m.SetTriangles(subs[i], i);
            if (recalcNormals) m.RecalculateNormals();
            m.RecalculateBounds();
            m.RecalculateTangents();
            return m;
        }
    }

    /// <summary>Tree, plant and rock meshes. Submesh 0 = bark/solid, submesh 1 = foliage.</summary>
    public static class ProceduralMeshes
    {
        static Vector3 RandDir(Rng r)
        {
            float z = r.Range(-1f, 1f), a = r.Range(0, Mathf.PI * 2), s = Mathf.Sqrt(1 - z * z);
            return new Vector3(s * Mathf.Cos(a), z, s * Mathf.Sin(a));
        }

        static void FoliageCard(MeshBuilder mb, int sub, Rng r, Vector3 pos, Vector3 center, float size, float upBias)
        {
            Vector3 f = RandDir(r);
            Vector3 right = Vector3.Cross(f, Vector3.up);
            if (right.sqrMagnitude < 0.01f) right = Vector3.right;
            right.Normalize();
            Vector3 up = Vector3.Cross(right, f).normalized;
            Vector3 nrm = Vector3.Lerp((pos - center).normalized, Vector3.up, upBias).normalized;
            mb.Card(sub, pos, right * size * 0.5f, up * size * 0.5f, nrm);
        }

        public static Mesh Broadleaf(int seed, float scale = 1f)
        {
            var r = new Rng((uint)seed);
            var mb = new MeshBuilder(2);
            float h = r.Range(5.5f, 7.5f) * scale;
            Vector3 mid = new Vector3(r.Range(-0.25f, 0.25f), h * 0.5f, r.Range(-0.25f, 0.25f));
            Vector3 top = mid + new Vector3(r.Range(-0.4f, 0.4f), h * 0.5f, r.Range(-0.4f, 0.4f));
            mb.Cylinder(0, new Vector3(0, -0.4f, 0), mid, 0.42f * scale, 0.28f * scale, 9);
            mb.Cylinder(0, mid, top, 0.28f * scale, 0.12f * scale, 8);
            var ends = new List<Vector3>();
            int nb = 5 + r.Int(3);
            for (int i = 0; i < nb; i++)
            {
                Vector3 s = Vector3.Lerp(mid, top, r.Range(0.05f, 0.7f));
                float a = i / (float)nb * Mathf.PI * 2 + r.Range(-0.3f, 0.3f);
                Vector3 d = new Vector3(Mathf.Cos(a), r.Range(0.35f, 0.85f), Mathf.Sin(a)).normalized;
                Vector3 e = s + d * r.Range(1.8f, 2.8f) * scale;
                mb.Cylinder(0, s, e, 0.13f * scale, 0.05f * scale, 5);
                ends.Add(e);
            }
            Vector3 c = top + Vector3.up * 0.2f * scale;
            Vector3 rad = new Vector3(3.1f, 2.4f, 3.1f) * scale;
            int cards = 54;
            for (int i = 0; i < cards; i++)
            {
                Vector3 p;
                if (i % 3 == 0) p = ends[r.Int(ends.Count)] + RandDir(r) * r.Range(0f, 1f) * scale;
                else p = c + Vector3.Scale(RandDir(r) * Mathf.Pow(r.Next(), 0.4f), rad);
                FoliageCard(mb, 1, r, p, c, r.Range(1.7f, 2.5f) * scale, 0.3f);
            }
            return mb.Build("Broadleaf" + seed);
        }

        public static Mesh Conifer(int seed, float scale = 1f)
        {
            var r = new Rng((uint)seed);
            var mb = new MeshBuilder(2);
            float h = r.Range(11f, 15f) * scale;
            mb.Cylinder(0, new Vector3(0, -0.4f, 0), new Vector3(0, h, 0), 0.4f * scale, 0.05f * scale, 8);
            float y = 1.8f * scale, layer = 0;
            while (y < h - 0.5f)
            {
                float t = (y - 1.8f * scale) / (h - 2.3f * scale);
                float R = Mathf.Lerp(3.3f, 0.55f, Mathf.Pow(t, 0.9f)) * scale * r.Range(0.9f, 1.1f);
                int k = 5 + Mathf.RoundToInt(R * 1.6f);
                for (int j = 0; j < k; j++)
                {
                    float a = j / (float)k * Mathf.PI * 2 + layer * 0.7f + r.Range(-0.2f, 0.2f);
                    Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Vector3 b = new Vector3(0, y, 0) + dir * 0.1f;
                    Vector3 tip = b + dir * R + Vector3.down * R * r.Range(0.25f, 0.45f);
                    Vector3 side = Vector3.Cross(Vector3.up, dir) * R * 0.32f;
                    Vector3 nrm = (dir * 0.45f + Vector3.up).normalized;
                    Vector3 center = (b + tip) * 0.5f;
                    mb.Card(1, center, (tip - b) * 0.5f, side, nrm);
                }
                y += Mathf.Lerp(0.85f, 0.5f, t) * scale;
                layer++;
            }
            for (int j = 0; j < 3; j++)
            {
                float a = j / 3f * Mathf.PI;
                Vector3 right = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.45f * scale;
                mb.Card(1, new Vector3(0, h - 0.2f, 0), Vector3.up * 0.8f * scale, right, Vector3.up);
            }
            return mb.Build("Conifer" + seed);
        }

        public static Mesh Palm(int seed)
        {
            var r = new Rng((uint)seed);
            var mb = new MeshBuilder(2);
            float h = r.Range(7f, 9.5f);
            float la = r.Range(0, Mathf.PI * 2);
            Vector3 lean = new Vector3(Mathf.Cos(la), 0, Mathf.Sin(la)) * r.Range(1.2f, 2.6f);
            Vector3 prev = new Vector3(0, -0.4f, 0);
            Vector3 top = Vector3.zero;
            int segs = 9;
            for (int i = 1; i <= segs; i++)
            {
                float t = i / (float)segs;
                Vector3 p = new Vector3(0, h * t, 0) + lean * t * t;
                mb.Cylinder(0, prev, p, Mathf.Lerp(0.3f, 0.2f, t - 1f / segs), Mathf.Lerp(0.3f, 0.2f, t), 7, 1.2f);
                prev = p; top = p;
            }
            int fronds = 9;
            for (int f = 0; f < fronds; f++)
            {
                float a = f / (float)fronds * Mathf.PI * 2 + r.Range(-0.2f, 0.2f);
                Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 side = Vector3.Cross(Vector3.up, dir) * 0.55f;
                float len = r.Range(3.4f, 4.4f), lift = r.Range(0.6f, 1.3f);
                const int n = 5;
                Vector3 Pt(int k) { float t = k / (float)n; return top + dir * len * t + Vector3.up * (Mathf.Sin(t * Mathf.PI * 0.7f) * lift - t * t * 2.4f); }
                for (int k = 0; k < n; k++)
                {
                    Vector3 p0 = Pt(k), p1 = Pt(k + 1);
                    float u0 = k / (float)n, u1 = (k + 1) / (float)n;
                    Vector3 nrm = Vector3.Cross(p1 - p0, side).normalized;
                    if (nrm.y < 0) nrm = -nrm;
                    mb.Quad(1, p0 - side, p0 + side, p1 + side, p1 - side, nrm,
                            new Vector2(u0, 0), new Vector2(u0, 1), new Vector2(u1, 1), new Vector2(u1, 0));
                }
            }
            return mb.Build("Palm" + seed);
        }

        public static Mesh Acacia(int seed)
        {
            var r = new Rng((uint)seed);
            var mb = new MeshBuilder(2);
            Vector3 fork = new Vector3(r.Range(-0.3f, 0.3f), 2.8f, r.Range(-0.3f, 0.3f));
            mb.Cylinder(0, new Vector3(0, -0.4f, 0), fork, 0.32f, 0.24f, 8);
            float canopyY = r.Range(5.2f, 6.2f);
            for (int i = 0; i < 3; i++)
            {
                float a = i / 3f * Mathf.PI * 2 + r.Range(-0.4f, 0.4f);
                Vector3 e = new Vector3(Mathf.Cos(a) * 2.2f, canopyY - 0.3f, Mathf.Sin(a) * 2.2f);
                mb.Cylinder(0, fork, e, 0.2f, 0.07f, 6);
            }
            for (int i = 0; i < 40; i++)
            {
                float a = r.Range(0, Mathf.PI * 2), d = Mathf.Sqrt(r.Next()) * 4.6f;
                Vector3 p = new Vector3(Mathf.Cos(a) * d, canopyY + r.Range(-0.35f, 0.35f), Mathf.Sin(a) * d);
                float ra = r.Range(0, Mathf.PI * 2);
                Vector3 right = new Vector3(Mathf.Cos(ra), r.Range(-0.15f, 0.15f), Mathf.Sin(ra)) * r.Range(0.9f, 1.3f);
                Vector3 fwd = Vector3.Cross(right, Vector3.up).normalized * right.magnitude;
                mb.Card(1, p, right, fwd + Vector3.up * r.Range(-0.2f, 0.2f), Vector3.up);
            }
            return mb.Build("Acacia" + seed);
        }

        public static Mesh JungleTree(int seed)
        {
            var r = new Rng((uint)seed);
            var mb = new MeshBuilder(2);
            float h = r.Range(13f, 17f);
            Vector3 top = new Vector3(r.Range(-0.6f, 0.6f), h, r.Range(-0.6f, 0.6f));
            mb.Cylinder(0, new Vector3(0, -0.5f, 0), top, 0.7f, 0.3f, 10, 0.3f);
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2 + r.Range(-0.3f, 0.3f);
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                mb.Cylinder(0, d * 1.6f + Vector3.down * 0.4f, new Vector3(0, 2.6f, 0) + d * 0.3f, 0.22f, 0.1f, 5);
            }
            Vector3 c = top + Vector3.up * 0.5f;
            Vector3 rad = new Vector3(5f, 2.8f, 5f);
            for (int i = 0; i < 72; i++)
            {
                Vector3 p = c + Vector3.Scale(RandDir(r) * Mathf.Pow(r.Next(), 0.35f), rad);
                FoliageCard(mb, 1, r, p, c, r.Range(2.2f, 3.2f), 0.35f);
            }
            for (int i = 0; i < 6; i++)
            {
                float a = r.Range(0, Mathf.PI * 2), d = r.Range(1.5f, 4f);
                Vector3 s = c + new Vector3(Mathf.Cos(a) * d, -1.2f, Mathf.Sin(a) * d);
                mb.Cylinder(0, s, s + Vector3.down * r.Range(3f, 7f), 0.05f, 0.03f, 4);
            }
            return mb.Build("Jungle" + seed);
        }

        public static Mesh DeadTree(int seed)
        {
            var r = new Rng((uint)seed);
            var mb = new MeshBuilder(1);
            float h = r.Range(5f, 7f);
            Vector3 top = new Vector3(r.Range(-0.5f, 0.5f), h, r.Range(-0.5f, 0.5f));
            mb.Cylinder(0, new Vector3(0, -0.4f, 0), top, 0.34f, 0.08f, 7);
            for (int i = 0; i < 6; i++)
            {
                Vector3 s = Vector3.Lerp(Vector3.zero, top, r.Range(0.35f, 0.9f));
                Vector3 d = new Vector3(r.Range(-1f, 1f), r.Range(0.3f, 1f), r.Range(-1f, 1f)).normalized;
                Vector3 e = s + d * r.Range(1.2f, 2.4f);
                mb.Cylinder(0, s, e, 0.1f, 0.03f, 5);
                Vector3 d2 = (d + new Vector3(r.Range(-0.8f, 0.8f), 0.3f, r.Range(-0.8f, 0.8f))).normalized;
                mb.Cylinder(0, e, e + d2 * r.Range(0.6f, 1.2f), 0.03f, 0.015f, 4);
            }
            return mb.Build("DeadTree" + seed);
        }

        public static Mesh Cactus(int seed)
        {
            var r = new Rng((uint)seed);
            var mb = new MeshBuilder(1);
            float h = r.Range(2.6f, 3.8f);
            mb.Cylinder(0, new Vector3(0, -0.3f, 0), new Vector3(0, h, 0), 0.34f, 0.3f, 12, 1f);
            mb.Blob(0, new Vector3(0, h, 0), new Vector3(0.3f, 0.22f, 0.3f), 1, 0f, seed);
            int arms = 1 + r.Int(2);
            for (int i = 0; i < arms; i++)
            {
                float side = i == 0 ? 1 : -1;
                float y = r.Range(0.9f, 1.6f);
                float a = r.Range(0, Mathf.PI * 2);
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * side;
                Vector3 elbow = new Vector3(0, y, 0) + d * 0.75f;
                mb.Cylinder(0, new Vector3(0, y, 0), elbow, 0.2f, 0.19f, 8, 1f);
                Vector3 tip = elbow + Vector3.up * r.Range(0.8f, 1.3f);
                mb.Cylinder(0, elbow - Vector3.up * 0.12f, tip, 0.19f, 0.17f, 8, 1f);
                mb.Blob(0, tip, new Vector3(0.17f, 0.13f, 0.17f), 1, 0f, seed + i);
            }
            return mb.Build("Cactus" + seed, false);
        }

        public static Mesh Bush(int seed)
        {
            var r = new Rng((uint)seed);
            var mb = new MeshBuilder(1);
            Vector3 c = new Vector3(0, 0.55f, 0);
            for (int i = 0; i < 20; i++)
            {
                Vector3 p = c + Vector3.Scale(RandDir(r) * Mathf.Pow(r.Next(), 0.5f), new Vector3(1.1f, 0.6f, 1.1f));
                FoliageCard(mb, 0, r, p, c, r.Range(0.9f, 1.4f), 0.4f);
            }
            return mb.Build("Bush" + seed);
        }

        public static Mesh Rock(int seed, Vector3 radii, float roughness = 0.28f)
        {
            var mb = new MeshBuilder(1);
            mb.Blob(0, Vector3.zero, radii, 2, roughness, seed);
            return mb.Build("Rock" + seed, true);
        }

        public static Mesh Crystal()
        {
            var mb = new MeshBuilder(1);
            Vector3 top = new Vector3(0, 0.6f, 0), bottom = new Vector3(0, -0.6f, 0);
            Vector3[] ring = new Vector3[6];
            for (int i = 0; i < 6; i++) { float a = i / 6f * Mathf.PI * 2; ring[i] = new Vector3(Mathf.Cos(a) * 0.28f, 0, Mathf.Sin(a) * 0.28f); }
            for (int i = 0; i < 6; i++)
            {
                Vector3 a = ring[i], b = ring[(i + 1) % 6];
                Vector3 n1 = Vector3.Cross(b - a, top - a).normalized;
                int i0 = mb.Vert(a, -n1, Vector2.zero), i1 = mb.Vert(b, -n1, Vector2.right), i2 = mb.Vert(top, -n1, Vector2.up);
                mb.Tri(0, i0, i2, i1);
                Vector3 n2 = Vector3.Cross(bottom - a, b - a).normalized;
                int j0 = mb.Vert(a, -n2, Vector2.zero), j1 = mb.Vert(b, -n2, Vector2.right), j2 = mb.Vert(bottom, -n2, Vector2.up);
                mb.Tri(0, j0, j1, j2);
            }
            return mb.Build("Crystal", true);
        }

        public static Mesh Obelisk()
        {
            var mb = new MeshBuilder(1);
            mb.Frustum(0, new Vector3(0, -0.5f, 0), 1.6f, 1.6f, 1.6f, 1.6f, 1.3f);
            mb.Frustum(0, new Vector3(0, 0.8f, 0), 0.9f, 0.9f, 0.55f, 0.55f, 10f);
            mb.Frustum(0, new Vector3(0, 10.8f, 0), 0.55f, 0.55f, 0.02f, 0.02f, 1.2f);
            return mb.Build("Obelisk");
        }

        public static Mesh RoofMesh(float width, float depth, float height)
        {
            var mb = new MeshBuilder(1);
            mb.Roof(0, Vector3.zero, width, depth, height, 0.45f);
            return mb.Build("Roof");
        }

        public static Mesh TentMesh()
        {
            var mb = new MeshBuilder(1);
            mb.Roof(0, Vector3.zero, 3.2f, 2.6f, 2.1f, 0f);
            return mb.Build("Tent");
        }

        public static Mesh Hull()
        {
            var mb = new MeshBuilder(1);
            const int ribs = 9;
            for (int i = 0; i < ribs; i++)
            {
                float t0 = i / (float)ribs, t1 = (i + 1) / (float)ribs;
                Vector3 P(float t, float side, float y)
                {
                    float width = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 2.2f + 0.2f;
                    return new Vector3(side * width * (0.35f + 0.65f * y), y * 2.2f - Mathf.Sin(t * Mathf.PI) * 0.4f, (t - 0.5f) * 11f);
                }
                foreach (float s in new[] { -1f, 1f })
                {
                    if (s > 0 && i > 5) continue; // a broken side
                    Vector3 a = P(t0, s, 0), b = P(t0, s, 1), c = P(t1, s, 1), d = P(t1, s, 0);
                    Vector3 nrm = Vector3.Cross(b - a, d - a).normalized * s;
                    mb.Quad(0, a, b, c, d, nrm, new Vector2(t0 * 4, 0), new Vector2(t0 * 4, 1), new Vector2(t1 * 4, 1), new Vector2(t1 * 4, 0));
                }
            }
            return mb.Build("Hull");
        }
    }
}
