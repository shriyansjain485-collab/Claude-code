using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Wanderfield
{
    /// <summary>
    /// Every texture in the game is painted here in code at startup: terrain materials with
    /// normal maps, bark, leaves, needles, grass blades, building materials and particles.
    /// </summary>
    public static class ProceduralTextures
    {
        public delegate void PixelFn(float u, float v, out Color col, out float height);

        static Color C(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f, 1f);
        static float S(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }

        static float ValueXY(float x, float y, int px, int py, int seed)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float L(int a, int b) => Hash.H(((a % px) + px) % px, ((b % py) + py) % py, 977, seed);
            float v00 = L(xi, yi), v10 = L(xi + 1, yi), v01 = L(xi, yi + 1), v11 = L(xi + 1, yi + 1);
            return Mathf.Lerp(Mathf.Lerp(v00, v10, fx), Mathf.Lerp(v01, v11, fx), fy);
        }

        /// <summary>Anisotropic tileable fbm: px/py periods per axis.</summary>
        static float FbmXY(float u, float v, int px, int py, int oct, int seed)
        {
            float s = 0, a = 1, n = 0;
            for (int o = 0; o < oct; o++)
            {
                s += a * ValueXY(u * px, v * py, px, py, seed + o * 13);
                n += a; a *= 0.5f; px *= 2; py *= 2;
            }
            return s / n;
        }

        /// <summary>Evaluates a pixel function over a tileable square in parallel.</summary>
        public static void Paint(int size, PixelFn fn, out Color32[] albedo, out float[] height)
        {
            var px = new Color32[size * size];
            var h = new float[size * size];
            Parallel.For(0, size, y =>
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    fn(x / (float)size, v, out Color c, out float hh);
                    px[y * size + x] = c;
                    h[y * size + x] = hh;
                }
            });
            albedo = px;
            height = h;
        }

        public static Texture2D Make(Color32[] px, int size, bool linear, string name, TextureWrapMode wrap = TextureWrapMode.Repeat)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true, linear) { name = name, wrapMode = wrap, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            t.SetPixels32(px);
            t.Apply(true, false);
            return t;
        }

        /// <summary>Tangent-space normal map from a tileable height field (RGB encoding, A=1 so URP and built-in both unpack it).</summary>
        public static Texture2D NormalMap(float[] h, int size, float strength, string name)
        {
            var px = new Color32[size * size];
            Parallel.For(0, size, y =>
            {
                int yu = (y + 1) % size, yd = (y - 1 + size) % size;
                for (int x = 0; x < size; x++)
                {
                    int xr = (x + 1) % size, xl = (x - 1 + size) % size;
                    float dx = (h[y * size + xr] - h[y * size + xl]) * strength;
                    float dy = (h[yu * size + x] - h[yd * size + x]) * strength;
                    var n = new Vector3(-dx, -dy, 1f).normalized;
                    px[y * size + x] = new Color32((byte)((n.x * 0.5f + 0.5f) * 255), (byte)((n.y * 0.5f + 0.5f) * 255), (byte)((n.z * 0.5f + 0.5f) * 255), 255);
                }
            });
            return Make(px, size, true, name);
        }

        // ------------------------------------------------------------------ terrain layers

        public enum Ground { Grass, ForestFloor, Sand, Rock, Snow, DryGrass, DesertSand, Mud }

        public static void TerrainLayer(Ground g, int size, out Texture2D albedo, out Texture2D normal)
        {
            int sd = 1000 + (int)g * 97;
            PixelFn fn;
            float strength;
            switch (g)
            {
                case Ground.Grass:
                    strength = 5f;
                    fn = (float u, float v, out Color c, out float h) =>
                    {
                        float n1 = TileNoise.Fbm(u, v, 4, 5, sd);
                        float blades = FbmXY(u, v, 96, 24, 2, sd + 3);
                        float clump = TileNoise.Fbm(u, v, 16, 3, sd + 5);
                        c = Color.Lerp(C(48, 82, 30), C(108, 150, 58), n1 * 0.7f + clump * 0.3f) * (0.78f + 0.42f * blades);
                        if (Hash.H((int)(u * size), (int)(v * size), 3, sd) < 0.015f) c = Color.Lerp(c, C(190, 180, 90), 0.6f);
                        c.a = 1f;
                        h = blades * 0.6f + clump * 0.4f;
                    };
                    break;
                case Ground.ForestFloor:
                    strength = 6f;
                    fn = (float u, float v, out Color c, out float h) =>
                    {
                        float n1 = TileNoise.Fbm(u, v, 4, 5, sd);
                        float cell = TileNoise.Cells(u, v, 28, sd + 1);
                        float moss = TileNoise.Fbm(u, v, 8, 3, sd + 2);
                        c = Color.Lerp(C(52, 46, 30), C(70, 88, 40), S(0.4f, 0.65f, moss));
                        c = Color.Lerp(c, C(110, 78, 42), S(0.35f, 0.15f, cell) * 0.7f);
                        c *= 0.8f + 0.4f * n1; c.a = 1f;
                        h = n1 * 0.4f + (1f - cell) * 0.6f;
                    };
                    break;
                case Ground.Sand:
                case Ground.DesertSand:
                    {
                        bool desert = g == Ground.DesertSand;
                        strength = desert ? 4f : 3f;
                        Color lo = desert ? C(186, 128, 74) : C(196, 178, 134), hi = desert ? C(228, 174, 108) : C(234, 218, 176);
                        fn = (float u, float v, out Color c, out float h) =>
                        {
                            float n1 = TileNoise.Fbm(u, v, 4, 4, sd);
                            float grain = Hash.H((int)(u * size), (int)(v * size), 5, sd);
                            float rip = Mathf.Sin((v * (desert ? 10 : 6) + n1 * 1.5f + u * 2f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                            c = Color.Lerp(lo, hi, n1 * 0.6f + rip * 0.25f + grain * 0.15f); c.a = 1f;
                            h = rip * (desert ? 0.8f : 0.4f) + grain * 0.2f;
                        };
                        break;
                    }
                case Ground.Rock:
                    strength = 9f;
                    fn = (float u, float v, out Color c, out float h) =>
                    {
                        float r = TileNoise.Ridged(u, v, 4, 5, sd);
                        float n1 = TileNoise.Fbm(u, v, 8, 4, sd + 2);
                        float strata = Mathf.Sin((v * 12f + n1 * 3f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                        c = Color.Lerp(C(78, 74, 70), C(152, 146, 136), r * 0.7f + strata * 0.15f + n1 * 0.15f);
                        c = Color.Lerp(c, C(120, 104, 84), TileNoise.Fbm(u, v, 2, 3, sd + 7) * 0.35f); c.a = 1f;
                        h = r * 0.8f + strata * 0.2f;
                    };
                    break;
                case Ground.Snow:
                    strength = 2.5f;
                    fn = (float u, float v, out Color c, out float h) =>
                    {
                        float n1 = TileNoise.Fbm(u, v, 4, 5, sd);
                        c = Color.Lerp(C(196, 208, 228), C(250, 252, 255), S(0.25f, 0.7f, n1));
                        if (Hash.H((int)(u * size), (int)(v * size), 9, sd) < 0.004f) c = Color.white;
                        c.a = 1f; h = n1;
                    };
                    break;
                case Ground.DryGrass:
                    strength = 5f;
                    fn = (float u, float v, out Color c, out float h) =>
                    {
                        float n1 = TileNoise.Fbm(u, v, 4, 5, sd);
                        float blades = FbmXY(u, v, 96, 24, 2, sd + 3);
                        c = Color.Lerp(C(128, 112, 60), C(204, 182, 108), n1 * 0.6f + blades * 0.4f);
                        c = Color.Lerp(c, C(150, 120, 80), TileNoise.Fbm(u, v, 8, 2, sd + 4) * 0.3f); c.a = 1f;
                        h = blades;
                    };
                    break;
                default: // Mud
                    strength = 3f;
                    fn = (float u, float v, out Color c, out float h) =>
                    {
                        float n1 = TileNoise.Fbm(u, v, 4, 5, sd);
                        float wet = S(0.55f, 0.7f, TileNoise.Fbm(u, v, 3, 3, sd + 1));
                        c = Color.Lerp(C(70, 60, 42), C(100, 88, 62), n1) * (1f - wet * 0.35f); c.a = 1f;
                        h = n1 * (1f - wet);
                    };
                    break;
            }
            Paint(size, fn, out var px, out var hh);
            albedo = Make(px, size, false, "Ground_" + g);
            normal = NormalMap(hh, size, strength, "Ground_" + g + "_N");
        }

        // ------------------------------------------------------------------ materials for props

        public static void Bark(int size, out Texture2D albedo, out Texture2D normal, bool pale = false)
        {
            Paint(size, (float u, float v, out Color c, out float h) =>
            {
                float ridges = 1f - Mathf.Abs(FbmXY(u, v, 10, 2, 4, 51) * 2f - 1f);
                float n = FbmXY(u, v, 4, 4, 3, 52);
                c = pale ? Color.Lerp(C(110, 100, 88), C(170, 160, 146), ridges * 0.7f + n * 0.3f)
                         : Color.Lerp(C(52, 36, 26), C(112, 84, 60), ridges * 0.7f + n * 0.3f);
                c.a = 1f; h = ridges;
            }, out var px, out var hh);
            albedo = Make(px, size, false, pale ? "BarkPale" : "Bark");
            normal = NormalMap(hh, size, 8f, "Bark_N");
        }

        static void Blend(Color32[] px, int size, int x, int y, Color c)
        {
            if (x < 0 || y < 0 || x >= size || y >= size) return;
            int i = y * size + x;
            var d = (Color)px[i];
            float a = c.a;
            px[i] = new Color(Mathf.Lerp(d.r, c.r, a), Mathf.Lerp(d.g, c.g, a), Mathf.Lerp(d.b, c.b, a), Mathf.Max(d.a, a));
        }

        static Color32[] Clear(int size, Color bg)
        {
            var px = new Color32[size * size];
            Color32 b = new Color(bg.r, bg.g, bg.b, 0f);
            for (int i = 0; i < px.Length; i++) px[i] = b;
            return px;
        }

        static void Line(Color32[] px, int size, float x0, float y0, float x1, float y1, float w0, float w1, Color c0, Color c1)
        {
            float len = Mathf.Max(1f, Vector2.Distance(new Vector2(x0, y0), new Vector2(x1, y1)));
            int steps = (int)(len * 2f);
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps;
                float x = Mathf.Lerp(x0, x1, t), y = Mathf.Lerp(y0, y1, t), w = Mathf.Lerp(w0, w1, t) * 0.5f;
                var c = Color.Lerp(c0, c1, t);
                for (int yy = Mathf.FloorToInt(y - w); yy <= Mathf.CeilToInt(y + w); yy++)
                    for (int xx = Mathf.FloorToInt(x - w); xx <= Mathf.CeilToInt(x + w); xx++)
                    {
                        float d = Mathf.Sqrt((xx - x) * (xx - x) + (yy - y) * (yy - y));
                        if (d <= w + 0.5f) { var cc = c; cc.a = Mathf.Clamp01(w + 0.5f - d) * c.a; Blend(px, size, xx, yy, cc); }
                    }
            }
        }

        /// <summary>A cluster of leaves on a transparent card. Dense in the middle, ragged at the edges.</summary>
        public static Texture2D Leaves(int size, Color dark, Color light, int seed, string name)
        {
            var px = Clear(size, Color.Lerp(dark, light, 0.5f));
            var r = new Rng((uint)seed);
            float cx = size * 0.5f, cy = size * 0.5f;
            for (int i = 0; i < 26; i++)
            {
                float a = r.Range(0, Mathf.PI * 2), d = r.Range(0.05f, 0.42f) * size;
                Line(px, size, cx, cy, cx + Mathf.Cos(a) * d, cy + Mathf.Sin(a) * d, 2.2f, 0.8f, C(70, 50, 34), C(80, 60, 40));
            }
            int count = size / 3;
            for (int i = 0; i < count; i++)
            {
                float a = r.Range(0, Mathf.PI * 2), d = Mathf.Sqrt(r.Next()) * size * 0.44f;
                float lx = cx + Mathf.Cos(a) * d, ly = cy + Mathf.Sin(a) * d;
                float ang = r.Range(0, Mathf.PI * 2), len = r.Range(0.07f, 0.11f) * size, wid = len * r.Range(0.36f, 0.5f);
                float tone = r.Next();
                Color baseC = Color.Lerp(dark, light, tone * 0.8f + (1f - d / (size * 0.44f)) * 0.2f);
                float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                int ext = (int)len + 2;
                for (int yy = -ext; yy <= ext; yy++)
                    for (int xx = -ext; xx <= ext; xx++)
                    {
                        float lu = (xx * ca + yy * sa) / len, lv = (-xx * sa + yy * ca) / wid;
                        float e = lu * lu * 4f + lv * lv * 4f * (1f + Mathf.Abs(lu) * 0.6f);
                        if (lu < -0.5f || lu > 0.5f || e > 1f) continue;
                        var c = baseC * (0.82f + 0.3f * (0.5f - lu)) * (Mathf.Abs(lv) < 0.08f ? 0.82f : 1f);
                        c.a = Mathf.Clamp01((1f - e) * 6f);
                        Blend(px, size, (int)lx + xx, (int)ly + yy, c);
                    }
            }
            return Make(px, size, false, name, TextureWrapMode.Clamp);
        }

        /// <summary>A conifer branch: stem along +u with needles fanning out, transparent elsewhere.</summary>
        public static Texture2D Needles(int size, Color dark, Color light, bool snowy, string name)
        {
            var px = Clear(size, dark);
            var r = new Rng(77);
            float y0 = size * 0.5f;
            Line(px, size, 0, y0, size * 0.97f, y0, 4f, 1.5f, C(70, 52, 36), C(80, 62, 44));
            for (int i = 0; i < size * 2; i++)
            {
                float t = r.Range(0.02f, 0.97f);
                float x = t * size, len = Mathf.Lerp(0.42f, 0.12f, t) * size * r.Range(0.7f, 1f);
                float side = r.Next() < 0.5f ? 1 : -1;
                float ang = side * r.Range(0.6f, 1.3f);
                float x1 = x + Mathf.Cos(ang) * len * 0.55f, y1 = y0 + Mathf.Sin(ang) * len;
                var c = Color.Lerp(dark, light, r.Next());
                Line(px, size, x, y0, x1, y1, 1.6f, 0.8f, c * 0.85f, c);
                if (snowy && side > 0 && r.Next() < 0.45f) Line(px, size, x, y0 + 2, x1, y1 * 0.98f, 2.4f, 1.2f, C(236, 242, 248), C(250, 252, 255));
            }
            return Make(px, size, false, name, TextureWrapMode.Clamp);
        }

        /// <summary>A palm frond: stem along +u with leaflets sweeping back.</summary>
        public static Texture2D Frond(int size)
        {
            var px = Clear(size, C(60, 120, 50));
            var r = new Rng(91);
            float y0 = size * 0.5f;
            Line(px, size, 0, y0, size * 0.98f, y0, 5f, 1.5f, C(110, 120, 60), C(90, 110, 50));
            for (int i = 0; i < 90; i++)
            {
                float t = i / 90f;
                float x = t * size * 0.96f + 3, len = Mathf.Sin(Mathf.Clamp01(t * 1.1f) * Mathf.PI) * size * 0.47f + 4;
                foreach (float side in new[] { 1f, -1f })
                {
                    float ang = side * r.Range(1.05f, 1.3f);
                    var c = Color.Lerp(C(46, 102, 40), C(108, 160, 70), r.Next());
                    Line(px, size, x, y0, x + Mathf.Cos(ang) * len * 0.5f, y0 + Mathf.Sin(ang) * len, 2.6f, 0.9f, c * 0.9f, c);
                }
            }
            return Make(px, size, false, "Frond", TextureWrapMode.Clamp);
        }

        /// <summary>Grass tuft for terrain details. Light colour so the terrain's tint can colour it.</summary>
        public static Texture2D GrassBlades(int size, int seed, Color flower, bool flowers)
        {
            var px = Clear(size, C(150, 190, 120));
            var r = new Rng((uint)seed);
            int n = flowers ? 22 : 34;
            for (int i = 0; i < n; i++)
            {
                float x0 = r.Range(0.08f, 0.92f) * size, h = r.Range(0.55f, 0.98f) * size, lean = r.Range(-0.22f, 0.22f) * size;
                var c = Color.Lerp(C(120, 160, 90), C(200, 228, 160), r.Next());
                Line(px, size, x0, 0, x0 + lean, h, size * 0.035f, 0.6f, c * 0.55f, c);
            }
            if (flowers)
            {
                for (int i = 0; i < 6; i++)
                {
                    float x0 = r.Range(0.15f, 0.85f) * size, h = r.Range(0.55f, 0.9f) * size, lean = r.Range(-0.1f, 0.1f) * size;
                    Line(px, size, x0, 0, x0 + lean, h, size * 0.02f, size * 0.015f, C(70, 110, 50), C(90, 130, 60));
                    float fx = x0 + lean, fy = h, rad = size * 0.06f;
                    for (int k = 0; k < 6; k++)
                    {
                        float a = k / 6f * Mathf.PI * 2;
                        Line(px, size, fx, fy, fx + Mathf.Cos(a) * rad, fy + Mathf.Sin(a) * rad, rad * 0.9f, rad * 0.6f, flower, flower * 0.92f);
                    }
                    Line(px, size, fx - 1, fy, fx + 1, fy, rad * 0.7f, rad * 0.7f, C(250, 210, 80), C(250, 210, 80));
                }
            }
            return Make(px, size, false, flowers ? "Flowers" : "Grass", TextureWrapMode.Clamp);
        }

        public enum Build { StoneBrick, Planks, Thatch, Canvas, Plaster, Sandstone, MossyStone, Cactus, RedPaint, WhitePaint }

        public static void Building(Build kind, int size, out Texture2D albedo, out Texture2D normal)
        {
            int sd = 3000 + (int)kind * 41;
            PixelFn fn;
            float strength = 6f;
            switch (kind)
            {
                case Build.StoneBrick:
                case Build.MossyStone:
                case Build.Sandstone:
                    {
                        bool moss = kind == Build.MossyStone, sand = kind == Build.Sandstone;
                        fn = (float u, float v, out Color c, out float h) =>
                        {
                            int rows = 8; float rv = v * rows; int row = Mathf.FloorToInt(rv);
                            float off = (row % 2) * 0.5f; float cu = u * 4f + off; int col = Mathf.FloorToInt(cu);
                            float fu = cu - col, fv = rv - row;
                            float mortar = Mathf.Min(Mathf.Min(fu, 1 - fu) * 4f, Mathf.Min(fv, 1 - fv) * 2f);
                            float brick = Hash.H(((col % 4) + 4) % 4, row, 11, sd);
                            float n = TileNoise.Fbm(u, v, 8, 4, sd);
                            Color baseC = sand ? Color.Lerp(C(176, 146, 100), C(222, 196, 146), brick * 0.6f + n * 0.4f)
                                               : Color.Lerp(C(96, 94, 90), C(160, 156, 148), brick * 0.6f + n * 0.4f);
                            float m = S(0.0f, 0.25f, mortar);
                            c = Color.Lerp(sand ? C(130, 108, 76) : C(70, 68, 64), baseC, m);
                            if (moss) c = Color.Lerp(c, C(70, 100, 46), S(0.55f, 0.75f, TileNoise.Fbm(u, v, 4, 4, sd + 9)) * 0.85f);
                            c.a = 1f; h = m * (0.7f + n * 0.3f);
                        };
                        break;
                    }
                case Build.Planks:
                    fn = (float u, float v, out Color c, out float h) =>
                    {
                        int plank = Mathf.FloorToInt(u * 6f); float fu = u * 6f - plank;
                        float grain = FbmXY(u, v, 24, 2, 3, sd + plank);
                        float gap = S(0f, 0.06f, Mathf.Min(fu, 1 - fu));
                        c = Color.Lerp(C(84, 58, 36), C(146, 106, 66), grain * 0.7f + Hash.H(plank, 0, 3, sd) * 0.3f) * (0.55f + 0.45f * gap);
                        c.a = 1f; h = gap * 0.8f + grain * 0.2f;
                    };
                    break;
                case Build.Thatch:
                    strength = 8f;
                    fn = (float u, float v, out Color c, out float h) =>
                    {
                        float straw = FbmXY(u, v, 64, 4, 3, sd);
                        float rows = Mathf.Repeat(v * 6f, 1f);
                        c = Color.Lerp(C(120, 92, 46), C(206, 170, 96), straw) * (0.7f + 0.3f * rows); c.a = 1f;
                        h = straw * 0.6f + rows * 0.4f;
                    };
                    break;
                case Build.Canvas:
                    strength = 2f;
                    fn = (float u, float v, out Color c, out float h) =>
                    {
                        float weave = (Mathf.Sin(u * Mathf.PI * 2 * 64) * Mathf.Sin(v * Mathf.PI * 2 * 64)) * 0.5f + 0.5f;
                        float n = TileNoise.Fbm(u, v, 4, 3, sd);
                        c = Color.Lerp(C(150, 120, 86), C(206, 182, 140), n) * (0.92f + weave * 0.08f); c.a = 1f; h = weave;
                    };
                    break;
                case Build.Cactus:
                    fn = (float u, float v, out Color c, out float h) =>
                    {
                        float rib = Mathf.Sin(u * Mathf.PI * 2 * 12) * 0.5f + 0.5f;
                        float n = TileNoise.Fbm(u, v, 4, 3, sd);
                        c = Color.Lerp(C(46, 92, 44), C(96, 150, 70), rib * 0.6f + n * 0.4f);
                        if (rib > 0.95f && Hash.H((int)(u * size), (int)(v * size), 2, sd) < 0.08f) c = C(230, 220, 170);
                        c.a = 1f; h = rib;
                    };
                    break;
                case Build.RedPaint:
                case Build.WhitePaint:
                    {
                        bool red = kind == Build.RedPaint;
                        strength = 2f;
                        fn = (float u, float v, out Color c, out float h) =>
                        {
                            float n = TileNoise.Fbm(u, v, 6, 4, sd);
                            c = red ? Color.Lerp(C(150, 40, 34), C(196, 66, 54), n) : Color.Lerp(C(214, 208, 196), C(244, 240, 230), n);
                            c.a = 1f; h = n;
                        };
                        break;
                    }
                default: // Plaster
                    strength = 2f;
                    fn = (float u, float v, out Color c, out float h) =>
                    {
                        float n = TileNoise.Fbm(u, v, 4, 5, sd);
                        c = Color.Lerp(C(196, 182, 156), C(236, 226, 204), n); c.a = 1f; h = n;
                    };
                    break;
            }
            Paint(size, fn, out var px, out var hh);
            albedo = Make(px, size, false, kind.ToString());
            normal = NormalMap(hh, size, strength, kind + "_N");
        }

        public static Texture2D WaterNormal(int size)
        {
            Paint(size, (float u, float v, out Color c, out float h) =>
            {
                h = TileNoise.Fbm(u, v, 6, 4, 4242) * 0.7f + TileNoise.Fbm(u, v, 16, 2, 4343) * 0.3f;
                c = Color.white;
            }, out _, out var hh);
            return NormalMap(hh, size, 3.5f, "WaterNormal");
        }

        public static Texture2D SoftDot(int size)
        {
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2 - 1, dy = (y + 0.5f) / size * 2 - 1;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * size + x] = new Color(1, 1, 1, a * a);
                }
            return Make(px, size, false, "SoftDot", TextureWrapMode.Clamp);
        }

        public static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = "Solid" };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }
    }
}
