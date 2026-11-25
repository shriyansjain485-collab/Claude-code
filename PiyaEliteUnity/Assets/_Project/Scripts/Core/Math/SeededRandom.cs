// mulberry32, identical to index.html so layouts match the web version for the same seed.
namespace PiyaElite.Core.Math3
{
    public sealed class SeededRandom
    {
        uint a;
        public SeededRandom(uint seed) { a = seed; }

        /// <summary>Same as reseed(s) in index.html: h = SEED; for each char h = imul(h ^ c, 2654435761).</summary>
        public static SeededRandom FromString(uint seed, string s)
        {
            uint h = seed;
            foreach (char ch in s) h = unchecked((h ^ ch) * 2654435761u);
            return new SeededRandom(h);
        }

        /// <summary>Uniform [0,1).</summary>
        public double Next()
        {
            unchecked
            {
                a += 0x6D2B79F5u;
                uint t = a;
                t = (t ^ (t >> 15)) * (1u | t);
                t = (t + ((t ^ (t >> 7)) * (61u | t))) ^ t;
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }

        public double Range(double lo, double hi) => lo + Next() * (hi - lo);
        public int Int(int lo, int hiExclusive) => lo + (int)(Next() * (hiExclusive - lo));
    }
}
