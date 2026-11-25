// Ear-clipping triangulation for simple (possibly concave) polygons such as block outlines.
using System;
using System.Collections.Generic;
using PiyaElite.Core.Math3;

namespace PiyaElite.Core.Geometry
{
    public static class EarClip
    {
        public static double SignedArea(IList<V2> p)
        {
            double a = 0;
            for (int i = 0, j = p.Count - 1; i < p.Count; j = i++) a += (p[j].x * p[i].y) - (p[i].x * p[j].y);
            return a / 2;
        }

        public static V2 Centroid(IList<V2> p)
        {
            double x = 0, y = 0;
            foreach (var v in p) { x += v.x; y += v.y; }
            return new V2(x / p.Count, y / p.Count);
        }

        public static bool Contains(IList<V2> p, double x, double y)
        {
            bool ins = false;
            for (int i = 0, j = p.Count - 1; i < p.Count; j = i++)
            {
                double xi = p[i].x, yi = p[i].y, xj = p[j].x, yj = p[j].y;
                if (((yi > y) != (yj > y)) && (x < (xj - xi) * (y - yi) / (yj - yi) + xi)) ins = !ins;
            }
            return ins;
        }

        /// <summary>Returns triangle indices into <paramref name="poly"/>. Drops repeated closing points.</summary>
        public static List<int> Triangulate(IList<V2> poly)
        {
            var result = new List<int>();
            int n = poly.Count;
            if (n < 3) return result;
            var idx = new List<int>();
            for (int i = 0; i < n; i++)
            {
                var prev = poly[(i - 1 + n) % n];
                if (i > 0 && (poly[i] - prev).Length < 1e-9) continue;
                idx.Add(i);
            }
            if (idx.Count > 3 && (poly[idx[0]] - poly[idx[idx.Count - 1]]).Length < 1e-9) idx.RemoveAt(idx.Count - 1);
            bool ccw = SignedArea(poly) > 0;
            int guard = 0;
            while (idx.Count > 3 && guard++ < 10000)
            {
                bool clipped = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int ia = idx[(i - 1 + idx.Count) % idx.Count], ib = idx[i], ic = idx[(i + 1) % idx.Count];
                    V2 a = poly[ia], b = poly[ib], c = poly[ic];
                    double cross = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                    if (ccw ? cross <= 1e-12 : cross >= -1e-12) continue;   // reflex or degenerate
                    bool inside = false;
                    foreach (int k in idx)
                    {
                        if (k == ia || k == ib || k == ic) continue;
                        if (InTri(poly[k], a, b, c)) { inside = true; break; }
                    }
                    if (inside) continue;
                    result.Add(ia); result.Add(ib); result.Add(ic);
                    idx.RemoveAt(i);
                    clipped = true;
                    break;
                }
                if (!clipped)
                {
                    // degenerate input: fall back to a fan for the remainder
                    for (int i = 1; i + 1 < idx.Count; i++) { result.Add(idx[0]); result.Add(idx[i]); result.Add(idx[i + 1]); }
                    return result;
                }
            }
            if (idx.Count == 3) { result.Add(idx[0]); result.Add(idx[1]); result.Add(idx[2]); }
            return result;
        }

        static bool InTri(V2 p, V2 a, V2 b, V2 c)
        {
            double d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            double d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            double d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }
    }
}
