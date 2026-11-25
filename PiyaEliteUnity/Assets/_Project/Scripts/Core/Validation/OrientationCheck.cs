// Guards against a mirrored plan (which would flip the Vastu facing). Compares Unity-space positions with facts read off the drawings
// (flats.json grid: x to the right, y DOWN the drawing). In Unity's Top view (X right, Z up the screen) the plan must read the same:
// drawing-right = +X, drawing-up = +Z.
using System;
using System.Collections.Generic;
using PiyaElite.Core.Data;
using PiyaElite.Core.Geometry;
using PiyaElite.Core.Math3;

namespace PiyaElite.Core.Validation
{
    public static class OrientationCheck
    {
        public struct Fact
        {
            public string Flat, Room, Quadrant;   // quadrant of the flat on the drawing: top-left, top-right, bottom-left, bottom-right
            public Fact(string f, string r, string q) { Flat = f; Room = r; Quadrant = q; }
        }

        /// <summary>Known room positions from the drawings (centroids in flats.json relative to each plan's half-width / half-height).</summary>
        public static readonly Fact[] Facts =
        {
            new Fact("A", "Kitchen", "bottom-left"), new Fact("A", "Drawing Room", "bottom-right"), new Fact("A", "Bedroom 1", "top-right"),
            new Fact("B", "Kitchen", "bottom-left"), new Fact("B", "Drawing Room", "bottom-right"), new Fact("B", "Bedroom 1", "top-right"),
            new Fact("C", "Kitchen", "top-right"), new Fact("C", "Drawing Room", "top-left"), new Fact("C", "Bedroom 1", "top-left"),
            new Fact("D", "Kitchen", "bottom-left"), new Fact("D", "Drawing Room", "top-right"), new Fact("D", "Bedroom 1", "top-left"),
            new Fact("A1", "Kitchen", "bottom-left"), new Fact("A1", "Drawing Room", "bottom-right"), new Fact("A1", "Bedroom 1", "top-right"),
            new Fact("B1", "Kitchen", "bottom-left"), new Fact("B1", "Drawing Room", "bottom-right"), new Fact("B1", "Bedroom 1", "top-right"),
        };

        /// <summary>
        /// Checks one flat. <paramref name="unityPos"/> returns a room's centre in Unity space (null when missing);
        /// <paramref name="unityMin"/>/<paramref name="unityMax"/> are the flat's Unity-space bounds.
        /// </summary>
        public static bool CheckFlat(Flat f, Func<Room, V3?> unityPos, V3 unityMin, V3 unityMax, List<string> report)
        {
            bool ok = true;
            double midX = (unityMin.x + unityMax.x) / 2, midZ = (unityMin.z + unityMax.z) / 2;

            // 1) quadrant facts
            foreach (var fact in Facts)
            {
                if (fact.Flat != f.Name) continue;
                var rm = f.RoomNamed(fact.Room);
                if (rm == null) { report.Add($"{f.Name}: '{fact.Room}' missing in data"); ok = false; continue; }
                var p = unityPos(rm);
                if (!p.HasValue) { report.Add($"{f.Name}: '{fact.Room}' not found in the build"); ok = false; continue; }
                string q = (p.Value.z > midZ ? "top" : "bottom") + "-" + (p.Value.x < midX ? "left" : "right");
                bool pass = q == fact.Quadrant;
                ok &= pass;
                report.Add($"{(pass ? "PASS" : "FAIL")} {f.Name} {fact.Room}: drawing {fact.Quadrant}, Unity top view {q}");
            }

            // 2) main balcony side letter (N = up the drawing = +Z in Unity)
            if (f.Balconies.Count > 0)
            {
                var b = f.Balconies[0];
                var rm = f.RoomAt(b.X, b.Y);
                var p = rm != null ? unityPos(rm) : null;
                if (p.HasValue)
                {
                    bool pass = b.Side == "N" ? p.Value.z > midZ : b.Side == "S" ? p.Value.z < midZ : b.Side == "E" ? p.Value.x > midX : p.Value.x < midX;
                    ok &= pass;
                    report.Add($"{(pass ? "PASS" : "FAIL")} {f.Name} main balcony ({b.Name}) drawn on the {b.Side} side");
                }
            }

            // 3) handedness: every triple of rooms keeps its winding (a mirror flips it)
            int bad = 0, total = 0;
            var rooms = f.Rooms.FindAll(r => r.FloorRects.Count > 0);
            for (int i = 0; i + 2 < rooms.Count; i += 3)
            {
                var a = rooms[i]; var b2 = rooms[i + 1]; var c = rooms[i + 2];
                var pa = unityPos(a); var pb = unityPos(b2); var pc = unityPos(c);
                if (!pa.HasValue || !pb.HasValue || !pc.HasValue) continue;
                double drawing = Cross(a.Cx, -a.Cy, b2.Cx, -b2.Cy, c.Cx, -c.Cy);           // drawing with y up
                double unity = Cross(pa.Value.x, pa.Value.z, pb.Value.x, pb.Value.z, pc.Value.x, pc.Value.z);
                if (Math.Abs(drawing) < 1e-6) continue;
                total++;
                if (Math.Sign(drawing) != Math.Sign(unity)) bad++;
            }
            bool hand = bad == 0;
            ok &= hand;
            report.Add($"{(hand ? "PASS" : "FAIL")} {f.Name} handedness: {total - bad}/{total} room triangles keep their winding");
            return ok;
        }

        /// <summary>
        /// Geometry check for a built flat: each room's floor centroid in Unity must sit in the same quadrant of the flat as on the drawing
        /// (floor rectangles of flats.json), and every triple of rooms must keep its winding.
        /// </summary>
        public static bool CheckGeometry(Flat f, Func<Room, V3?> unityFloorCentre, V3 unityMin, V3 unityMax, List<string> report)
        {
            double midX = (unityMin.x + unityMax.x) / 2, midZ = (unityMin.z + unityMax.z) / 2;
            var pts = new List<(Room r, double dx, double dy, V3 u)>();
            foreach (var r in f.Rooms)
            {
                if (r.FloorRects.Count == 0) continue;
                var u = unityFloorCentre(r); if (!u.HasValue) continue;
                double x0 = double.MaxValue, y0 = double.MaxValue, x1 = double.MinValue, y1 = double.MinValue;
                foreach (var q in r.FloorRects) { x0 = Math.Min(x0, q.x0); y0 = Math.Min(y0, q.y0); x1 = Math.Max(x1, q.x1); y1 = Math.Max(y1, q.y1); }
                pts.Add((r, (x0 + x1) / 2, (y0 + y1) / 2, u.Value));
            }
            int quadBad = 0;
            foreach (var p in pts)
            {
                string dq = (p.dy < f.H / 2.0 ? "top" : "bottom") + "-" + (p.dx < f.W / 2.0 ? "left" : "right");
                string uq = (p.u.z > midZ ? "top" : "bottom") + "-" + (p.u.x < midX ? "left" : "right");
                if (dq != uq && Math.Abs(p.dx - f.W / 2.0) > 2 && Math.Abs(p.dy - f.H / 2.0) > 2) { quadBad++; report.Add($"FAIL {f.Name} {p.r.Key}: drawing {dq}, Unity {uq}"); }
            }
            int bad = 0, total = 0;
            for (int i = 0; i < pts.Count; i++)
                for (int j = i + 1; j < pts.Count; j++)
                    for (int k = j + 1; k < pts.Count; k++)
                    {
                        double d = Cross(pts[i].dx, -pts[i].dy, pts[j].dx, -pts[j].dy, pts[k].dx, -pts[k].dy);
                        if (Math.Abs(d) < 4) continue;
                        double u = Cross(pts[i].u.x, pts[i].u.z, pts[j].u.x, pts[j].u.z, pts[k].u.x, pts[k].u.z);
                        total++; if (Math.Sign(d) != Math.Sign(u)) bad++;
                    }
            report.Add($"{(quadBad == 0 ? "PASS" : "FAIL")} {f.Name} floor geometry: {pts.Count - quadBad}/{pts.Count} rooms in the drawing's quadrant");
            report.Add($"{(bad == 0 ? "PASS" : "FAIL")} {f.Name} floor geometry handedness: {total - bad}/{total} room triangles keep their winding");
            return quadBad == 0 && bad == 0;
        }

        static double Cross(double ax, double ay, double bx, double by, double cx, double cy) => (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);

        /// <summary>Checks the coordinate mapping itself (grid -> build space -> Unity space) for every flat.</summary>
        public static bool CheckMapping(List<Flat> flats, List<string> report)
        {
            bool ok = true;
            foreach (var f in flats)
            {
                double k = f.Cpf;
                V3? Pos(Room r) => UnitySpace.Point(new V3(r.Cx / k, 0, r.Cy / k));
                var a = UnitySpace.Point(new V3(0, 0, 0)); var b = UnitySpace.Point(new V3(f.W / k, 0, f.H / k));
                var min = new V3(Math.Min(a.x, b.x), 0, Math.Min(a.z, b.z)); var max = new V3(Math.Max(a.x, b.x), 0, Math.Max(a.z, b.z));
                ok &= CheckFlat(f, Pos, min, max, report);
            }
            return ok;
        }
    }
}
