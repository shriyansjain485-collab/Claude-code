// site.json (the SITE object extracted from index.html): block outlines A–H, site boundary, amenity labels.
// Coordinates are site-plan units (metres on the site drawing), x = East-ish ("E"), y = South-ish ("S") as used by siteXform().
using System.Collections.Generic;
using PiyaElite.Core.Json;
using PiyaElite.Core.Math3;

namespace PiyaElite.Core.Data
{
    public sealed class SiteBlock
    {
        public string Name;
        public List<V2> Poly = new List<V2>();
        public double Cx, Cy;
    }

    public sealed class SiteData
    {
        public Dictionary<string, SiteBlock> Blocks = new Dictionary<string, SiteBlock>();
        public List<V2> Boundary = new List<V2>();
        public Dictionary<string, List<V2>> Amenities = new Dictionary<string, List<V2>>();

        public SiteBlock Block(string n) => Blocks.TryGetValue(n, out var b) ? b : null;
        public V2? Amenity(string label, int i = 0) => Amenities.TryGetValue(label, out var l) && i < l.Count ? l[i] : (V2?)null;

        public static SiteData Parse(string json)
        {
            var d = J.Obj(MiniJson.Parse(json));
            var s = new SiteData();
            foreach (var kv in d)
            {
                if (kv.Key == "_boundary") { s.Boundary = Pts(kv.Value); continue; }
                if (kv.Key == "_amen")
                {
                    foreach (var a in J.Obj(kv.Value)) s.Amenities[a.Key] = Pts(a.Value);
                    continue;
                }
                var b = J.Obj(kv.Value);
                if (b == null || !b.ContainsKey("poly")) continue;
                s.Blocks[kv.Key] = new SiteBlock { Name = kv.Key, Poly = Pts(J.Get(b, "poly")), Cx = J.Num(b, "cx"), Cy = J.Num(b, "cy") };
            }
            return s;
        }

        static List<V2> Pts(object o)
        {
            var l = new List<V2>();
            foreach (var p in J.Arr(o)) { var a = J.Nums(p); l.Add(new V2(a[0], a[1])); }
            return l;
        }
    }
}
