// Walls, wall finishes per room, skirting, windows / sliding doors / headers / rails, floors and ceilings.
// Port of build() in index.html: "walls", "emit()", "windows: sill + header + glass", "floors per room".
using System;
using System.Collections.Generic;
using PiyaElite.Core.Data;
using PiyaElite.Core.Geometry;
using PiyaElite.Core.Math3;

namespace PiyaElite.Core.Build
{
    public static class ShellBuilder
    {
        const double FinishOffset = 0.012;   // finish quads sit just proud of the wall core (as in index.html)

        public static void Build(FlatContext ctx)
        {
            Walls(ctx);
            Openings(ctx);
            FloorsAndCeilings(ctx);
        }

        // ------------------------------------------------------------------ walls
        static void Walls(FlatContext ctx)
        {
            var f = ctx.F; double CEIL = ctx.CEIL;
            // structural cores: casting shadows and providing colliders; the visible surfaces are the per-room finishes
            var cores = new List<Box>();
            foreach (var r in f.Walls) cores.Add(new Box(ctx.c(r.x0), 0, ctx.c(r.y0), ctx.c(r.x1), CEIL, ctx.c(r.y1)));
            ctx.Root.Add(Node.Of(Prims.Boxes(cores), "wall", "WallCores").InGroup("Shell/WallCores").AsShadowOnly().WithCollider());

            // cells covered by wall cores: faces that look into another wall are buried and skipped
            var solid = new bool[f.W * f.H];
            foreach (var r in f.Walls)
                for (int y = Math.Max(0, r.y0); y < Math.Min(f.H, r.y1); y++)
                    for (int x = Math.Max(0, r.x0); x < Math.Min(f.W, r.x1); x++) solid[y * f.W + x] = true;

            var finishes = new Dictionary<string, List<FaceQuad>>();       // combine group|material -> quads
            var skirting = new Dictionary<string, List<Box>>();

            foreach (var r in f.Walls)
            {
                // [face, coordinate, direction, along0, along1, room side]
                var sides = new (string fs, int fc, int dir, int a0, int a1, string roomSide)[]
                {
                    ("N", r.y0, -1, r.x0, r.x1, "S"), ("S", r.y1, 1, r.x0, r.x1, "N"),
                    ("W", r.x0, -1, r.y0, r.y1, "E"), ("E", r.x1, 1, r.y0, r.y1, "W")
                };
                foreach (var s in sides)
                {
                    int runStart = s.a0; string prev = null;
                    for (int t = s.a0; t <= s.a1; t++)
                    {
                        string kk = t < s.a1 ? Key(ctx, solid, s.fs, s.fc, s.dir, s.roomSide, t) : "end";
                        if (prev == null) { prev = kk; runStart = t; continue; }
                        if (kk != prev) { if (prev != Buried) Emit(ctx, s.fs, s.fc, runStart, t, prev, finishes, skirting); prev = kk; runStart = t; }
                    }
                }
            }

            foreach (var kv in finishes)
            {
                var parts = kv.Key.Split('|');
                ctx.Root.Add(Node.Of(Prims.Quads(kv.Value), parts[1]).InGroup(parts[0]));
            }
            foreach (var kv in skirting)
                ctx.Root.Add(Node.Of(Prims.Boxes(kv.Value), "skirting").InGroup(kv.Key).NoShadows());
        }

        const string Buried = "buried";

        static string Key(FlatContext ctx, bool[] solid, string fs, int fc, int dir, string roomSide, int t)
        {
            bool ns = fs == "N" || fs == "S";
            int sx = ns ? t : (dir < 0 ? fc - 1 : fc), sy = ns ? (dir < 0 ? fc - 1 : fc) : t;
            int rid = ctx.F.RidAt(sx, sy);
            if (rid == 0 && sx >= 0 && sy >= 0 && sx < ctx.F.W && sy < ctx.F.H && solid[sy * ctx.F.W + sx]) return Buried;
            bool acc = rid != 0 && AccentFor(ctx, rid, roomSide, fc, t) != null;
            return rid + "|" + (acc ? 1 : 0);
        }

        // accFor(): accent wall run on the room side of this face
        public static Accent AccentFor(FlatContext ctx, int rid, string roomSide, int face, int along)
        {
            var rm = ctx.F.RoomById(rid);
            if (rm == null) return null;
            foreach (var a in ctx.F.Accents)
            {
                if (a.Room != rm.Name || a.Side != roomSide) continue;
                if (Math.Abs(a.Face - face) <= 3 && along >= a.A - 1 && along <= a.B + 1) return a;
            }
            return null;
        }

        static void Emit(FlatContext ctx, string fs, int fc, int ta, int tb, string key, Dictionary<string, List<FaceQuad>> finishes, Dictionary<string, List<Box>> skirting)
        {
            var kp = key.Split('|');
            int rid = int.Parse(kp[0]); bool acc = kp[1] == "1";
            var rm = ctx.F.RoomById(rid);
            double CEIL = ctx.CEIL, off = FinishOffset, F = fc / ctx.K, A = ta / ctx.K, B = tb / ctx.K;

            FaceQuad Q(double y0, double y1, double extra)
            {
                double o = off + extra;
                switch (fs)
                {
                    case "N": return new FaceQuad(new V3(A, y0, F - o), new V3(B, y0, F - o), new V3(B, y1, F - o), new V3(A, y1, F - o), new V3(0, 0, -1));
                    case "S": return new FaceQuad(new V3(B, y0, F + o), new V3(A, y0, F + o), new V3(A, y1, F + o), new V3(B, y1, F + o), new V3(0, 0, 1));
                    case "W": return new FaceQuad(new V3(F - o, y0, B), new V3(F - o, y0, A), new V3(F - o, y1, A), new V3(F - o, y1, B), new V3(-1, 0, 0));
                    default: return new FaceQuad(new V3(F + o, y0, A), new V3(F + o, y0, B), new V3(F + o, y1, B), new V3(F + o, y1, A), new V3(1, 0, 0));
                }
            }

            void Put(string group, string mat, FaceQuad q)
            {
                string k = group + "|" + mat;
                if (!finishes.TryGetValue(k, out var l)) finishes[k] = l = new List<FaceQuad>();
                l.Add(q);
            }

            if (rm == null) { Put("Shell/Facade", "facade", Q(0, CEIL, 0)); return; }

            string group = FlatContext.RoomGroup(rm, "Walls");
            if (FlatContext.Is(rm.Name, "toilet"))
            {
                // bathroom wall tiles to 7 ft with a contrasting border band, painted above
                double tH = ctx.Cfg.BathTileHeightFt, bH = ctx.Cfg.BathTileBorderFt;
                Put(group, "bathWallTile", Q(0, tH, 0.004));
                Put(group, "tileBorder", Q(tH, tH + bH, 0.008));
                Put(group, MaterialCatalog.Paint(ctx.RoomColour(rm, false)), Q(tH + bH, CEIL, 0));
            }
            else if (acc) Put(group, MaterialCatalog.Groove(ctx.RoomColour(rm, true)), Q(0, CEIL, 0));
            else Put(group, MaterialCatalog.Paint(ctx.RoomColour(rm, false)), Q(0, CEIL, 0));

            if (!FlatContext.Is(rm.Name, "toilet|balcony|kitchen|utility|dry"))
            {
                double d = .05, h = ctx.Cfg.SkirtingFt; Box b;
                switch (fs)
                {
                    case "N": b = new Box(A, 0, F - d - off, B, h, F - off); break;
                    case "S": b = new Box(A, 0, F + off, B, h, F + d + off); break;
                    case "W": b = new Box(F - d - off, 0, A, F - off, h, B); break;
                    default: b = new Box(F + off, 0, A, F + d + off, h, B); break;
                }
                if (!skirting.TryGetValue(group, out var l)) skirting[group] = l = new List<Box>();
                l.Add(b);
            }
        }

        // ------------------------------------------------------------------ openings
        static void Openings(FlatContext ctx)
        {
            var f = ctx.F; var cfg = ctx.Cfg; double CEIL = ctx.CEIL;
            var sill = new List<Box>(); var glass = new List<Box>(); var fr = new List<Box>(); var alu = new List<Box>(); var ledge = new List<Box>();

            foreach (var r in f.Wins)
            {
                double x0 = ctx.c(r.x0), z0 = ctx.c(r.y0), x1 = ctx.c(r.x1), z1 = ctx.c(r.y1);
                sill.Add(new Box(x0, 0, z0, x1, cfg.WindowSillFt, z1));
                sill.Add(new Box(x0, cfg.WindowHeadFt, z0, x1, CEIL, z1));
                bool hz = x1 - x0 > z1 - z0;
                // granite sill projecting both sides (the web version used a marble ledge)
                ledge.Add(hz ? new Box(x0 - .15, 2.5, z0 - .12, x1 + .15, 2.62, z1 + .12) : new Box(x0 - .12, 2.5, z0 - .15, x1 + .12, 2.62, z1 + .15));
                AluUnit(alu, glass, x0, z0, x1, z1, 2.62, cfg.WindowHeadFt, false);
            }
            foreach (var r in f.Slides)
            {
                double x0 = ctx.c(r.x0), z0 = ctx.c(r.y0), x1 = ctx.c(r.x1), z1 = ctx.c(r.y1);
                bool hz = x1 - x0 > z1 - z0; double mx = (x0 + x1) / 2, mz = (z0 + z1) / 2;
                sill.Add(hz ? new Box(x0, cfg.SlideHeadFt, mz - .35, x1, CEIL, mz + .35) : new Box(mx - .35, cfg.SlideHeadFt, z0, mx + .35, CEIL, z1));
                // granite threshold at the sliding door
                ledge.Add(hz ? new Box(x0, -.02, mz - .45, x1, .02, mz + .45) : new Box(mx - .45, -.02, z0, mx + .45, .02, z1));
                AluUnit(alu, glass, x0, z0, x1, z1, 0, cfg.SlideHeadFt, true);
            }
            foreach (var r in f.Headers)
            {
                double x0 = ctx.c(r.x0), z0 = ctx.c(r.y0), x1 = ctx.c(r.x1), z1 = ctx.c(r.y1);
                bool hz = x1 - x0 > z1 - z0; double mx = (x0 + x1) / 2, mz = (z0 + z1) / 2;
                sill.Add(hz ? new Box(x0, 7.6, mz - .3, x1, CEIL, mz + .3) : new Box(mx - .3, 7.6, z0, mx + .3, CEIL, z1));
            }
            foreach (var r in f.Rails)
            {
                double x0 = ctx.c(r.x0), z0 = ctx.c(r.y0), x1 = ctx.c(r.x1), z1 = ctx.c(r.y1);
                bool hz = x1 - x0 > z1 - z0; double mx = (x0 + x1) / 2, mz = (z0 + z1) / 2, top = cfg.RailHeightFt;
                glass.Add(hz ? new Box(x0, .3, mz - .03, x1, top, mz + .03) : new Box(mx - .03, .3, z0, mx + .03, top, z1));
                fr.Add(hz ? new Box(x0, top, mz - .1, x1, top + .15, mz + .1) : new Box(mx - .1, top, z0, mx + .1, top + .15, z1));
                fr.Add(hz ? new Box(x0, 0, mz - .1, x1, .3, mz + .1) : new Box(mx - .1, 0, z0, mx + .1, .3, z1));
            }

            if (sill.Count > 0) ctx.Root.Add(Node.Of(Prims.Boxes(sill), "wall", "Sills").InGroup("Shell/Openings").WithCollider());
            if (ledge.Count > 0) ctx.Root.Add(Node.Of(Prims.Boxes(ledge), "graniteSill", "GraniteSills").InGroup("Shell/Openings"));
            if (fr.Count > 0) ctx.Root.Add(Node.Of(Prims.Boxes(fr), "frame", "RailFrames").InGroup("Shell/Openings"));
            if (alu.Count > 0) ctx.Root.Add(Node.Of(Prims.Boxes(alu), "alu", "AluminiumFrames").InGroup("Shell/Openings"));
            if (glass.Count > 0) ctx.Root.Add(Node.Of(Prims.Boxes(glass), "glass", "Glass").InGroup("Shell/Glass").ProbeLit().NoShadows());
        }

        /// <summary>System aluminium sliding unit: outer frame + interlocking sashes on two tracks (aluUnit in index.html).</summary>
        static void AluUnit(List<Box> alu, List<Box> glass, double x0, double z0, double x1, double z1, double y0, double y1, bool door)
        {
            bool hz = x1 - x0 > z1 - z0; double L = hz ? x1 - x0 : z1 - z0, a0 = hz ? x0 : z0, mid = hz ? (z0 + z1) / 2 : (x0 + x1) / 2;
            Box P(double u0, double u1, double v0, double v1, double d0, double d1) =>
                hz ? new Box(a0 + u0, v0, mid + d0, a0 + u1, v1, mid + d1) : new Box(mid + d0, v0, a0 + u0, mid + d1, v1, a0 + u1);
            const double fw = .16, fd = .2;
            alu.Add(P(0, L, y0, y0 + fw * (door ? .6 : 1), -fd, fd)); alu.Add(P(0, L, y1 - fw, y1, -fd, fd)); alu.Add(P(0, fw, y0, y1, -fd, fd)); alu.Add(P(L - fw, L, y0, y1, -fd, fd));
            if (door) { alu.Add(P(fw, L - fw, y0, y0 + .05, -.09, -.07)); alu.Add(P(fw, L - fw, y0, y0 + .05, .07, .09)); }
            int n = L > 10 ? 4 : L > 5.5 ? 3 : 2; double inner = L - 2 * fw, sw = inner / n + .08; const double st = .12, rl = .14;
            for (int k = 0; k < n; k++)
            {
                double u0 = fw + k * (inner / n) - (k > 0 ? 0.04 : 0), u1 = Math.Min(L - fw, u0 + sw), dz = k % 2 == 1 ? .07 : -.07;
                double v0 = y0 + fw * (door ? .6 : 1), v1 = y1 - fw;
                alu.Add(P(u0, u0 + st, v0, v1, dz - .045, dz + .045)); alu.Add(P(u1 - st, u1, v0, v1, dz - .045, dz + .045));
                alu.Add(P(u0, u1, v0, v0 + rl, dz - .045, dz + .045)); alu.Add(P(u0, u1, v1 - rl, v1, dz - .045, dz + .045));
                glass.Add(P(u0 + st, u1 - st, v0 + rl, v1 - rl, dz - .012, dz + .012));
                double hy = door ? 3.6 : (v0 + v1) / 2, hu = k % 2 == 1 ? u0 + st + .02 : u1 - st - .06;
                alu.Add(P(hu, hu + .04, hy - .35, hy + .35, dz + (k % 2 == 1 ? .05 : -.09), dz + (k % 2 == 1 ? .09 : -.05)));
            }
        }

        // ------------------------------------------------------------------ floors, ceilings, room records
        static void FloorsAndCeilings(FlatContext ctx)
        {
            var f = ctx.F; double CEIL = ctx.CEIL, depth = ctx.Cfg.FloorFinishDepthFt;
            foreach (var rm in f.Rooms)
            {
                if (rm.FloorRects.Count == 0) continue;
                var floor = new List<Box>(); var ceil = new List<Box>();
                foreach (var r in rm.FloorRects)
                {
                    floor.Add(new Box(ctx.c(r.x0), -depth, ctx.c(r.y0), ctx.c(r.x1), .005, ctx.c(r.y1)));
                    if (!FlatContext.Is(rm.Name, "balcony")) ceil.Add(new Box(ctx.c(r.x0), CEIL, ctx.c(r.y0), ctx.c(r.x1), CEIL + .3, ctx.c(r.y1)));
                }
                ctx.Root.Add(Node.Of(Prims.Boxes(floor), FlatContext.FloorMaterial(rm.Name), "Floor").InGroup(FlatContext.RoomGroup(rm, "Floor")).WithCollider());
                if (ceil.Count > 0) ctx.Root.Add(Node.Of(Prims.Boxes(ceil), "ceiling", "Ceiling").InGroup(FlatContext.RoomGroup(rm, "Ceiling")));

                // room record (largest rectangle drives probes, labels, cornices and cove ceilings)
                var info = new RoomInfo
                {
                    Name = rm.Name, Dim = rm.Dim, Centre = new V3(ctx.c(rm.Cx), 0, ctx.c(rm.Cy)), FloorBoxes = floor,
                    IsBalcony = FlatContext.Is(rm.Name, "balcony") && !FlatContext.Is(rm.Name, "dry"),
                    IsWet = FlatContext.Is(rm.Name, "toilet|utility|dry|wet"),
                    IsMain = FlatContext.Is(rm.Name, "living|drawing|dining"),
                    IsBedroom = FlatContext.Is(rm.Name, "^bedroom")
                };
                double minX = double.MaxValue, minZ = double.MaxValue, maxX = double.MinValue, maxZ = double.MinValue;
                foreach (var b in floor) { minX = Math.Min(minX, b.x0); minZ = Math.Min(minZ, b.z0); maxX = Math.Max(maxX, b.x1); maxZ = Math.Max(maxZ, b.z1); }
                info.Bounds = new Box(minX, 0, minZ, maxX, CEIL, maxZ);
                ctx.Rooms[rm.Key ?? rm.Name] = info;
            }
        }

        /// <summary>Largest floor rectangle of a room, in feet.</summary>
        public static Box LargestRect(FlatContext ctx, Room rm)
        {
            Box best = default; double area = -1;
            foreach (var r in rm.FloorRects)
            {
                double a = (double)r.W * r.H;
                if (a > area) { area = a; best = new Box(ctx.c(r.x0), 0, ctx.c(r.y0), ctx.c(r.x1), ctx.CEIL, ctx.c(r.y1)); }
            }
            return best;
        }
    }
}
