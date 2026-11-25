// Shared state and helpers for building one flat's interior in build space (feet, flat-local: origin = grid (0,0) at finished floor level).
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using PiyaElite.Core.Data;
using PiyaElite.Core.Geometry;
using PiyaElite.Core.Math3;

namespace PiyaElite.Core.Build
{
    public enum LightKind { Downlight, Cove, Chandelier, Pendant, Lamp, Diya, Daylight, Mirror, UnderCabinet, Street, Window }

    /// <summary>Light placement recorded during the build; Phase 2's lighting rig turns these into Light components.</summary>
    public sealed class LightSpec
    {
        public LightKind Kind;
        public string Room;
        public V3 Pos;          // build space (flat-local feet) until converted
        public V3 Dir;          // for spots / daylight; cove: along the strip
        public double Length;   // cove strips
        public uint Color = 0xffe6c8;
        public double Range = 12;
    }

    public sealed class RoomInfo
    {
        public string Name, Dim;
        public V3 Centre;                       // build space
        public Box Bounds;                      // build space, floor to ceiling
        public List<Box> FloorBoxes = new List<Box>();
        public bool IsBalcony, IsWet, IsMain, IsBedroom;
    }

    public sealed class FlatContext
    {
        public readonly Flat F;
        public readonly BuildConfig Cfg;
        public SeededRandom R;
        public readonly Node Root;
        public readonly List<LightSpec> Lights = new List<LightSpec>();
        public readonly Dictionary<string, RoomInfo> Rooms = new Dictionary<string, RoomInfo>();
        readonly Dictionary<string, int> bedIndex = new Dictionary<string, int>();
        static readonly uint[] BedAccents = { 0x6d7f8c, 0x8a9682, 0xa98a7c, 0xa8936c, 0x857d8f };

        public FlatContext(Flat f, BuildConfig cfg)
        {
            F = f; Cfg = cfg;
            R = SeededRandom.FromString(cfg.Seed, "flat-" + f.Name);
            Root = new Node("Flat_" + f.Name);
            int n = 0;
            foreach (var r in f.Rooms) if (Regex.IsMatch(r.Name, "^bedroom", RegexOptions.IgnoreCase) && !bedIndex.ContainsKey(r.Name)) bedIndex[r.Name] = n++;
        }

        public double CEIL => Cfg.CeilingFt;
        public double K => F.Cpf;
        public double c(double gridUnits) => gridUnits / F.Cpf;               // grid -> feet
        public double RR(double a, double b) => R.Range(a, b);

        // ---------------------------------------------------------- rooms and grouping
        public Room RoomAtFeet(double x, double z) => F.RoomAt((int)Math.Floor(x * K), (int)Math.Floor(z * K));
        public Room RoomAtGrid(double gx, double gy) => F.RoomAt((int)Math.Floor(gx), (int)Math.Floor(gy));

        /// <summary>Combine group for things inside a room: Rooms/&lt;room&gt;/&lt;part&gt;.</summary>
        public static string RoomGroup(Room r, string part) => "Rooms/" + (r == null ? "Common" : r.Key ?? r.Name) + "/" + part;
        public string GroupAtFeet(double x, double z, string part) => RoomGroup(RoomAtFeet(x, z), part);

        /// <summary>Adds a node to the flat root inside the combine group of the room under (x, z).</summary>
        public Node AddAt(double x, double z, string part, Node n)
        {
            n.Combine ??= GroupAtFeet(x, z, part);
            return Root.Add(n);
        }

        public static bool Is(string name, string pattern) => name != null && Regex.IsMatch(name, pattern, RegexOptions.IgnoreCase);

        // ---------------------------------------------------------- palette() and floorMat() from index.html
        public uint RoomColour(Room rm, bool accent)
        {
            if (rm == null) return 0xf2eee7;
            string nm = rm.Name.ToLowerInvariant(); uint baseC = 0xece3d6; uint? a = null;
            if (nm.Contains("living")) { baseC = 0xe9e2d6; a = 0x5b6b66; }
            else if (nm.Contains("drawing")) { baseC = 0xebe4d8; a = 0x8b7464; }
            else if (nm.Contains("dining")) { baseC = 0xeae3d7; a = 0x7f8571; }
            else if (nm.StartsWith("bedroom")) { baseC = 0xf0ebe2; a = BedAccents[(bedIndex.TryGetValue(rm.Name, out int bi) ? bi : 0) % BedAccents.Length]; }
            else if (nm.Contains("servant room")) { baseC = 0xe6e1d6; a = 0x8d99a3; }
            else if (nm.Contains("toilet")) baseC = 0xdfe3e2;
            else if (nm.Contains("kitchen")) baseC = 0xf1ede6;
            else if (nm.Contains("balcony") || nm.Contains("dry")) baseC = 0xd8c7ab;
            else if (nm.Contains("wardrobe")) baseC = 0xe4d9c8;
            return accent && a.HasValue ? a.Value : baseC;
        }

        public static string FloorMaterial(string roomName)
        {
            string n = roomName.ToLowerInvariant();
            if (Regex.IsMatch(n, "toilet|utility|dry")) return "floorTile";
            if (n.Contains("balcony")) return "deck";
            if (n.Contains("servant room")) return "floorTile";
            if (Regex.IsMatch(n, "bed|wardrobe")) return "floorItalianBeige";
            return "floorItalianGrey";
        }

        // ---------------------------------------------------------- grp() / fpw() helpers
        static readonly Dictionary<string, double> WallRot = new Dictionary<string, double> { ["N"] = 0, ["S"] = Math.PI, ["W"] = Math.PI / 2, ["E"] = -Math.PI / 2 };
        public static double RotFor(string wall) => WallRot.TryGetValue(wall ?? "N", out var r) ? r : 0;

        /// <summary>Group placed at (cx, 0, cz) facing away from <paramref name="wall"/> (local -Z points at the wall).</summary>
        public Node Grp(double cx, double cz, string wall, string part = "Fixtures")
        {
            var g = new Node().At(cx, 0, cz).RotY(RotFor(wall));
            return AddAt(cx, cz, part, g);
        }

        public struct Footprint { public double W, D, Cx, Cz; }

        public Footprint Fpw(GridRect r, string wall)
        {
            bool ns = wall == "N" || wall == "S";
            return new Footprint { W = ns ? c(r.x1 - r.x0) : c(r.y1 - r.y0), D = ns ? c(r.y1 - r.y0) : c(r.x1 - r.x0), Cx = c((r.x0 + r.x1) / 2.0), Cz = c((r.y0 + r.y1) / 2.0) };
        }

        // ---------------------------------------------------------- small constructors (three.js-style)
        public static Node B(Node parent, double w, double h, double d, double x, double y, double z, string mat, double r = 0.035, bool cast = true)
        {
            var n = Node.Of(Prims.BevelBox(w, h, d, r), mat).At(x, y, z);
            if (!cast) n.CastShadows = false;
            return parent.Add(n);
        }

        public static Node Box(Node parent, double w, double h, double d, double x, double y, double z, string mat) => parent.Add(Node.Of(Prims.Box(w, h, d), mat).At(x, y, z));

        public static Node Cyl(Node parent, double rt, double rb, double h, double x, double y, double z, string mat, int seg = 24) =>
            parent.Add(Node.Of(Prims.Cylinder(rt, rb, h, seg), mat).At(x, y, z));

        public static Node M(Node parent, MeshData geo, string mat, double x, double y, double z) => parent.Add(Node.Of(geo, mat).At(x, y, z));

        /// <summary>leafGeo(): n alpha-tested leaf cards scattered in a disc of radius r.</summary>
        public MeshData LeafCluster(double cx, double cy, double cz, double r, int n, double hmin, double hmax)
        {
            var m = new MeshData();
            for (int i = 0; i < n; i++)
            {
                double s = RR(.5, .85) * Math.Max(.5, r * 1.1);
                double rx = RR(-1.2, 1.2), ry = RR(0, 6.28), rz = RR(-.6, .6);
                double a = RR(0, 6.28), rr = Math.Sqrt(R.Next()) * r, py = RR(hmin, hmax);
                // three: geometry.rotateX().rotateY().rotateZ() then translate
                var q = Q4.AxisAngle(new V3(0, 0, 1), rz) * Q4.AxisAngle(V3.Up, ry) * Q4.AxisAngle(new V3(1, 0, 0), rx);
                m.Append(Prims.Plane(s, s), M4.TRS(new V3(cx + Math.Cos(a) * rr, cy + py, cz + Math.Sin(a) * rr), q, V3.One), null);
            }
            return m;
        }

        public void Shrub(Node parent, double x, double z, double y0, double r) =>
            parent.Add(Node.Of(LeafCluster(x, y0, z, r * .9, (int)Math.Round(10 + r * 26), r * .15, r * 1.25), "leafCard"));

        public void Flowers(Node parent, double x, double z, double y, double r)
        {
            for (int i = 0; i < 7; i++)
            {
                var fl = Node.Of(Prims.Sphere(RR(.06, .1), 10, 8), "flower" + (int)(R.Next() * 5)).At(x + RR(-r, r), y + RR(-.1, .2), z + RR(-r, r));
                fl.Scale = new V3(1, .55, 1); fl.CastShadows = false;
                parent.Add(fl);
            }
        }

        public void Light(LightKind k, string room, V3 pos, uint colour, double range, V3 dir = default, double length = 0) =>
            Lights.Add(new LightSpec { Kind = k, Room = room, Pos = pos, Color = colour, Range = range, Dir = dir, Length = length });
    }
}
