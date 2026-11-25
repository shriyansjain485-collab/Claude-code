// Typed model of flats.json. Grid units: cpf cells per foot, x to the right, y down the drawing.
using System.Collections.Generic;

namespace PiyaElite.Core.Data
{
    /// <summary>Axis-aligned rectangle in grid cells: x0,y0 inclusive, x1,y1 exclusive.</summary>
    public struct GridRect
    {
        public int x0, y0, x1, y1;
        public GridRect(int x0, int y0, int x1, int y1) { this.x0 = x0; this.y0 = y0; this.x1 = x1; this.y1 = y1; }
        public int W => x1 - x0;
        public int H => y1 - y0;
        public bool Horizontal => W > H;
    }

    public sealed class Room
    {
        public string Name;
        public string Key;       // unique per flat: "Toilet", "Toilet 2", ...
        public string Dim;       // as written on the drawing, e.g. 15'0" X 24'-7"
        public double Cx, Cy;    // grid
        public int Id;           // 1-based id used in the rid grid
        public List<GridRect> FloorRects = new List<GridRect>();
    }

    public sealed class Door { public double Hx, Hy, Ox, Oy, Cx, Cy, W; public bool Main; }
    public sealed class Entry { public double X, Y, W; public int Dz; }
    public sealed class Furn { public GridRect R; public double H; public string Kind; }
    public sealed class Sofa { public GridRect R; public string Side; }
    public sealed class Tv { public string Side, Room; public int Face; public double C, Pw, Tw; }
    public sealed class Bed { public GridRect R; public string Head, Room; public bool Small; }
    public sealed class Accent { public string Side, Room, Kind; public int Face, A, B; }
    public sealed class Balcony { public string Name, Dim, Side; public int X, Y; public double Yaw; }
    public sealed class Person { public int X, Y; public double Yaw; public string Balcony; }
    public sealed class Puja { public string Room, Wall; public GridRect R; }

    public sealed class Extra
    {
        public string T;                 // rug, dining, planter, pot, rtable, chair, coffee
        public double X0, Y0, X1, Y1;    // rectangles
        public double X, Y, R;           // points / radius
        public double Fx, Fy;            // chair faces this point
        public string C;                 // rug colour key
        public bool H, Tall, Small;
    }

    public sealed class BathItem
    {
        public string T;                 // wc, vanity, shower, glass
        public string Wall;
        public GridRect R;
        public double At, A, B; public string Axis;   // glass partition
    }

    public sealed class Bath { public string Room; public bool Powder; public List<BathItem> Items = new List<BathItem>(); }

    public sealed class KitchenSeg { public string Wall; public int E, A, B; public int[] Win; }
    public sealed class KitchenItem
    {
        public string T;                 // counters, hob, sink, fridge, tower, island
        public string Room, Wall;
        public double C; public int E;
        public List<KitchenSeg> Segs = new List<KitchenSeg>();
        public GridRect R; public bool H; // island
    }

    public sealed class Stop { public int X, Y, PathIndex; public string Name; public bool HasLook; public int LookX, LookY; }

    public sealed class BuildingLayout
    {
        public Dictionary<string, double[]> Pos = new Dictionary<string, double[]>();
        public double[] Band = new double[4];
    }

    public sealed class Flat
    {
        public string Name, FloorsNote, Parity;
        public int Cpf, W, H;
        public int Sbua, Carpet, BalcArea;
        public List<GridRect> Walls = new List<GridRect>(), Wins = new List<GridRect>(), Slides = new List<GridRect>(), Headers = new List<GridRect>(), Rails = new List<GridRect>();
        public List<Room> Rooms = new List<Room>();
        public List<Furn> Furn = new List<Furn>();
        public List<Sofa> Sofas = new List<Sofa>();
        public List<Tv> Tvs = new List<Tv>();
        public List<Extra> Extras = new List<Extra>();
        public List<Bed> Beds = new List<Bed>();
        public List<Accent> Accents = new List<Accent>();
        public List<Balcony> Balconies = new List<Balcony>();
        public List<Bath> Baths = new List<Bath>();
        public List<KitchenItem> Kitchen = new List<KitchenItem>();
        public List<Door> Doors = new List<Door>();
        public List<int[]> Path = new List<int[]>();
        public List<Stop> Stops = new List<Stop>();
        public Puja Puja;
        public Person Person;
        public Entry Entry;
        public double[] Place = new double[2];
        public BuildingLayout Even = new BuildingLayout(), Odd = new BuildingLayout();
        public int[] RidRle, WalkRle;

        // decoded grids (row-major, index = y * W + x)
        public short[] Rid;
        public byte[] Walk;

        public int RidAt(int x, int y) => (x < 0 || y < 0 || x >= W || y >= H) ? 0 : Rid[y * W + x];
        public Room RoomById(int id) => id >= 1 && id <= Rooms.Count ? Rooms[id - 1] : null;
        public Room RoomAt(int x, int y) => RoomById(RidAt(x, y));
        public Room RoomNamed(string n) => Rooms.Find(r => r.Name == n);
        public bool Walkable(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && Walk[y * W + x] == 1;
        public BuildingLayout Layout(string parity) => parity == "odd" ? Odd : Even;
    }
}
