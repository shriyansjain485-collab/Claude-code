using System;

namespace Wanderfield
{
    /// <summary>Deterministic hashing and random numbers. Everything in the world derives from these.</summary>
    public static class Hash
    {
        const int K1 = 374761393;
        const int K2 = 668265263;
        const int K3 = unchecked((int)2246822519u);
        const int K4 = 1274126177;
        const int K5 = unchecked((int)2654435761u);

        /// <summary>Hash of two ints, a salt and the world seed, returned in [0, 1).</summary>
        public static float H(int x, int y, int salt, int seed)
        {
            unchecked
            {
                int h = x * K1 + y * K2 + salt * K3 + seed;
                h = (h ^ (int)((uint)h >> 13)) * K4;
                h ^= (int)((uint)h >> 16);
                h *= K5;
                h ^= (int)((uint)h >> 15);
                return ((uint)h >> 8) * (1f / 16777216f);
            }
        }

        /// <summary>32-bit string hash (cyrb53 low half).</summary>
        public static uint Str(string s)
        {
            unchecked
            {
                uint h1 = 0xdeadbeef ^ (uint)s.Length, h2 = 0x41c6ce57 ^ (uint)s.Length;
                for (int i = 0; i < s.Length; i++)
                {
                    uint ch = s[i];
                    h1 = (h1 ^ ch) * 2654435761u;
                    h2 = (h2 ^ ch) * 1597334677u;
                }
                h1 = ((h1 ^ (h1 >> 16)) * 2246822507u) ^ ((h2 ^ (h2 >> 13)) * 3266489909u);
                return h1;
            }
        }
    }

    /// <summary>Small fast seeded RNG (mulberry32).</summary>
    public sealed class Rng
    {
        uint a;
        public Rng(uint seed) { a = seed; }

        public float Next()
        {
            unchecked
            {
                a += 0x6D2B79F5;
                uint t = a;
                t = (t ^ (t >> 15)) * (t | 1u);
                t ^= t + (t ^ (t >> 7)) * (t | 61u);
                t ^= t >> 14;
                return (t >> 8) * (1f / 16777216f);
            }
        }

        public float Range(float min, float max) => min + (max - min) * Next();
        public int Int(int n) => Math.Min(n - 1, (int)(Next() * n));
        public bool Chance(float p) => Next() < p;
    }

    /// <summary>2D simplex noise with a seeded permutation. Read-only after construction, so it is thread safe.</summary>
    public sealed class Simplex
    {
        readonly byte[] p = new byte[512];
        static readonly float[] GX = { 1, -1, 1, -1, 1, -1, 0, 0 };
        static readonly float[] GY = { 1, 1, -1, -1, 0, 0, 1, -1 };
        const float F2 = 0.36602540378f;
        const float G2 = 0.21132486540f;

        public Simplex(Rng r)
        {
            var perm = new byte[256];
            for (int i = 0; i < 256; i++) perm[i] = (byte)i;
            for (int i = 255; i > 0; i--)
            {
                int j = Math.Min(i, (int)(r.Next() * (i + 1)));
                byte t = perm[i]; perm[i] = perm[j]; perm[j] = t;
            }
            for (int i = 0; i < 512; i++) p[i] = perm[i & 255];
        }

        public float Eval(float xin, float yin)
        {
            float s = (xin + yin) * F2;
            int i = FastFloor(xin + s), j = FastFloor(yin + s);
            float t = (i + j) * G2;
            float x0 = xin - (i - t), y0 = yin - (j - t);
            int i1 = x0 > y0 ? 1 : 0, j1 = 1 - i1;
            float x1 = x0 - i1 + G2, y1 = y0 - j1 + G2;
            float x2 = x0 - 1f + 2f * G2, y2 = y0 - 1f + 2f * G2;
            int ii = i & 255, jj = j & 255;
            float n = 0f, q;
            int g;
            q = 0.5f - x0 * x0 - y0 * y0;
            if (q > 0) { g = p[ii + p[jj]] & 7; q *= q; n += q * q * (GX[g] * x0 + GY[g] * y0); }
            q = 0.5f - x1 * x1 - y1 * y1;
            if (q > 0) { g = p[ii + i1 + p[jj + j1]] & 7; q *= q; n += q * q * (GX[g] * x1 + GY[g] * y1); }
            q = 0.5f - x2 * x2 - y2 * y2;
            if (q > 0) { g = p[ii + 1 + p[jj + 1]] & 7; q *= q; n += q * q * (GX[g] * x2 + GY[g] * y2); }
            return 70f * n;
        }

        public float Fbm(float x, float y, int octaves)
        {
            float a = 1f, f = 1f, s = 0f, norm = 0f;
            for (int k = 0; k < octaves; k++)
            {
                s += a * Eval(x * f, y * f);
                norm += a;
                a *= 0.5f;
                f *= 2.03f;
            }
            return s / norm;
        }

        static int FastFloor(float v) { int i = (int)v; return v < i ? i - 1 : i; }
    }

    /// <summary>Tileable value noise for generating seamless textures.</summary>
    public static class TileNoise
    {
        static float Lattice(int x, int y, int period, int seed)
        {
            x = ((x % period) + period) % period;
            y = ((y % period) + period) % period;
            return Hash.H(x, y, 911, seed);
        }

        public static float Value(float x, float y, int period, int seed)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3 - 2 * fx);
            fy = fy * fy * (3 - 2 * fy);
            float a = Lattice(xi, yi, period, seed), b = Lattice(xi + 1, yi, period, seed);
            float c = Lattice(xi, yi + 1, period, seed), d = Lattice(xi + 1, yi + 1, period, seed);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }

        /// <summary>Fractal noise in [0,1] that tiles over the unit square. u,v in [0,1).</summary>
        public static float Fbm(float u, float v, int basePeriod, int octaves, int seed, float gain = 0.5f)
        {
            float sum = 0, amp = 1, norm = 0;
            int period = basePeriod;
            for (int o = 0; o < octaves; o++)
            {
                sum += amp * Value(u * period, v * period, period, seed + o * 31);
                norm += amp;
                amp *= gain;
                period *= 2;
            }
            return sum / norm;
        }

        /// <summary>Ridged fractal noise in [0,1], tileable.</summary>
        public static float Ridged(float u, float v, int basePeriod, int octaves, int seed)
        {
            float sum = 0, amp = 1, norm = 0;
            int period = basePeriod;
            for (int o = 0; o < octaves; o++)
            {
                float n = 1f - Math.Abs(Value(u * period, v * period, period, seed + o * 17) * 2f - 1f);
                sum += amp * n * n;
                norm += amp;
                amp *= 0.5f;
                period *= 2;
            }
            return sum / norm;
        }

        /// <summary>Tileable Worley (cellular) distance to the nearest feature point, roughly [0,1].</summary>
        public static float Cells(float u, float v, int period, int seed)
        {
            float x = u * period, y = v * period;
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            float best = 9f;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int cx = xi + dx, cy = yi + dy;
                    int wx = ((cx % period) + period) % period, wy = ((cy % period) + period) % period;
                    float px = cx + Hash.H(wx, wy, 71, seed), py = cy + Hash.H(wx, wy, 72, seed);
                    float d = (px - x) * (px - x) + (py - y) * (py - y);
                    if (d < best) best = d;
                }
            return (float)Math.Sqrt(best);
        }
    }
}
