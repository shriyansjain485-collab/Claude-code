// flats.json -> List<Flat>
using System;
using System.Collections.Generic;
using PiyaElite.Core.Json;

namespace PiyaElite.Core.Data
{
    public static class FlatDataParser
    {
        public static List<Flat> Parse(string json)
        {
            var arr = J.Arr(MiniJson.Parse(json));
            var list = new List<Flat>();
            foreach (var o in arr) list.Add(ParseFlat(J.Obj(o)));
            return list;
        }

        static GridRect Rect(object o) { var a = J.Ints(o); return new GridRect(a[0], a[1], a[2], a[3]); }
        static List<GridRect> Rects(object o) { var l = new List<GridRect>(); foreach (var x in J.Arr(o)) l.Add(Rect(x)); return l; }

        public static Flat ParseFlat(Dictionary<string, object> d)
        {
            var f = new Flat
            {
                Name = J.Str(d, "name"),
                FloorsNote = J.Str(d, "floorsNote"),
                Parity = J.Str(d, "parity", "even"),
                Cpf = J.Int(d, "cpf", 6),
                W = J.Int(d, "w"),
                H = J.Int(d, "h"),
                Sbua = J.Int(d, "sbua"),
                Carpet = J.Int(d, "carpet"),
                BalcArea = J.Int(d, "balcArea"),
                Walls = Rects(J.Get(d, "walls")),
                Wins = Rects(J.Get(d, "wins")),
                Slides = Rects(J.Get(d, "slides")),
                Headers = Rects(J.Get(d, "headers")),
                Rails = Rects(J.Get(d, "rails")),
                RidRle = J.Ints(J.Get(d, "rid")),
                WalkRle = J.Ints(J.Get(d, "walk")),
                Place = J.Nums(J.Get(d, "place")),
            };

            var rooms = J.Arr(J.Get(d, "rooms"));
            var fr = J.Obj(J.Get(d, "floorRects"));
            for (int i = 0; i < rooms.Count; i++)
            {
                var r = J.Obj(rooms[i]);
                var room = new Room { Name = J.Str(r, "name"), Dim = J.Str(r, "dim"), Cx = J.Num(r, "cx"), Cy = J.Num(r, "cy"), Id = i + 1 };
                string key = (i + 1).ToString();
                if (fr != null && fr.ContainsKey(key)) room.FloorRects = Rects(fr[key]);
                f.Rooms.Add(room);
            }
            var seen = new Dictionary<string, int>();
            foreach (var room in f.Rooms)
            {
                seen[room.Name] = seen.TryGetValue(room.Name, out int n) ? n + 1 : 1;
                room.Key = seen[room.Name] == 1 ? room.Name : room.Name + " " + seen[room.Name];
            }

            foreach (var o in J.Arr(J.Get(d, "furn")))
            {
                var a = J.Arr(o);
                f.Furn.Add(new Furn { R = new GridRect((int)J.Num(a[0]), (int)J.Num(a[1]), (int)J.Num(a[2]), (int)J.Num(a[3])), H = J.Num(a[4]), Kind = a[5] as string });
            }
            foreach (var o in J.Arr(J.Get(d, "sofas")))
            {
                var a = J.Arr(o);
                f.Sofas.Add(new Sofa { R = new GridRect((int)J.Num(a[0]), (int)J.Num(a[1]), (int)J.Num(a[2]), (int)J.Num(a[3])), Side = a[4] as string });
            }
            foreach (var o in J.Arr(J.Get(d, "tvs")))
            {
                var t = J.Obj(o);
                f.Tvs.Add(new Tv { Side = J.Str(t, "side"), Room = J.Str(t, "room"), Face = J.Int(t, "face"), C = J.Num(t, "c"), Pw = J.Num(t, "pw"), Tw = J.Num(t, "tw") });
            }
            foreach (var o in J.Arr(J.Get(d, "extras")))
            {
                var e = J.Obj(o);
                f.Extras.Add(new Extra
                {
                    T = J.Str(e, "t"), X0 = J.Num(e, "x0"), Y0 = J.Num(e, "y0"), X1 = J.Num(e, "x1"), Y1 = J.Num(e, "y1"),
                    X = J.Num(e, "x"), Y = J.Num(e, "y"), R = J.Num(e, "r"), Fx = J.Num(e, "fx"), Fy = J.Num(e, "fy"),
                    C = J.Str(e, "c"), H = J.Bool(e, "h"), Tall = J.Bool(e, "tall"), Small = J.Bool(e, "small")
                });
            }
            foreach (var o in J.Arr(J.Get(d, "beds")))
            {
                var b = J.Obj(o);
                f.Beds.Add(new Bed { R = new GridRect(J.Int(b, "x0"), J.Int(b, "y0"), J.Int(b, "x1"), J.Int(b, "y1")), Head = J.Str(b, "head"), Room = J.Str(b, "room"), Small = J.Bool(b, "small") });
            }
            foreach (var o in J.Arr(J.Get(d, "accents")))
            {
                var a = J.Obj(o);
                f.Accents.Add(new Accent { Side = J.Str(a, "side"), Room = J.Str(a, "room"), Kind = J.Str(a, "kind"), Face = J.Int(a, "face"), A = J.Int(a, "a"), B = J.Int(a, "b") });
            }
            foreach (var o in J.Arr(J.Get(d, "balconies")))
            {
                var b = J.Obj(o);
                f.Balconies.Add(new Balcony { Name = J.Str(b, "name"), Dim = J.Str(b, "dim"), Side = J.Str(b, "side"), X = J.Int(b, "x"), Y = J.Int(b, "y"), Yaw = J.Num(b, "yaw") });
            }
            foreach (var o in J.Arr(J.Get(d, "baths")))
            {
                var b = J.Obj(o);
                var bath = new Bath { Room = J.Str(b, "room"), Powder = J.Bool(b, "powder") };
                foreach (var io in J.Arr(J.Get(b, "items")))
                {
                    var it = J.Obj(io);
                    var item = new BathItem { T = J.Str(it, "t"), Wall = J.Str(it, "wall"), At = J.Num(it, "at"), A = J.Num(it, "a"), B = J.Num(it, "b"), Axis = J.Str(it, "axis") };
                    if (J.Has(it, "x0")) item.R = new GridRect(J.Int(it, "x0"), J.Int(it, "y0"), J.Int(it, "x1"), J.Int(it, "y1"));
                    bath.Items.Add(item);
                }
                f.Baths.Add(bath);
            }
            foreach (var o in J.Arr(J.Get(d, "kitchen")))
            {
                var k = J.Obj(o);
                var item = new KitchenItem { T = J.Str(k, "t"), Room = J.Str(k, "room"), Wall = J.Str(k, "wall"), C = J.Num(k, "c"), E = J.Int(k, "e"), H = J.Bool(k, "h") };
                if (J.Has(k, "x0")) item.R = new GridRect(J.Int(k, "x0"), J.Int(k, "y0"), J.Int(k, "x1"), J.Int(k, "y1"));
                foreach (var so in J.Arr(J.Get(k, "segs")))
                {
                    var s = J.Obj(so);
                    item.Segs.Add(new KitchenSeg { Wall = J.Str(s, "wall"), E = J.Int(s, "e"), A = J.Int(s, "a"), B = J.Int(s, "b"), Win = J.Has(s, "win") ? J.Ints(J.Get(s, "win")) : null });
                }
                f.Kitchen.Add(item);
            }
            foreach (var o in J.Arr(J.Get(d, "doors")))
            {
                var r = J.Obj(o);
                f.Doors.Add(new Door { Hx = J.Num(r, "hx"), Hy = J.Num(r, "hy"), Ox = J.Num(r, "ox"), Oy = J.Num(r, "oy"), Cx = J.Num(r, "cx"), Cy = J.Num(r, "cy"), W = J.Num(r, "w") });
            }
            foreach (var o in J.Arr(J.Get(d, "path"))) f.Path.Add(J.Ints(o));
            foreach (var o in J.Arr(J.Get(d, "stops")))
            {
                var a = J.Arr(o);
                var st = new Stop { X = (int)J.Num(a[0]), Y = (int)J.Num(a[1]), Name = a[2] as string, PathIndex = (int)J.Num(a[3]) };
                if (a.Count > 4 && a[4] is List<object> look) { st.HasLook = true; st.LookX = (int)J.Num(look[0]); st.LookY = (int)J.Num(look[1]); }
                f.Stops.Add(st);
            }
            if (J.Has(d, "puja"))
            {
                var p = J.Obj(J.Get(d, "puja"));
                f.Puja = new Puja { Room = J.Str(p, "room"), Wall = J.Str(p, "wall"), R = new GridRect(J.Int(p, "x0"), J.Int(p, "y0"), J.Int(p, "x1"), J.Int(p, "y1")) };
            }
            if (J.Has(d, "person"))
            {
                var p = J.Obj(J.Get(d, "person"));
                f.Person = new Person { X = J.Int(p, "x"), Y = J.Int(p, "y"), Yaw = J.Num(p, "yaw"), Balcony = J.Str(p, "balcony") };
            }
            if (J.Has(d, "entry"))
            {
                var e = J.Obj(J.Get(d, "entry"));
                f.Entry = new Entry { X = J.Num(e, "x"), Y = J.Num(e, "y"), W = J.Num(e, "w"), Dz = J.Int(e, "dz") };
            }
            var bldg = J.Obj(J.Get(d, "bldg"));
            if (bldg != null)
            {
                f.Even = ParseLayout(J.Obj(J.Get(bldg, "even")));
                f.Odd = ParseLayout(J.Obj(J.Get(bldg, "odd")));
            }

            int cells = f.W * f.H;
            f.Rid = Rle.DecodePairs(f.RidRle, cells);
            f.Walk = Rle.DecodeAlternating(f.WalkRle, cells);
            return f;
        }

        static BuildingLayout ParseLayout(Dictionary<string, object> d)
        {
            var l = new BuildingLayout();
            if (d == null) return l;
            var pos = J.Obj(J.Get(d, "pos"));
            if (pos != null) foreach (var kv in pos) l.Pos[kv.Key] = J.Nums(kv.Value);
            var band = J.Nums(J.Get(d, "band"));
            if (band.Length == 4) l.Band = band;
            return l;
        }

        /// <summary>Valid floors from floorsNote, e.g. "2nd–12th even floors", "1st–11th odd floors", "2nd–12th floors".</summary>
        public static List<int> FloorsFromNote(string note, string parity)
        {
            var nums = new List<int>();
            var cur = "";
            foreach (char ch in note + " ")
            {
                if (char.IsDigit(ch)) cur += ch;
                else if (cur.Length > 0) { nums.Add(int.Parse(cur)); cur = ""; }
            }
            var floors = new List<int>();
            if (nums.Count < 2) return floors;
            string n = note.ToLowerInvariant();
            bool even = n.Contains("even"), odd = n.Contains("odd");
            for (int k = nums[0]; k <= nums[1]; k++)
            {
                if (even && k % 2 != 0) continue;
                if (odd && k % 2 == 0) continue;
                if (!even && !odd && parity == "even" && k % 2 != 0) continue;   // "2nd–12th floors" on an even-parity plan
                if (!even && !odd && parity == "odd" && k % 2 == 0) continue;
                floors.Add(k);
            }
            return floors;
        }
    }
}
