// Deterministic 2D simplex noise (seeded permutation) for hill silhouettes. The web version used THREE.SimplexNoise with
// Math.random(), so its hills changed on every load; this one is fixed by the build seed.
using System;

namespace PiyaElite.Core.Math3
{
    public sealed class Noise2D
    {
        static readonly int[][] Grad = { new[] { 1, 1 }, new[] { -1, 1 }, new[] { 1, -1 }, new[] { -1, -1 }, new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };
        readonly int[] perm = new int[512];

        public Noise2D(SeededRandom r)
        {
            var p = new int[256];
            for (int i = 0; i < 256; i++) p[i] = i;
            for (int i = 255; i > 0; i--) { int j = (int)(r.Next() * (i + 1)); int t = p[i]; p[i] = p[j]; p[j] = t; }
            for (int i = 0; i < 512; i++) perm[i] = p[i & 255];
        }

        public double Noise(double xin, double yin)
        {
            double F2 = 0.5 * (Math.Sqrt(3.0) - 1.0), G2 = (3.0 - Math.Sqrt(3.0)) / 6.0;
            double s = (xin + yin) * F2; int i = (int)Math.Floor(xin + s), j = (int)Math.Floor(yin + s);
            double t = (i + j) * G2, x0 = xin - (i - t), y0 = yin - (j - t);
            int i1 = x0 > y0 ? 1 : 0, j1 = x0 > y0 ? 0 : 1;
            double x1 = x0 - i1 + G2, y1 = y0 - j1 + G2, x2 = x0 - 1.0 + 2.0 * G2, y2 = y0 - 1.0 + 2.0 * G2;
            int ii = i & 255, jj = j & 255;
            double n = 0;
            n += Corner(x0, y0, perm[ii + perm[jj]] % 8);
            n += Corner(x1, y1, perm[ii + i1 + perm[jj + j1]] % 8);
            n += Corner(x2, y2, perm[ii + 1 + perm[jj + 1]] % 8);
            return 70.0 * n;
        }

        static double Corner(double x, double y, int g)
        {
            double t = 0.5 - x * x - y * y;
            if (t < 0) return 0;
            t *= t;
            return t * t * (Grad[g][0] * x + Grad[g][1] * y);
        }
    }
}
