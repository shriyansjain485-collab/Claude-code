// Finishing details not in the web version: switch boards and sockets, split AC units (outdoor units on the service balcony),
// towel rails, ceiling exhaust grilles, kitchen sockets and granite door thresholds.
using System;
using System.Collections.Generic;
using PiyaElite.Core.Data;
using PiyaElite.Core.Geometry;
using PiyaElite.Core.Math3;

namespace PiyaElite.Core.Build
{
    public static class DetailBuilder
    {
        public static void Build(FlatContext ctx)
        {
            var solid = SolidGrid(ctx.F);
            SwitchesAndThresholds(ctx, solid);
            AirConditioners(ctx, solid);
            TowelRails(ctx);
            ExhaustGrilles(ctx);
            KitchenSockets(ctx);
        }

        static bool[] SolidGrid(Flat f)
        {
            var s = new bool[f.W * f.H];
            foreach (var r in f.Walls)
                for (int y = Math.Max(0, r.y0); y < Math.Min(f.H, r.y1); y++)
                    for (int x = Math.Max(0, r.x0); x < Math.Min(f.W, r.x1); x++) s[y * f.W + x] = true;
            return s;
        }

        static bool IsSolid(FlatContext ctx, bool[] solid, double xFt, double zFt)
        {
            int x = (int)Math.Floor(xFt * ctx.K), y = (int)Math.Floor(zFt * ctx.K);
            return x >= 0 && y >= 0 && x < ctx.F.W && y < ctx.F.H && solid[y * ctx.F.W + x];
        }

        /// <summary>From a point inside a wall, walks along dir until leaving the wall; returns the wall surface point (or null).</summary>
        static V2? WallFace(FlatContext ctx, bool[] solid, V2 start, V2 dir, double maxFt = 1.5)
        {
            if (!IsSolid(ctx, solid, start.x, start.y)) return null;
            for (double t = 0; t < maxFt; t += 1.0 / ctx.K / 2)
            {
                var p = start + dir * t;
                if (!IsSolid(ctx, solid, p.x, p.y)) return p;
            }
            return null;
        }

        // ------------------------------------------------------------------ switch boards beside each door latch, sockets below; granite thresholds
        static void SwitchesAndThresholds(FlatContext ctx, bool[] solid)
        {
            var cfg = ctx.Cfg;
            foreach (var d in ctx.F.Doors)
            {
                V2 h = new V2(ctx.c(d.Hx), ctx.c(d.Hy)), C = new V2(ctx.c(d.Cx), ctx.c(d.Cy)), O = new V2(ctx.c(d.Ox), ctx.c(d.Oy));
                double w = (C - h).Length; if (w < 1.4 || w > 4.8) continue;
                var u = (C - h) * (1 / w); var o = O - h; var v = o * (1 / Math.Max(1e-6, o.Length));
                double mx = (h.x + C.x) / 2, mz = (h.y + C.y) / 2, ang = Math.Atan2(u.y, u.x);

                // granite threshold across the opening
                var room = ctx.RoomAtFeet(mx + v.x * 1.2, mz + v.y * 1.2);
                ctx.Root.Add(Node.Of(Prims.Box(w + .3, .04, .5), "graniteSill", "Threshold").At(mx, 0, mz).RotY(-ang).InGroup(FlatContext.RoomGroup(room, "Doors")).NoShadows());

                // switch board on the wall beside the latch, on the side the door opens into
                var inWall = C + u * .75;
                var face = WallFace(ctx, solid, inWall, v);
                if (face == null) continue;
                var p = face.Value;
                var sideRoom = ctx.RoomAtFeet(p.x + v.x * .3, p.y + v.y * .3);
                if (sideRoom == null) continue;
                double yaw = Math.Atan2(v.x, v.y);   // local +Z points out of the wall into the room
                var g = ctx.Root.Add(new Node("SwitchBoard").At(p.x, 0, p.y).RotY(yaw).InGroup(FlatContext.RoomGroup(sideRoom, "Fixtures")).NoShadows());
                FlatContext.B(g, .62, .42, .04, 0, cfg.SwitchHeightFt, .02, "switchPlate", .01);
                for (int i = 0; i < 4; i++) FlatContext.B(g, .1, .16, .015, -.21 + i * .14, cfg.SwitchHeightFt, .045, "socket", .004);
                FlatContext.B(g, .32, .32, .04, 0, cfg.SocketHeightFt, .02, "switchPlate", .01);
                FlatContext.Cyl(g, .07, .07, .012, 0, cfg.SocketHeightFt, .045, "black", 12).Rot = Q4.Euler(Math.PI / 2, 0, 0);
            }
        }

        // ------------------------------------------------------------------ split AC units
        static void AirConditioners(FlatContext ctx, bool[] solid)
        {
            int count = 0;
            foreach (var rm in ctx.F.Rooms)
            {
                if (!FlatContext.Is(rm.Name, "^bedroom|living|drawing")) continue;
                if (rm.FloorRects.Count == 0) continue;
                var q = ShellBuilder.LargestRect(ctx, rm);
                // choose the edge with the most solid wall behind it (no windows / doors), mount the unit centred on it
                double bestScore = -1; V2 bestPos = default, bestDir = default;
                foreach (var (dx, dz) in new[] { (0, -1), (0, 1), (-1, 0), (1, 0) })
                {
                    bool alongX = dz != 0; double a0 = alongX ? q.x0 : q.z0, a1 = alongX ? q.x1 : q.z1, line = dz < 0 ? q.z0 : dz > 0 ? q.z1 : dx < 0 ? q.x0 : q.x1;
                    double centre = (a0 + a1) / 2; int hits = 0, n = 0;
                    for (double t = centre - 1.6; t <= centre + 1.6; t += .2, n++)
                    {
                        double px = alongX ? t : line + dx * .2, pz = alongX ? line + dz * .2 : t;
                        if (IsSolid(ctx, solid, px, pz)) hits++;
                    }
                    double score = (double)hits / n + (a1 - a0) * .001;
                    if (hits == n && score > bestScore) { bestScore = score; bestPos = alongX ? new V2(centre, line) : new V2(line, centre); bestDir = new V2(-dx, -dz); }
                }
                if (bestScore < 0) continue;
                double yaw = Math.Atan2(bestDir.x, bestDir.y);
                var g = ctx.Root.Add(new Node("SplitAC").At(bestPos.x, 0, bestPos.y).RotY(yaw).InGroup(FlatContext.RoomGroup(rm, "Fixtures")));
                double y = ctx.Cfg.AcHeightFt;
                FlatContext.B(g, 2.7, .95, .72, 0, y, .38, "acIndoor", .12);
                FlatContext.B(g, 2.4, .12, .05, 0, y - .36, .74, "acGrille", .02, false);
                FlatContext.B(g, .12, .05, .02, .95, y + .2, .745, "kitchenScreen", .01, false);
                count++;
            }
            if (count == 0) return;

            // outdoor units on the service (dry) balcony, else the smallest balcony
            Room svc = ctx.F.Rooms.Find(r => FlatContext.Is(r.Name, "dry balcony"));
            if (svc == null)
            {
                double area = double.MaxValue;
                foreach (var r in ctx.F.Rooms)
                    if (FlatContext.Is(r.Name, "balcony") && r.FloorRects.Count > 0) { var b = ShellBuilder.LargestRect(ctx, r); double a = b.Size.x * b.Size.z; if (a < area) { area = a; svc = r; } }
            }
            if (svc == null || svc.FloorRects.Count == 0) return;
            var rect = ShellBuilder.LargestRect(ctx, svc);
            bool longX = rect.Size.x >= rect.Size.z;
            double len = longX ? rect.Size.x : rect.Size.z;
            int perRow = Math.Max(1, (int)Math.Floor((len - .4) / 2.8)), rows = (int)Math.Ceiling(count / (double)perRow);
            // stand the units against the edge that has solid wall behind it
            bool edgeLow = longX ? IsSolid(ctx, solid, (rect.x0 + rect.x1) / 2, rect.z0 - .2) : IsSolid(ctx, solid, rect.x0 - .2, (rect.z0 + rect.z1) / 2);
            var outG = ctx.Root.Add(new Node("ACOutdoorUnits").InGroup(FlatContext.RoomGroup(svc, "Fixtures")));
            int k = 0;
            for (int row = 0; row < rows && k < count; row++)
                for (int i = 0; i < perRow && k < count; i++, k++)
                {
                    double along = (longX ? rect.x0 : rect.z0) + .3 + 1.3 + i * 2.8, depth = edgeLow ? (longX ? rect.z0 : rect.x0) + .55 : (longX ? rect.z1 : rect.x1) - .55, yb = .3 + row * 2.2;
                    double px = longX ? along : depth, pz = longX ? depth : along;
                    double yaw = longX ? (edgeLow ? 0 : Math.PI) : (edgeLow ? Math.PI / 2 : -Math.PI / 2);
                    var u = outG.Add(new Node("Outdoor").At(px, 0, pz).RotY(yaw));
                    FlatContext.B(u, 2.6, 1.8, .95, 0, yb + .9, 0, "acOutdoor", .05);
                    FlatContext.M(u, Prims.Cylinder(.62, .62, .03, 28), "acGrille", -.4, yb + .9, .49).Rot = Q4.Euler(Math.PI / 2, 0, 0);
                    FlatContext.B(u, .06, .3, 1.1, -1.25, yb - .15, 0, "metal", .01);
                    FlatContext.B(u, .06, .3, 1.1, 1.25, yb - .15, 0, "metal", .01);
                }
        }

        // ------------------------------------------------------------------ towel rails beside vanities
        static void TowelRails(FlatContext ctx)
        {
            foreach (var bt in ctx.F.Baths)
                foreach (var it in bt.Items)
                {
                    if (it.T != "vanity") continue;
                    var fp = ctx.Fpw(it.R, it.Wall); double bz = -fp.D / 2; var rot = Q4.Yaw(FlatContext.RotFor(it.Wall));
                    foreach (int side in new[] { 1, -1 })
                    {
                        double lx = side * (fp.W / 2 + 1.1);
                        var wp = rot.Rotate(new V3(lx, 0, bz + .3)) + new V3(fp.Cx, 0, fp.Cz);
                        var rm = ctx.RoomAtFeet(wp.x, wp.z);
                        if (rm == null || rm.Name != bt.Room) continue;
                        var g = ctx.Grp(fp.Cx, fp.Cz, it.Wall);
                        FlatContext.B(g, 1.9, .06, .06, lx, 4.3, bz + .2, "chrome", .02);
                        FlatContext.B(g, .06, .06, .2, lx - .95, 4.3, bz + .1, "chrome", .02);
                        FlatContext.B(g, .06, .06, .2, lx + .95, 4.3, bz + .1, "chrome", .02);
                        FlatContext.B(g, 1.5, 1.4, .1, lx, 3.65, bz + .23, "towel", .04);
                        break;
                    }
                }
        }

        // ------------------------------------------------------------------ ceiling exhaust grilles in toilets and kitchens
        static void ExhaustGrilles(FlatContext ctx)
        {
            foreach (var rm in ctx.F.Rooms)
            {
                if (!FlatContext.Is(rm.Name, "toilet|kitchen")) continue;
                if (rm.FloorRects.Count == 0) continue;
                var q = ShellBuilder.LargestRect(ctx, rm);
                double x = q.x0 + Math.Min(1.4, q.Size.x / 3), z = q.z0 + Math.Min(1.4, q.Size.z / 3);
                var g = ctx.Root.Add(new Node("Exhaust").At(x, ctx.CEIL, z).InGroup(FlatContext.RoomGroup(rm, "Ceiling")).NoShadows());
                FlatContext.B(g, .85, .04, .85, 0, -.02, 0, "plasticWhite", .01);
                for (int i = -3; i <= 3; i++) FlatContext.B(g, .7, .02, .03, 0, -.045, i * .1, "grille", .005);
            }
        }

        // ------------------------------------------------------------------ sockets on the kitchen splash back
        static void KitchenSockets(FlatContext ctx)
        {
            foreach (var k in ctx.F.Kitchen)
            {
                if (k.T != "counters") continue;
                foreach (var sg in k.Segs)
                {
                    double a = ctx.c(sg.A), b = ctx.c(sg.B); if (b - a < 3) continue;
                    bool ns = sg.Wall == "N" || sg.Wall == "S";
                    double edge = sg.Wall == "N" ? ctx.c(sg.E) : sg.Wall == "S" ? ctx.c(sg.E + 1) : sg.Wall == "W" ? ctx.c(sg.E) : ctx.c(sg.E + 1);
                    int dir = sg.Wall == "N" || sg.Wall == "W" ? 1 : -1;
                    for (double t = a + 1.5; t < b - 1; t += 4)
                    {
                        double d = edge + dir * .06, px = ns ? t : d, pz = ns ? d : t;
                        var rm = ctx.RoomAtFeet(px + (ns ? 0 : dir * .5), pz + (ns ? dir * .5 : 0));
                        var g = ctx.Root.Add(new Node("Socket").At(px, 3.6, pz).RotY(FlatContext.RotFor(sg.Wall) + Math.PI).InGroup(FlatContext.RoomGroup(rm, "Kitchen")).NoShadows());
                        FlatContext.B(g, .55, .32, .04, 0, 0, 0, "switchPlate", .01);
                    }
                }
            }
        }
    }
}
