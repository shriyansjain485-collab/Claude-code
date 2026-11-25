// Run-length decoders, matching index.html exactly.
using System;

namespace PiyaElite.Core.Data
{
    public static class Rle
    {
        /// <summary>
        /// Room-id grid: pairs of (value, count). index.html:
        /// for(i=0;i&lt;rid.length;i+=2){ RID.fill(rid[i], p, p+rid[i+1]); p+=rid[i+1] }
        /// </summary>
        public static short[] DecodePairs(int[] rle, int expectedLength)
        {
            if (rle == null) throw new ArgumentNullException(nameof(rle));
            if (rle.Length % 2 != 0) throw new FormatException("rid RLE must have an even number of entries (value,count pairs)");
            var o = new short[expectedLength];
            int p = 0;
            for (int i = 0; i < rle.Length; i += 2)
            {
                int v = rle[i], n = rle[i + 1];
                if (n < 0 || p + n > expectedLength) throw new FormatException($"rid RLE overruns grid at pair {i / 2}");
                for (int k = 0; k < n; k++) o[p + k] = (short)v;
                p += n;
            }
            if (p != expectedLength) throw new FormatException($"rid RLE covers {p} cells, expected {expectedLength}");
            return o;
        }

        /// <summary>
        /// Walk grid: alternating runs of 0 and 1, starting with 0. index.html:
        /// let p=0,v=0; for(const n of f.walk){ walk.fill(v,p,p+n); p+=n; v^=1 }
        /// </summary>
        public static byte[] DecodeAlternating(int[] rle, int expectedLength)
        {
            if (rle == null) throw new ArgumentNullException(nameof(rle));
            var o = new byte[expectedLength];
            int p = 0; byte v = 0;
            foreach (int n in rle)
            {
                if (n < 0 || p + n > expectedLength) throw new FormatException("walk RLE overruns grid");
                if (v == 1) for (int k = 0; k < n; k++) o[p + k] = 1;
                p += n; v ^= 1;
            }
            if (p != expectedLength) throw new FormatException($"walk RLE covers {p} cells, expected {expectedLength}");
            return o;
        }
    }
}
