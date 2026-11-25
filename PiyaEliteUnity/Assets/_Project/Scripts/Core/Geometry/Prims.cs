// Primitive generators equivalent to the three.js geometries index.html uses. All in build space (feet), centred like three.js.
using System;
using System.Collections.Generic;
using PiyaElite.Core.Math3;

namespace PiyaElite.Core.Geometry
{
    public static class Prims
    {
        static readonly Dictionary<string, MeshData> cache = new Dictionary<string, MeshData>();

        static MeshData Cached(string key, Func<MeshData> make)
        {
            if (!cache.TryGetValue(key, out var m)) { m = make(); cache[key] = m; }
            return m;
        }

        public static void ClearCache() => cache.Clear();

        // ---------------------------------------------------------------- boxes
        /// <summary>Merged axis-aligned boxes (boxes() in index.html). UVs are world-scale in metres.</summary>
        public static MeshData Boxes(IEnumerable<Box> boxes)
        {
            var m = new MeshData();
            foreach (var b in boxes) AddBox(m, b, 0);
            return m;
        }

        public static void AddBox(MeshData m, Box b, int slot, bool skipBottom = false, bool skipTop = false)
        {
            if (!b.Valid) return;
            V3 p000 = new V3(b.x0, b.y0, b.z0), p100 = new V3(b.x1, b.y0, b.z0), p110 = new V3(b.x1, b.y1, b.z0), p010 = new V3(b.x0, b.y1, b.z0);
            V3 p001 = new V3(b.x0, b.y0, b.z1), p101 = new V3(b.x1, b.y0, b.z1), p111 = new V3(b.x1, b.y1, b.z1), p011 = new V3(b.x0, b.y1, b.z1);
            m.Quad(p100, p110, p111, p101, new V3(1, 0, 0), slot);
            m.Quad(p000, p001, p011, p010, new V3(-1, 0, 0), slot);
            if (!skipTop) m.Quad(p010, p011, p111, p110, new V3(0, 1, 0), slot);
            if (!skipBottom) m.Quad(p000, p100, p101, p001, new V3(0, -1, 0), slot);
            m.Quad(p001, p101, p111, p011, new V3(0, 0, 1), slot);
            m.Quad(p000, p010, p110, p100, new V3(0, 0, -1), slot);
        }

        /// <summary>Single centred box (BoxGeometry).</summary>
        public static MeshData Box(double w, double h, double d) =>
            Cached($"box{w:0.####},{h:0.####},{d:0.####}", () => Boxes(new[] { new Box(-w / 2, -h / 2, -d / 2, w / 2, h / 2, d / 2) }));

        // ---------------------------------------------------------------- bevelled box (RoundedBoxGeometry stand-in)
        /// <summary>Centred box with smoothly shaded chamfered edges of radius r (softens furniture like RBG() in index.html).</summary>
        public static MeshData BevelBox(double w, double h, double d, double r = 0.07)
        {
            r = Math.Min(r, Math.Min(w, Math.Min(h, d)) / 2.2);
            if (r < 0.01) return Box(w, h, d);
            return Cached($"bevel{w:0.####},{h:0.####},{d:0.####},{r:0.####}", () =>
            {
                var m = new MeshData();
                var half = new V3(w / 2, h / 2, d / 2);
                var inner = new V3(w / 2 - r, h / 2 - r, d / 2 - r);
                V3 Ax(int a, double s) { var v = V3.Zero; v[a] = s; return v; }
                // point on face (a,sa) at the inner extent of the other axes
                V3 P(int a, double sa, int b, double sb, int c, double sc, int onFace)
                {
                    var p = V3.Zero;
                    p[a] = sa * (onFace == a ? half[a] : inner[a]);
                    p[b] = sb * (onFace == b ? half[b] : inner[b]);
                    p[c] = sc * (onFace == c ? half[c] : inner[c]);
                    return p;
                }
                int Vx(V3 p, V3 n) => m.V(p, n, MeshData.Project(p, MeshData.DominantAxis(n)));
                // 6 faces
                for (int a = 0; a < 3; a++)
                    foreach (double sa in new[] { -1.0, 1.0 })
                    {
                        int b = (a + 1) % 3, c = (a + 2) % 3; var n = Ax(a, sa);
                        int v0 = Vx(P(a, sa, b, -1, c, -1, a), n), v1 = Vx(P(a, sa, b, 1, c, -1, a), n), v2 = Vx(P(a, sa, b, 1, c, 1, a), n), v3 = Vx(P(a, sa, b, -1, c, 1, a), n);
                        m.TriFacing(v0, v1, v2, n); m.TriFacing(v0, v2, v3, n);
                    }
                // 12 edges
                for (int c = 0; c < 3; c++)
                {
                    int a = (c + 1) % 3, b = (c + 2) % 3;
                    foreach (double sa in new[] { -1.0, 1.0 })
                        foreach (double sb in new[] { -1.0, 1.0 })
                        {
                            V3 na = Ax(a, sa), nb = Ax(b, sb), outw = (na + nb).Normalized;
                            int v0 = Vx(P(a, sa, b, sb, c, -1, a), na), v1 = Vx(P(a, sa, b, sb, c, 1, a), na), v2 = Vx(P(a, sa, b, sb, c, 1, b), nb), v3 = Vx(P(a, sa, b, sb, c, -1, b), nb);
                            m.TriFacing(v0, v1, v2, outw); m.TriFacing(v0, v2, v3, outw);
                        }
                }
                // 8 corners
                foreach (double sx in new[] { -1.0, 1.0 })
                    foreach (double sy in new[] { -1.0, 1.0 })
                        foreach (double sz in new[] { -1.0, 1.0 })
                        {
                            var outw = new V3(sx, sy, sz).Normalized;
                            int v0 = Vx(P(0, sx, 1, sy, 2, sz, 0), Ax(0, sx)), v1 = Vx(P(0, sx, 1, sy, 2, sz, 1), Ax(1, sy)), v2 = Vx(P(0, sx, 1, sy, 2, sz, 2), Ax(2, sz));
                            m.TriFacing(v0, v1, v2, outw);
                        }
                return m;
            });
        }

        /// <summary>Merged bevelled boxes (rboxes() in index.html).</summary>
        public static MeshData BevelBoxes(IEnumerable<Box> boxes, double r)
        {
            var m = new MeshData();
            foreach (var b in boxes)
            {
                if (!b.Valid) continue;
                var s = b.Size;
                m.Append(BevelBox(s.x, s.y, s.z, r), M4.TRS(b.Center, Q4.Identity, V3.One), null);
            }
            return m;
        }

        // ---------------------------------------------------------------- cylinder / cone
        public static MeshData Cylinder(double rt, double rb, double h, int seg = 20, bool open = false, double thetaStart = 0, double thetaLength = MathX.TAU)
        {
            return Cached($"cyl{rt:0.####},{rb:0.####},{h:0.####},{seg},{open},{thetaStart:0.###},{thetaLength:0.###}", () =>
            {
                var m = new MeshData();
                double slope = (rb - rt) / h;
                var rows = new int[2, seg + 1];
                for (int y = 0; y <= 1; y++)
                {
                    double r = y == 0 ? rt : rb, py = y == 0 ? h / 2 : -h / 2;
                    for (int x = 0; x <= seg; x++)
                    {
                        double u = (double)x / seg, th = thetaStart + u * thetaLength, sin = Math.Sin(th), cos = Math.Cos(th);
                        var p = new V3(r * sin, py, r * cos);
                        var n = new V3(sin, slope, cos).Normalized;
                        double circ = Math.Max(rt, rb) * thetaLength * Units.FT;
                        rows[y, x] = m.V(p, n, new V2(u * circ, (h / 2 - py) * Units.FT));
                    }
                }
                for (int x = 0; x < seg; x++)
                {
                    int a = rows[0, x], b = rows[1, x], c = rows[1, x + 1], d = rows[0, x + 1];
                    var outw = (m.Pos[a] + m.Pos[c]) * 0.5; outw.y = 0;
                    if (outw.Length < 1e-9) outw = m.Nrm[a];
                    m.TriFacing(a, b, d, outw); m.TriFacing(b, c, d, outw);
                }
                if (!open)
                {
                    if (rt > 0) Cap(m, rt, h / 2, seg, thetaStart, thetaLength, 1);
                    if (rb > 0) Cap(m, rb, -h / 2, seg, thetaStart, thetaLength, -1);
                }
                return m;
            });
        }

        static void Cap(MeshData m, double r, double y, int seg, double ts, double tl, int sign)
        {
            var n = new V3(0, sign, 0);
            int c = m.V(new V3(0, y, 0), n, new V2(0, 0));
            int prev = -1;
            for (int x = 0; x <= seg; x++)
            {
                double th = ts + (double)x / seg * tl;
                var p = new V3(r * Math.Sin(th), y, r * Math.Cos(th));
                int v = m.V(p, n, new V2(p.x * Units.FT, p.z * Units.FT));
                if (prev >= 0) m.TriFacing(c, prev, v, n);
                prev = v;
            }
        }

        public static MeshData Cone(double r, double h, int seg = 16, bool open = false) => Cylinder(0, r, h, seg, open);

        // ---------------------------------------------------------------- sphere (SphereGeometry)
        public static MeshData Sphere(double r, int ws = 16, int hs = 12, double phiStart = 0, double phiLength = MathX.TAU, double thetaStart = 0, double thetaLength = Math.PI)
        {
            return Cached($"sph{r:0.####},{ws},{hs},{phiStart:0.###},{phiLength:0.###},{thetaStart:0.###},{thetaLength:0.###}", () =>
            {
                var m = new MeshData();
                var grid = new int[hs + 1, ws + 1];
                for (int iy = 0; iy <= hs; iy++)
                {
                    double v = (double)iy / hs;
                    for (int ix = 0; ix <= ws; ix++)
                    {
                        double u = (double)ix / ws;
                        var p = new V3(-r * Math.Cos(phiStart + u * phiLength) * Math.Sin(thetaStart + v * thetaLength), r * Math.Cos(thetaStart + v * thetaLength), r * Math.Sin(phiStart + u * phiLength) * Math.Sin(thetaStart + v * thetaLength));
                        grid[iy, ix] = m.V(p, p.Normalized, new V2(u, 1 - v));
                    }
                }
                double thetaEnd = Math.Min(thetaStart + thetaLength, Math.PI);
                for (int iy = 0; iy < hs; iy++)
                    for (int ix = 0; ix < ws; ix++)
                    {
                        int a = grid[iy, ix + 1], b = grid[iy, ix], c = grid[iy + 1, ix], d = grid[iy + 1, ix + 1];
                        if (iy != 0 || thetaStart > 0) m.Tri(a, b, d);
                        if (iy != hs - 1 || thetaEnd < Math.PI) m.Tri(b, c, d);
                    }
                return m;
            });
        }

        // ---------------------------------------------------------------- polyhedra
        public static MeshData Icosahedron(double r, int detail)
        {
            return Cached($"ico{r:0.####},{detail}", () =>
            {
                double t = (1 + Math.Sqrt(5)) / 2;
                var v = new[] { new V3(-1, t, 0), new V3(1, t, 0), new V3(-1, -t, 0), new V3(1, -t, 0), new V3(0, -1, t), new V3(0, 1, t), new V3(0, -1, -t), new V3(0, 1, -t), new V3(t, 0, -1), new V3(t, 0, 1), new V3(-t, 0, -1), new V3(-t, 0, 1) };
                int[] idx = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
                return Polyhedron(v, idx, r, detail);
            });
        }

        public static MeshData Octahedron(double r) => Cached($"oct{r:0.####}", () =>
            Polyhedron(new[] { new V3(1, 0, 0), new V3(-1, 0, 0), new V3(0, 1, 0), new V3(0, -1, 0), new V3(0, 0, 1), new V3(0, 0, -1) },
                       new[] { 0, 2, 4, 0, 4, 3, 0, 3, 5, 0, 5, 2, 1, 2, 5, 1, 5, 3, 1, 3, 4, 1, 4, 2 }, r, 0));

        static MeshData Polyhedron(V3[] verts, int[] idx, double r, int detail)
        {
            var m = new MeshData();
            int cols = detail + 1;
            for (int f = 0; f < idx.Length; f += 3)
            {
                V3 a = verts[idx[f]].Normalized, b = verts[idx[f + 1]].Normalized, c = verts[idx[f + 2]].Normalized;
                var grid = new V3[cols + 1][];
                for (int i = 0; i <= cols; i++)
                {
                    grid[i] = new V3[cols - i + 1];
                    V3 aj = V3.Lerp(a, c, (double)i / cols), bj = V3.Lerp(b, c, (double)i / cols);
                    int rows = cols - i;
                    for (int j = 0; j <= rows; j++) grid[i][j] = rows == 0 ? aj : V3.Lerp(aj, bj, (double)j / rows);
                }
                for (int i = 0; i < cols; i++)
                    for (int j = 0; j < 2 * (cols - i) - 1; j++)
                    {
                        int k = j / 2; V3 p, q, s;
                        if (j % 2 == 0) { p = grid[i][k + 1]; q = grid[i + 1][k]; s = grid[i][k]; }
                        else { p = grid[i][k + 1]; q = grid[i + 1][k + 1]; s = grid[i + 1][k]; }
                        p = p.Normalized * r; q = q.Normalized * r; s = s.Normalized * r;
                        var fn = V3.Cross(q - p, s - p).Normalized;
                        var outw = (p + q + s).Normalized;
                        V3 np = detail == 0 ? fn : p.Normalized, nq = detail == 0 ? fn : q.Normalized, ns = detail == 0 ? fn : s.Normalized;
                        int va = m.V(p, np, Sph(p)), vb = m.V(q, nq, Sph(q)), vc = m.V(s, ns, Sph(s));
                        m.TriFacing(va, vb, vc, outw);
                    }
            }
            return m;
        }

        static V2 Sph(V3 p) { var n = p.Normalized; return new V2(Math.Atan2(n.z, n.x) / MathX.TAU + 0.5, Math.Asin(MathX.Clamp(n.y, -1, 1)) / Math.PI + 0.5); }

        // ---------------------------------------------------------------- torus / torus knot
        public static MeshData Torus(double R, double tube, int radialSeg = 8, int tubularSeg = 24, double arc = MathX.TAU)
        {
            return Cached($"tor{R:0.####},{tube:0.####},{radialSeg},{tubularSeg},{arc:0.###}", () =>
            {
                var m = new MeshData();
                var g = new int[radialSeg + 1, tubularSeg + 1];
                for (int j = 0; j <= radialSeg; j++)
                    for (int i = 0; i <= tubularSeg; i++)
                    {
                        double u = (double)i / tubularSeg * arc, v = (double)j / radialSeg * MathX.TAU;
                        var p = new V3((R + tube * Math.Cos(v)) * Math.Cos(u), (R + tube * Math.Cos(v)) * Math.Sin(u), tube * Math.Sin(v));
                        var c = new V3(R * Math.Cos(u), R * Math.Sin(u), 0);
                        g[j, i] = m.V(p, (p - c).Normalized, new V2((double)i / tubularSeg, (double)j / radialSeg));
                    }
                for (int j = 1; j <= radialSeg; j++)
                    for (int i = 1; i <= tubularSeg; i++)
                    {
                        int a = g[j, i - 1], b = g[j - 1, i - 1], c = g[j - 1, i], d = g[j, i];
                        m.Tri(a, b, d); m.Tri(b, c, d);
                    }
                return m;
            });
        }

        public static MeshData TorusKnot(double radius, double tube, int tubularSeg, int radialSeg, int p, int q)
        {
            return Cached($"knot{radius:0.###},{tube:0.###},{tubularSeg},{radialSeg},{p},{q}", () =>
            {
                var m = new MeshData();
                V3 Curve(double u)
                {
                    double cu = Math.Cos(u), su = Math.Sin(u), quOverP = (double)q / p * u, cs = Math.Cos(quOverP);
                    return new V3(radius * (2 + cs) * 0.5 * cu, radius * (2 + cs) * su * 0.5, radius * Math.Sin(quOverP) * 0.5);
                }
                var g = new int[tubularSeg + 1, radialSeg + 1];
                for (int i = 0; i <= tubularSeg; i++)
                {
                    double u = (double)i / tubularSeg * p * MathX.TAU;
                    V3 P1 = Curve(u), P2 = Curve(u + 0.01), T = P2 - P1, N = P2 + P1, B = V3.Cross(T, N).Normalized;
                    N = V3.Cross(B, T).Normalized;
                    for (int j = 0; j <= radialSeg; j++)
                    {
                        double v = (double)j / radialSeg * MathX.TAU, cx = -tube * Math.Cos(v), cy = tube * Math.Sin(v);
                        var pos = P1 + N * cx + B * cy;
                        g[i, j] = m.V(pos, (pos - P1).Normalized, new V2((double)i / tubularSeg, (double)j / radialSeg));
                    }
                }
                for (int j = 1; j <= tubularSeg; j++)
                    for (int i = 1; i <= radialSeg; i++)
                    {
                        int a = g[j - 1, i - 1], b = g[j, i - 1], c = g[j, i], d = g[j - 1, i];
                        m.Tri(a, b, d); m.Tri(b, c, d);
                    }
                return m;
            });
        }

        // ---------------------------------------------------------------- planes
        /// <summary>PlaneGeometry: in the XY plane facing +Z.</summary>
        public static MeshData Plane(double w, double h, int sx = 1, int sy = 1)
        {
            return Cached($"pl{w:0.####},{h:0.####},{sx},{sy}", () =>
            {
                var m = new MeshData();
                var g = new int[sy + 1, sx + 1];
                for (int iy = 0; iy <= sy; iy++)
                    for (int ix = 0; ix <= sx; ix++)
                        g[iy, ix] = m.V(new V3(ix * w / sx - w / 2, -(iy * h / sy - h / 2), 0), new V3(0, 0, 1), new V2((double)ix / sx, 1 - (double)iy / sy));
                for (int iy = 0; iy < sy; iy++)
                    for (int ix = 0; ix < sx; ix++)
                    {
                        int a = g[iy, ix], b = g[iy + 1, ix], c = g[iy + 1, ix + 1], d = g[iy, ix + 1];
                        m.Tri(a, b, d); m.Tri(b, c, d);
                    }
                return m;
            });
        }

        /// <summary>CircleGeometry in the XY plane facing +Z.</summary>
        public static MeshData Circle(double r, int seg = 32) => Cached($"circ{r:0.####},{seg}", () =>
        {
            var m = new MeshData(); var n = new V3(0, 0, 1);
            int c = m.V(V3.Zero, n, new V2(0.5, 0.5));
            int prev = -1;
            for (int i = 0; i <= seg; i++)
            {
                double a = (double)i / seg * MathX.TAU; var p = new V3(r * Math.Cos(a), r * Math.Sin(a), 0);
                int v = m.V(p, n, new V2(p.x / (2 * r) + 0.5, p.y / (2 * r) + 0.5));
                if (prev >= 0) m.TriFacing(c, prev, v, n);
                prev = v;
            }
            return m;
        });

        /// <summary>Pleated curtain: PlaneGeometry(len, hgt, folds*6, 1) with z = sin(...)*amp, smooth normals.</summary>
        public static MeshData Pleat(double len, double hgt, double amp, int folds)
        {
            return Cached($"pleat{len:0.###},{hgt:0.###},{amp:0.###},{folds}", () =>
            {
                var src = Plane(len, hgt, folds * 6, 1);
                var m = new MeshData();
                for (int i = 0; i < src.Pos.Count; i++)
                {
                    var p = src.Pos[i];
                    p.z = Math.Sin((p.x / len + 0.5) * folds * MathX.TAU) * amp;
                    m.V(p, src.Nrm[i], new V2((p.x + len / 2) * Units.FT, (p.y + hgt / 2) * Units.FT));
                }
                foreach (var s in src.Slots) m.Slot(0).AddRange(s);
                m.ComputeSmoothNormals();
                return m;
            });
        }

        // ---------------------------------------------------------------- horizontal shapes (XZ plane, Y up)
        /// <summary>Flat polygon facing up at height y (ShapeGeometry rotated flat). Points are (x, z).</summary>
        public static MeshData FlatPoly(IList<V2> poly, double y)
        {
            var m = new MeshData();
            var tris = EarClip.Triangulate(poly);
            var n = V3.Up; var idx = new int[poly.Count];
            for (int i = 0; i < poly.Count; i++) idx[i] = m.V(new V3(poly[i].x, y, poly[i].y), n, new V2(poly[i].x * Units.FT, poly[i].y * Units.FT));
            for (int i = 0; i < tris.Count; i += 3) m.TriFacing(idx[tris[i]], idx[tris[i + 1]], idx[tris[i + 2]], n);
            return m;
        }

        /// <summary>Extruded outline from y0 to y0+h: slot 0 = caps, slot 1 = sides (ExtrudeGeometry stood up).</summary>
        public static MeshData Prism(IList<V2> poly, double y0, double h, bool bottomCap = false)
        {
            var m = new MeshData();
            var tris = EarClip.Triangulate(poly);
            var top = new int[poly.Count]; var up = V3.Up;
            for (int i = 0; i < poly.Count; i++) top[i] = m.V(new V3(poly[i].x, y0 + h, poly[i].y), up, new V2(poly[i].x * Units.FT, poly[i].y * Units.FT));
            for (int i = 0; i < tris.Count; i += 3) m.TriFacing(top[tris[i]], top[tris[i + 1]], top[tris[i + 2]], up, 0);
            if (bottomCap)
            {
                var bot = new int[poly.Count]; var dn = new V3(0, -1, 0);
                for (int i = 0; i < poly.Count; i++) bot[i] = m.V(new V3(poly[i].x, y0, poly[i].y), dn, new V2(poly[i].x * Units.FT, poly[i].y * Units.FT));
                for (int i = 0; i < tris.Count; i += 3) m.TriFacing(bot[tris[i]], bot[tris[i + 1]], bot[tris[i + 2]], dn, 0);
            }
            double sign = EarClip.SignedArea(poly) > 0 ? 1 : -1;   // CCW in (x,z) => outward normal is (dz,-dx) * sign
            double run = 0;
            for (int i = 0; i < poly.Count; i++)
            {
                var a = poly[i]; var b = poly[(i + 1) % poly.Count];
                double dx = b.x - a.x, dz = b.y - a.y, len = Math.Sqrt(dx * dx + dz * dz);
                if (len < 1e-9) continue;
                var n = new V3(dz * sign, 0, -dx * sign).Normalized;
                // ensure outward: test against polygon centroid
                var mid = new V3((a.x + b.x) / 2, 0, (a.y + b.y) / 2);
                var c = EarClip.Centroid(poly);
                if (V3.Dot(n, mid - new V3(c.x, 0, c.y)) < 0) n = -n;
                int v0 = m.V(new V3(a.x, y0, a.y), n, new V2(run * Units.FT, 0)), v1 = m.V(new V3(b.x, y0, b.y), n, new V2((run + len) * Units.FT, 0));
                int v2 = m.V(new V3(b.x, y0 + h, b.y), n, new V2((run + len) * Units.FT, h * Units.FT)), v3 = m.V(new V3(a.x, y0 + h, a.y), n, new V2(run * Units.FT, h * Units.FT));
                m.TriFacing(v0, v1, v2, n, 1); m.TriFacing(v0, v2, v3, n, 1);
                run += len;
            }
            return m;
        }

        /// <summary>Flat ellipse (or elliptical ring when inner radii are given) facing up at y.</summary>
        public static MeshData Ellipse(double rx, double rz, double y, double irx = 0, double irz = 0, int seg = 64)
        {
            var m = new MeshData(); var n = V3.Up;
            if (irx <= 0)
            {
                int c = m.V(new V3(0, y, 0), n, new V2(0, 0)); int prev = -1;
                for (int i = 0; i <= seg; i++)
                {
                    double a = (double)i / seg * MathX.TAU; var p = new V3(rx * Math.Cos(a), y, rz * Math.Sin(a));
                    int v = m.V(p, n, new V2(p.x * Units.FT, p.z * Units.FT));
                    if (prev >= 0) m.TriFacing(c, prev, v, n); prev = v;
                }
                return m;
            }
            int po = -1, pi = -1;
            for (int i = 0; i <= seg; i++)
            {
                double a = (double)i / seg * MathX.TAU;
                var o = new V3(rx * Math.Cos(a), y, rz * Math.Sin(a)); var ii = new V3(irx * Math.Cos(a), y, irz * Math.Sin(a));
                int vo = m.V(o, n, new V2(o.x * Units.FT, o.z * Units.FT)), vi = m.V(ii, n, new V2(ii.x * Units.FT, ii.z * Units.FT));
                if (po >= 0) { m.TriFacing(po, vo, vi, n); m.TriFacing(po, vi, pi, n); }
                po = vo; pi = vi;
            }
            return m;
        }

        /// <summary>Flat ribbon along a polyline (x, z) at height y, width w.</summary>
        public static MeshData Ribbon(IList<V2> pts, double w, double y)
        {
            var m = new MeshData(); var n = V3.Up; int pl = -1, pr = -1; double run = 0;
            for (int i = 0; i < pts.Count; i++)
            {
                var a = pts[Math.Max(0, i - 1)]; var b = pts[Math.Min(pts.Count - 1, i + 1)];
                double dx = b.x - a.x, dz = b.y - a.y, l = Math.Sqrt(dx * dx + dz * dz) + 1e-9;
                double nx = -dz / l * w / 2, nz = dx / l * w / 2;
                if (i > 0) run += (pts[i] - pts[i - 1]).Length;
                int vl = m.V(new V3(pts[i].x + nx, y, pts[i].y + nz), n, new V2(0, run * Units.FT)), vr = m.V(new V3(pts[i].x - nx, y, pts[i].y - nz), n, new V2(w * Units.FT, run * Units.FT));
                if (pl >= 0) { m.TriFacing(pl, vl, vr, n); m.TriFacing(pl, vr, pr, n); }
                pl = vl; pr = vr;
            }
            return m;
        }

        /// <summary>Wall finish quads (one flat-shaded quad each).</summary>
        public static MeshData Quads(IEnumerable<FaceQuad> quads)
        {
            var m = new MeshData();
            foreach (var q in quads) m.Quad(q.a, q.b, q.c, q.d, q.n);
            return m;
        }
    }
}
