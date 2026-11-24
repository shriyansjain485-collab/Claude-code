using System;
using UnityEngine;

namespace Wanderfield
{
    public enum Biome : byte
    {
        Deep, Ocean, Shallow, River, Beach, Meadow, Forest, Taiga, Tundra,
        Desert, Savanna, Marsh, Highlands, Summit, Jungle
    }

    public struct Sample
    {
        public float e, m, t, rv;
        public Biome b;
    }

    public sealed class LandmarkPlan
    {
        public string id, type, name, title;
        public double x, z;      // absolute world metres
        public float height;     // ground height at the centre after flattening
        public float radius;     // flattened, tree-free radius in metres
        public int cx, cz;
    }

    /// <summary>
    /// The whole world is a pure function of (seed, x, z). Every method here is thread safe
    /// once SetSeed has run, which is what lets terrain build on worker threads.
    /// </summary>
    public static class WorldGen
    {
        public const float CellSize = 8f;     // metres per noise "cell"
        public const float SeaLevel = 0f;
        public const float MinHeight = -60f;
        public const float MaxHeight = 600f;
        public const int ChunkSize = 256;     // metres per terrain tile

        public static int Seed { get; private set; }
        public static string SeedName { get; private set; } = "";

        static Simplex nE, nR, nM, nT, nV, nD;

        public static void SetSeed(string seedName)
        {
            SeedName = seedName;
            Seed = unchecked((int)Hash.Str(seedName));
            var r = new Rng((uint)Seed);
            nE = new Simplex(r); nR = new Simplex(r); nM = new Simplex(r);
            nT = new Simplex(r); nV = new Simplex(r); nD = new Simplex(r);
        }

        public static float H(int x, int y, int salt) => Hash.H(x, y, salt, Seed);

        /// <summary>Climate and biome at a cell coordinate (metres / CellSize).</summary>
        public static Sample SampleCell(float x, float y)
        {
            Sample s;
            float e = nE.Fbm(x * 0.0042f, y * 0.0042f, 5) * 1.3f + 0.1f;
            float r = 1f - Mathf.Abs(nR.Eval(x * 0.009f, y * 0.009f));
            if (e > 0.12f) e += (e - 0.12f) * r * r * 0.75f;
            float m = nM.Fbm(x * 0.0032f + 31.7f, y * 0.0032f - 12.1f, 4) * 1.5f;
            float t = nT.Fbm(x * 0.0016f - 7.3f, y * 0.0016f + 4.4f, 3) * 0.9f - Mathf.Max(0f, e - 0.4f) * 0.9f;
            float rv = Mathf.Abs(nV.Fbm(x * 0.0038f + 5f, y * 0.0038f + 9f, 3));
            Biome b;
            if (e < -0.3f) b = Biome.Deep;
            else if (e < -0.12f) b = Biome.Ocean;
            else if (e < -0.02f) b = Biome.Shallow;
            else if (rv < 0.022f && e < 0.42f) b = Biome.River;
            else if (e < 0.035f) b = t < -0.3f ? Biome.Tundra : Biome.Beach;
            else if (e > 0.86f) b = Biome.Summit;
            else if (e > 0.62f) b = Biome.Highlands;
            else if (t < -0.42f) b = Biome.Tundra;
            else if (t < -0.22f) b = m > -0.15f ? Biome.Taiga : Biome.Tundra;
            else if (t > 0.2f) b = m < -0.08f ? Biome.Desert : (m < 0.22f ? Biome.Savanna : Biome.Jungle);
            else b = (m > 0.3f && e < 0.2f) ? Biome.Marsh : (m > 0.08f ? Biome.Forest : Biome.Meadow);
            s.e = e; s.m = m; s.t = t; s.rv = rv; s.b = b;
            return s;
        }

        public static Sample At(double wx, double wz) => SampleCell((float)(wx / CellSize), (float)(wz / CellSize));

        /// <summary>Terrain height in metres for a climate sample at a world position.</summary>
        public static float HeightFrom(in Sample s, double wx, double wz)
        {
            float e = s.e;
            float h;
            if (e < 0f) h = e * 90f;
            else
            {
                // gentle lowlands, then mountains rising steeply once e passes 0.35
                float hi = Mathf.Max(0f, e - 0.35f);
                h = 1.5f + e * 10f + hi * hi * 300f;
            }
            // small-scale relief: soft on lowlands, rugged on mountains
            float detail = nD.Fbm((float)(wx * 0.007), (float)(wz * 0.007), 3);
            h += detail * (0.7f + Mathf.Max(0f, e - 0.35f) * 26f);
            // rivers carve valleys down to just below sea level
            if (s.rv < 0.045f && e > -0.05f && e < 0.42f)
            {
                float k = 1f - Mathf.Clamp01((s.rv - 0.012f) / 0.033f);
                k = k * k * (3f - 2f * k);
                h = Mathf.Lerp(h, -2.5f, k);
            }
            return Mathf.Clamp(h, MinHeight + 1f, MaxHeight - 1f);
        }

        public static float Height(double wx, double wz) => HeightFrom(At(wx, wz), wx, wz);

        public static bool IsWater(Biome b) => b <= Biome.River;

        // ------------------------------------------------------------------ names

        static readonly string[] SY1 = { "ka", "vel", "mor", "an", "thal", "bri", "dun", "el", "fen", "gar", "hal", "is", "jor", "kel", "lun", "mar", "nor", "or", "pel", "ras", "sil", "tor", "ul", "var", "wy", "yr", "zan", "ost", "ash", "cael", "bel", "dra", "em", "hol", "quen", "sar", "tir", "ald" };
        static readonly string[] SY2 = { "a", "e", "i", "o", "en", "ar", "or", "il", "an", "u", "ae" };
        static readonly string[] SY3 = { "dor", "mere", "holt", "wyn", "rath", "mar", "ia", "os", "ell", "ford", "ten", "vale", "rick", "um", "ar", "eth", "gard", "wick", "lin", "moor", "nis", "ra" };

        public static string Name(uint n)
        {
            var r = new Rng(n);
            string s = SY1[r.Int(SY1.Length)];
            if (r.Next() < 0.55f) s += SY2[r.Int(SY2.Length)];
            s += SY3[r.Int(SY3.Length)];
            return char.ToUpperInvariant(s[0]) + s.Substring(1);
        }

        public static readonly string[] BiomeNames =
        {
            "Deep sea", "Open sea", "Shallows", "River", "Beach", "Meadow", "Forest", "Taiga", "Tundra",
            "Desert", "Savanna", "Marsh", "Highlands", "Summit", "Jungle"
        };

        static readonly string[][] RegionForms =
        {
            new[] { "The {N} Deep" }, new[] { "The {N} Sea", "Sea of {N}" }, new[] { "{N} Sound", "{N} Bay" },
            new[] { "River {N}", "The {N} Run" }, new[] { "{N} Strand", "{N} Shore" },
            new[] { "{N} Meadows", "{N} Downs", "Vale of {N}" }, new[] { "{N} Wood", "{N} Weald", "{N} Forest" },
            new[] { "{N} Pinewood", "The {N} Boreal" }, new[] { "{N} Barrens", "The {N} Reach", "{N} Snowfield" },
            new[] { "{N} Dunes", "The {N} Waste" }, new[] { "{N} Plains", "{N} Grassland" }, new[] { "{N} Mire", "{N} Fen" },
            new[] { "{N} Highlands", "{N} Crags" }, new[] { "Mount {N}", "{N} Peak" }, new[] { "{N} Jungle", "The {N} Tangle" }
        };

        /// <summary>Named region for a position: same biome inside a ~770 m cell keeps the same name.</summary>
        public static string RegionName(Biome b, double wx, double wz, out string key)
        {
            int rx = (int)Math.Floor(wx / 768.0), rz = (int)Math.Floor(wz / 768.0);
            key = (int)b + ":" + rx + "," + rz;
            float h = H(rx, rz, 300 + (int)b);
            var forms = RegionForms[(int)b];
            return forms[Math.Min(forms.Length - 1, (int)(h * forms.Length))].Replace("{N}", Name((uint)(h * 4294967295.0)));
        }

        public static string LandmarkLabel(string type)
        {
            switch (type)
            {
                case "shrine": return "Shrine";
                case "ruins": return "Ruins";
                case "camp": return "Camp";
                case "village": return "Village";
                case "obelisk": return "Obelisk";
                case "cairn": return "Cairn";
                case "lighthouse": return "Lighthouse";
                case "wreck": return "Shipwreck";
                case "stones": return "Standing stones";
                case "tower": return "Watchtower";
            }
            return type;
        }

        static string LandmarkTitle(string type, string n)
        {
            switch (type)
            {
                case "shrine": return "Shrine of " + n;
                case "ruins": return "Ruins of " + n;
                case "camp": return n + "'s Camp";
                case "village": return n + " Village";
                case "obelisk": return "The " + n + " Obelisk";
                case "cairn": return n + " Cairn";
                case "lighthouse": return n + " Light";
                case "wreck": return "Wreck of the " + n;
                case "stones": return "The " + n + " Stones";
                case "tower": return n + " Tower";
            }
            return n;
        }

        /// <summary>At most one landmark per terrain chunk, chosen by the biome at its centre.</summary>
        public static LandmarkPlan PlanLandmark(int cx, int cz)
        {
            if (H(cx, cz, 101) > 0.42f) return null;
            double x = cx * (double)ChunkSize + 48 + H(cx, cz, 102) * (ChunkSize - 96);
            double z = cz * (double)ChunkSize + 48 + H(cx, cz, 103) * (ChunkSize - 96);
            var s = At(x, z);
            float h0 = HeightFrom(s, x, z);
            float r = H(cx, cz, 104);
            string type = null;
            var b = s.b;
            if (b == Biome.Beach) type = r < 0.5f ? "lighthouse" : "wreck";
            else if (IsWater(b) || b == Biome.Summit) return null;
            else if (b == Biome.Highlands) type = r < 0.6f ? "cairn" : "tower";
            else if (b == Biome.Desert) type = r < 0.55f ? "obelisk" : "ruins";
            else if (b == Biome.Tundra) type = r < 0.5f ? "cairn" : "stones";
            else if (b == Biome.Meadow || b == Biome.Savanna) type = r < 0.4f ? "village" : r < 0.6f ? "stones" : r < 0.8f ? "ruins" : "shrine";
            else if (b == Biome.Forest || b == Biome.Taiga) type = r < 0.45f ? "camp" : r < 0.75f ? "shrine" : "tower";
            else if (b == Biome.Jungle) type = r < 0.6f ? "ruins" : "shrine";
            else if (b == Biome.Marsh) type = r < 0.5f ? "shrine" : "camp";
            if (type == null || h0 < 0.8f) return null;
            string n = Name((uint)(H(cx, cz, 105) * 4294967295.0));
            return new LandmarkPlan
            {
                id = cx + "," + cz, type = type, name = n, title = LandmarkTitle(type, n),
                x = x, z = z, cx = cx, cz = cz,
                height = Mathf.Max(h0, 1.2f),
                radius = type == "village" ? 34f : type == "stones" ? 16f : type == "lighthouse" || type == "wreck" ? 10f : 13f
            };
        }

        /// <summary>Relic spots for a chunk (absolute metres). Validity (land, not steep) is checked when placed.</summary>
        public static int PlanRelics(int cx, int cz, double[] xs, double[] zs)
        {
            int n = 0;
            for (int k = 0; k < 2; k++)
            {
                if (H(cx, cz, 201 + k * 10) > (k == 0 ? 0.65f : 0.3f)) continue;
                xs[n] = cx * (double)ChunkSize + 16 + H(cx, cz, 202 + k * 10) * (ChunkSize - 32);
                zs[n] = cz * (double)ChunkSize + 16 + H(cx, cz, 203 + k * 10) * (ChunkSize - 32);
                n++;
            }
            return n;
        }

        // ------------------------------------------------------------------ colours for maps

        static readonly Color32[] MapColors =
        {
            new Color32(22, 52, 96, 255), new Color32(35, 82, 135, 255), new Color32(64, 128, 172, 255),
            new Color32(70, 138, 184, 255), new Color32(221, 202, 146, 255), new Color32(116, 168, 78, 255),
            new Color32(66, 120, 56, 255), new Color32(82, 120, 96, 255), new Color32(214, 224, 229, 255),
            new Color32(224, 188, 116, 255), new Color32(186, 172, 96, 255), new Color32(90, 112, 70, 255),
            new Color32(130, 123, 114, 255), new Color32(240, 244, 248, 255), new Color32(46, 118, 62, 255)
        };

        public static Color32 MapColor(double wx, double wz)
        {
            var s = At(wx, wz);
            var c = MapColors[(int)s.b];
            float shade = 1f + Mathf.Clamp(s.e - 0.3f, -0.3f, 0.6f) * 0.25f;
            if (IsWater(s.b) && s.b != Biome.River)
            {
                float d = Mathf.Clamp01((-0.02f - s.e) / 0.5f);
                return new Color32((byte)(80 - 62 * d), (byte)(152 - 110 * d), (byte)(190 - 100 * d), 255);
            }
            return new Color32((byte)Mathf.Clamp(c.r * shade, 0, 255), (byte)Mathf.Clamp(c.g * shade, 0, 255), (byte)Mathf.Clamp(c.b * shade, 0, 255), 255);
        }

        /// <summary>Spiral outwards from the origin to find dry, walkable land.</summary>
        public static Vector2 FindSpawn()
        {
            for (int r = 0; r < 16000; r += 24)
            {
                int steps = Math.Max(1, (int)(r * 0.05f));
                for (int k = 0; k < steps; k++)
                {
                    double a = k / (double)steps * Math.PI * 2;
                    double x = Math.Cos(a) * r, z = Math.Sin(a) * r;
                    var s = At(x, z);
                    if ((s.b == Biome.Meadow || s.b == Biome.Savanna || s.b == Biome.Forest) && HeightFrom(s, x, z) > 2f)
                        return new Vector2((float)x, (float)z);
                }
            }
            return Vector2.zero;
        }
    }
}
