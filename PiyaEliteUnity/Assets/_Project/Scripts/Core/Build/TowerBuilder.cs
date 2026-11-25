// Block H tower: instanced flat shells on floors 1–12 around the central core (3 lifts, 2 staircases), roof parapet with lit crown,
// corner pilasters, double-height reception with lounge, chandelier and signage, lift lobbies on every floor, lift cars, forecourt.
// Port of the "Piya Elite tower" and "arrival journey" blocks of index.html, expressed in the tower frame (see SiteFrame).
using System;
using System.Collections.Generic;
using PiyaElite.Core.Data;
using PiyaElite.Core.Geometry;
using PiyaElite.Core.Math3;

namespace PiyaElite.Core.Build
{
    public sealed class ShellInstance { public string Flat; public int Floor; public V3 Pos; }

    public sealed class TowerResult
    {
        public Node Root;                                                   // tower frame
        public readonly Dictionary<string, Node[]> ShellLods = new Dictionary<string, Node[]>();   // flat name -> [LOD0, LOD1] (flat-local)
        public readonly List<ShellInstance> Shells = new List<ShellInstance>();
        public double[] LiftX = new double[3];
        public double CoreFrontZ, CoreBackZ, CoreMidX;
        public V3 ForecourtCentre;
        public double ForecourtRadius;
        public readonly List<LightSpec> Lights = new List<LightSpec>();
    }

    public static class TowerBuilder
    {
        public static TowerResult Build(SiteFrame sf)
        {
            var cfg = sf.Cfg; double FH = cfg.FloorToFloorFt, CEIL = cfg.CeilingFt;
            var res = new TowerResult { Root = new Node("BlockH") };
            var R = SeededRandom.FromString(cfg.Seed, "tower");
            var TW = res.Root;

            // ---------------------------------------------------------------- shells (instanced)
            foreach (var f in sf.Flats) res.ShellLods[f.Name] = new[] { Shell(f, cfg, true), Shell(f, cfg, false) };
            for (int k = 1; k < cfg.TowerFloors; k++)
            {
                var lay = sf.Layout(k % 2 == 0 ? "even" : "odd");
                foreach (var kv in lay.Pos)
                {
                    if (k == 1 && (kv.Key == "C" || kv.Key == "D")) continue;   // amenity floor under C and D
                    res.Shells.Add(new ShellInstance { Flat = kv.Key, Floor = k, Pos = new V3(kv.Value[0], sf.FloorY(k), kv.Value[1]) });
                }
            }

            double minx = sf.MinX, maxx = sf.MaxX, minz = sf.MinZ, maxz = sf.MaxZ;
            var band = sf.Even.Band; double bx0 = band[0], bz0 = band[1], bx1 = band[2], bz1 = band[3];
            double bot = sf.FloorY(0), top = sf.FloorY(cfg.TowerFloors), mid = (bx0 + bx1) / 2, front = bz0 + 9.7;
            res.CoreMidX = mid; res.CoreFrontZ = front; res.CoreBackZ = bz1;
            for (int i = -1; i <= 1; i++) res.LiftX[i + 1] = mid + i * 9.2;

            var structure = TW.Add(new Node("Structure").InGroup("Tower/Structure").WithCollider());
            void Boxes(Node parent, string mat, params Box[] b) => parent.Add(Node.Of(Prims.Boxes(b), mat));

            // first-floor amenity glass box under the lower flats
            { double y = sf.FloorY(1); TW.Add(Node.Of(Prims.Boxes(new[] { new Box(band[0] + 2, y, band[3] + 2, maxx - 2, y + FH - .6, maxz - 2) }), "towerGlass", "AmenityGlass").InGroup("Tower/Glass").ProbeLit().NoShadows()); }

            // ground floor: double-height reception glazing, white columns, transfer slab
            {
                double y = bot;
                TW.Add(Node.Of(Prims.Boxes(new[] { new Box(minx + 3, y, minz + 3, maxx - 3, y + FH - .6, maxz - 3) }), "receptionGlass", "ReceptionGlass").InGroup("Tower/Glass").ProbeLit().NoShadows());
                var cols = new List<Box>();
                for (double x = minx + 2; x <= maxx - 2; x += 19) foreach (double z in new[] { minz + 2, maxz - 2.5 }) cols.Add(new Box(x - .6, y, z - .6, x + .6, y + FH, z + .6));
                structure.Add(Node.Of(Prims.Boxes(cols), "facade"));
                Boxes(structure, "facade", new Box(minx, y + FH - .6, minz, maxx, y + FH, maxz));
            }

            // central core: lobby slabs, 3 lift shafts, 2 staircases, fins, timber cladding, dark core, roof, parapet, crown, pilasters
            {
                var lob = new List<Box>();
                for (int k = 1; k < cfg.TowerFloors; k++) { double y = sf.FloorY(k); lob.Add(new Box(bx0, y - .54, bz0, bx1, y, bz1)); }
                structure.Add(Node.Of(Prims.Boxes(lob), "facade"));
                var lifts = new List<Box>();
                foreach (var lx in res.LiftX) lifts.Add(new Box(lx - 3.8, bot, bz0, lx + 3.8, top + 9, bz0 + 9.7));
                structure.Add(Node.Of(Prims.Boxes(lifts), "facade", "LiftShafts"));
                Boxes(structure, "facade", new Box(bx0 + 2, bot, bz0, bx0 + 14, top + 9, bz1), new Box(bx1 - 14, bot, bz0, bx1 - 2, top + 9, bz1));
                var fins = new List<Box>();
                foreach (double ex in new[] { bx0 - .5, bx1 + .5 }) for (double z = bz0 + .6; z < bz1 - .4; z += 1.1) fins.Add(new Box(ex - .6, bot + FH, z, ex + .6, top + 9, z + .28));
                TW.Add(Node.Of(Prims.Boxes(fins), "fins", "Fins").InGroup("Tower/Facade"));
                TW.Add(Node.Of(Prims.Boxes(new[] { new Box(bx0 - 1.2, bot + FH, bz0 - .2, bx0 + .4, top + 9, bz0 + 1.2), new Box(bx1 - .4, bot + FH, bz0 - .2, bx1 + 1.2, top + 9, bz0 + 1.2) }), "woodClad").InGroup("Tower/Facade"));
                TW.Add(Node.Of(Prims.Boxes(new[] { new Box(bx0 - 1, bot + FH, bz0 + 1.2, bx0, top + 9, bz1 - 1.2), new Box(bx1, bot + FH, bz0 + 1.2, bx1 + 1, top + 9, bz1 - 1.2) }), "core").InGroup("Tower/Facade"));
                Boxes(structure, "facade", new Box(minx - .5, top - .54, minz - .5, maxx + .5, top, maxz + .5));
                TW.Add(Node.Of(Prims.Boxes(new[]
                {
                    new Box(minx - 1.2, top, minz - 1.2, maxx + 1.2, top + 4, minz + .2), new Box(minx - 1.2, top, maxz - .2, maxx + 1.2, top + 4, maxz + 1.2),
                    new Box(minx - 1.2, top, minz - 1.2, minx + .2, top + 4, maxz + 1.2), new Box(maxx - .2, top, minz - 1.2, maxx + 1.2, top + 4, maxz + 1.2)
                }), "parapet", "Parapet").InGroup("Tower/Facade"));
                TW.Add(Node.Of(Prims.Boxes(new[] { new Box(minx - 1.25, top + 3.55, minz - 1.3, maxx + 1.25, top + 3.7, minz - 1.2), new Box(minx - 1.25, top + 3.55, maxz + 1.2, maxx + 1.25, top + 3.7, maxz + 1.3) }), "towerLed", "Crown").InGroup("Tower/Night").NoShadows());
                var cf = new List<Box>();
                foreach (var (x, z) in new[] { (minx, minz), (maxx, minz), (minx, maxz), (maxx, maxz) }) cf.Add(new Box(x - 1.3, bot, z - 1.3, x + 1.3, top + 4, z + 1.3));
                TW.Add(Node.Of(Prims.Boxes(cf), "parapet", "Pilasters").InGroup("Tower/Facade"));
            }

            Arrival(sf, res, R, minx, maxx, minz, maxz, bx0, bz0, bx1, bz1, mid, front);
            Forecourt(sf, res, R, minx, maxx, maxz);
            return res;
        }

        // ---------------------------------------------------------------- shell of one flat type (shellOf in index.html)
        static Node Shell(Flat g, BuildConfig cfg, bool detailed)
        {
            double cc(double v) => v / g.Cpf; double CEIL = cfg.CeilingFt;
            var walls = new List<Box>(); var sl = new List<Box>(); var gl = new List<Box>(); var al = new List<Box>(); var rl = new List<Box>(); var le = new List<Box>(); var sr = new List<Box>();
            foreach (var r in g.Walls) walls.Add(new Box(cc(r.x0), 0, cc(r.y0), cc(r.x1), CEIL, cc(r.y1)));
            foreach (var r in g.Wins)
            {
                double x0 = cc(r.x0), z0 = cc(r.y0), x1 = cc(r.x1), z1 = cc(r.y1); bool hz = x1 - x0 > z1 - z0; double mx = (x0 + x1) / 2, mz = (z0 + z1) / 2;
                sl.Add(new Box(x0, 0, z0, x1, 2.55, z1)); sl.Add(new Box(x0, 7.2, z0, x1, CEIL, z1));
                gl.Add(hz ? new Box(x0, 2.6, mz - .03, x1, 7.2, mz + .03) : new Box(mx - .03, 2.6, z0, mx + .03, 7.2, z1));
                if (detailed)
                {
                    al.Add(hz ? new Box(x0, 2.55, mz - .12, x1, 2.7, mz + .12) : new Box(mx - .12, 2.55, z0, mx + .12, 2.7, z1));
                    al.Add(hz ? new Box(x0, 7.05, mz - .12, x1, 7.2, mz + .12) : new Box(mx - .12, 7.05, z0, mx + .12, 7.2, z1));
                    al.Add(hz ? new Box(mx - .06, 2.6, mz - .1, mx + .06, 7.2, mz + .1) : new Box(mx - .1, 2.6, mz - .06, mx + .1, 7.2, mz + .06));
                }
            }
            foreach (var r in g.Slides)
            {
                double x0 = cc(r.x0), z0 = cc(r.y0), x1 = cc(r.x1), z1 = cc(r.y1); bool hz = x1 - x0 > z1 - z0; double mx = (x0 + x1) / 2, mz = (z0 + z1) / 2;
                sl.Add(hz ? new Box(x0, 8.2, mz - .35, x1, CEIL, mz + .35) : new Box(mx - .35, 8.2, z0, mx + .35, CEIL, z1));
                gl.Add(hz ? new Box(x0, 0, mz - .03, x1, 8.2, mz + .03) : new Box(mx - .03, 0, z0, mx + .03, 8.2, z1));
                if (detailed)
                {
                    double L = hz ? x1 - x0 : z1 - z0; int n = Math.Max(2, (int)Math.Round(L / 3.5));
                    for (int k = 0; k <= n; k++) { double t = (hz ? x0 : z0) + L * k / n; al.Add(hz ? new Box(t - .07, 0, mz - .1, t + .07, 8.2, mz + .1) : new Box(mx - .1, 0, t - .07, mx + .1, 8.2, t + .07)); }
                    al.Add(hz ? new Box(x0, 8.05, mz - .12, x1, 8.2, mz + .12) : new Box(mx - .12, 8.05, z0, mx + .12, 8.2, z1));
                }
            }
            if (detailed)
                foreach (var r in g.Rails)
                {
                    double x0 = cc(r.x0), z0 = cc(r.y0), x1 = cc(r.x1), z1 = cc(r.y1); bool hz = x1 - x0 > z1 - z0; double mx = (x0 + x1) / 2, mz = (z0 + z1) / 2;
                    rl.Add(hz ? new Box(x0, .25, mz - .04, x1, 3.4, mz + .04) : new Box(mx - .04, .25, z0, mx + .04, 3.4, z1));
                    le.Add(hz ? new Box(x0, -.78, mz - .08, x1, -.72, mz + .08) : new Box(mx - .08, -.78, z0, mx + .08, -.72, z1));
                    al.Add(hz ? new Box(x0, 3.4, mz - .08, x1, 3.5, mz + .08) : new Box(mx - .08, 3.4, z0, mx + .08, 3.5, z1));
                }
            foreach (var rm in g.Rooms) foreach (var q in rm.FloorRects) sr.Add(new Box(cc(q.x0), -.54, cc(q.y0), cc(q.x1), 0, cc(q.y1)));

            var n0 = new Node("Shell_" + g.Name + (detailed ? "_LOD0" : "_LOD1")).InGroup("Shell");
            var solid = new MeshData();
            foreach (var b in walls) Prims.AddBox(solid, b, 0);
            foreach (var b in sl) Prims.AddBox(solid, b, 0);
            foreach (var b in sr) Prims.AddBox(solid, b, 0);
            foreach (var b in sr) Prims.AddBox(solid, new Box(b.x0, b.y0 + CEIL + .5, b.z0, b.x1, b.y1 + CEIL + .5, b.z1), 0);   // slab above (index.html: slab mesh at y = CEIL + .5)
            n0.Add(Node.Of(solid, "facade"));
            if (gl.Count > 0) n0.Add(Node.Of(Prims.Boxes(gl), "towerGlass").ProbeLit().NoShadows());
            if (al.Count > 0) n0.Add(Node.Of(Prims.Boxes(al), "alu"));
            if (rl.Count > 0) n0.Add(Node.Of(Prims.Boxes(rl), "railGlass").ProbeLit().NoShadows());
            if (le.Count > 0) n0.Add(Node.Of(Prims.Boxes(le), "towerLed").NoShadows());
            return n0;
        }

        // ---------------------------------------------------------------- arrival journey set
        static void Arrival(SiteFrame sf, TowerResult res, SeededRandom R, double minx, double maxx, double minz, double maxz, double bx0, double bz0, double bx1, double bz1, double mid, double front)
        {
            var cfg = sf.Cfg; double FH = cfg.FloorToFloorFt, CEIL = cfg.CeilingFt, y0 = sf.FloorY(0);
            var TW = res.Root;
            var lobby = TW.Add(new Node("Reception").InGroup("Tower/Reception"));
            lobby.Add(Node.Of(Prims.Boxes(new[] { new Box(minx + 3, y0 - .3, minz + 3, maxx - 3, y0, maxz - 3) }), "lobbyFloor").WithCollider());
            lobby.Add(Node.Of(Prims.Boxes(new[] { new Box(minx + 3, y0 + FH - .9, bz1, maxx - 3, y0 + FH - .6, maxz - 3) }), "lobbyCeiling"));

            // reception desk + back wall with signage
            double rx = mid + 16, rz = bz1 + 8;
            var desk = lobby.Add(new Node("Desk").At(rx, y0, rz));
            FlatContext.B(desk, 10, 3.4, 2.4, 0, 1.7, 0, "deskWood", .25);
            FlatContext.B(desk, 10.4, .15, 2.8, 0, 3.45, 0, "lobbyMarble", .06);
            FlatContext.Box(desk, 14, 7.5, .4, 0, 3.75, -4, "deskWood");
            var sign = desk.Add(Node.Of(Prims.Plane(9, 2.8), "signFace", "ReceptionSign").At(0, 5.2, -3.78).AsKind(NodeKind.Keep).WithTag("Sign"));
            sign.SetMeta("text", "Piya Elite|PREMIUM APARTMENTS");

            // waiting lounges
            void Lounge(double x, double z)
            {
                var g = lobby.Add(new Node("Lounge").At(x, y0, z));
                FlatContext.Box(g, 12, .04, 9, 0, .06, 0, "loungeRug").NoShadows();
                foreach (var (sx, sz, ry) in new[] { (0.0, -3.2, 0.0), (0.0, 3.2, Math.PI), (-4.6, 0.0, Math.PI / 2) })
                {
                    var so = g.Add(new Node("LoungeSofa").At(sx, 0, sz).RotY(ry));
                    FlatContext.B(so, 6.5, 1.3, 2.6, 0, .65, 0, "loungeFabric", .2);
                    FlatContext.B(so, 6.5, 1.6, .7, 0, 1.9, -.95, "loungeFabric", .25);
                    FlatContext.B(so, 5.8, .4, 2, 0, 1.5, .15, "loungeCushion", .18);
                }
                FlatContext.Cyl(g, 1.6, 1.6, .15, 0, 1.4, 0, "lobbyMarble", 32);
                FlatContext.Cyl(g, .9, 1.1, 1.3, 0, .65, 0, "brass", 24);
            }
            Lounge(mid - 14, bz1 + 14);
            Lounge(mid + 2, (bz1 + maxz) / 2 + 6);

            // planters
            foreach (var (x, z) in new[] { (minx + 6, bz1 + 4), (maxx - 6, bz1 + 4), (minx + 6, maxz - 6), (maxx - 6, maxz - 6), (mid - 6, maxz - 6), (mid + 6, maxz - 6) })
            {
                FlatContext.Cyl(lobby, 1.1, .9, 2.2, x, y0 + 1.1, z, "planterDark", 20);
                var leaves = new MeshData();
                for (int k = 0; k < 26; k++)
                {
                    var q = Q4.Euler(R.Next() * 2, R.Next() * 6, R.Next());
                    leaves.Append(Prims.Plane(1.1, 1.1), M4.TRS(new V3(x + (R.Next() - .5) * 1.6, y0 + 2.6 + R.Next() * 3.4, z + (R.Next() - .5) * 1.6), q, V3.One), null);
                }
                lobby.Add(Node.Of(leaves, "leafCard"));
            }

            // chandelier over the lounge
            {
                var G = lobby.Add(new Node("LobbyChandelier").At(mid - 4, y0 + FH - .9, (bz1 + maxz) / 2).AsKind(NodeKind.Keep).WithTag("Chandelier"));
                var crystals = new MeshData();
                foreach (var (r, y) in new[] { (2.6, -1.2), (1.8, -2.0), (1.0, -2.7) })
                {
                    var ring = Node.Of(Prims.Torus(r, .05, 8, 48), "brass").At(0, y, 0); ring.Rot = Q4.Euler(Math.PI / 2, 0, 0); G.Add(ring);
                    int n = (int)Math.Round(r * 14);
                    for (int i = 0; i < n; i++) { double a = (double)i / n * MathX.TAU; crystals.Append(Prims.Octahedron(.1), M4.TRS(new V3(Math.Cos(a) * r, y - .3, Math.Sin(a) * r), Q4.Identity, new V3(1, 1.8, 1)), null); }
                }
                G.Add(Node.Of(crystals, "crystal").NoShadows());
                res.Lights.Add(new LightSpec { Kind = LightKind.Chandelier, Room = "Reception", Pos = new V3(mid - 4, y0 + FH - 2.5, (bz1 + maxz) / 2), Color = 0xffe2b0, Range = 30 });
            }

            // lift lobby walls (ground + every floor), floor lobby marble, lift doors for all three lifts on every floor
            lobby.Add(Node.Of(Prims.Boxes(new[] { new Box(mid - 14.2, y0, front - .01, mid + 14.2, y0 + FH - .6, front + .05) }), "brushedSteel"));
            var floorLobbies = TW.Add(new Node("FloorLobbies").InGroup("Tower/FloorLobbies"));
            for (int k = 1; k < cfg.TowerFloors; k++)
            {
                double y = sf.FloorY(k);
                floorLobbies.Add(Node.Of(Prims.Boxes(new[] { new Box(bx0 + 14, y - .01, bz0, bx1 - 14, y + .02, bz1) }), "lobbyFloor").WithCollider());
                floorLobbies.Add(Node.Of(Prims.Boxes(new[] { new Box(mid - 14.2, y, front - .01, mid + 14.2, y + CEIL, front + .05) }), "brushedSteel"));
                floorLobbies.Add(Node.Of(Prims.Boxes(new[] { new Box(bx0 + 14, y + CEIL, front, bx1 - 14, y + CEIL + .3, bz1) }), "lobbyCeiling"));
            }
            for (int li = 0; li < 3; li++)
                for (int k = 0; k < cfg.TowerFloors; k++)
                    LiftDoors(TW, li, k, res.LiftX[li], sf.FloorY(k), front + .06);
            for (int li = 0; li < 3; li++) LiftCar(TW, li, res.LiftX[li], y0, bz0);
        }

        static void LiftDoors(Node TW, int lift, int floor, double lx, double y, double z)
        {
            var fr = TW.Add(new Node($"LiftFrame_L{lift}_F{floor}").At(lx, y, z).InGroup("Tower/LiftDoors"));
            FlatContext.Box(fr, 5.2, .4, .3, 0, 7.25, .1, "polishedSteel");
            FlatContext.Box(fr, .4, 7.4, .3, -2.4, 3.7, .1, "polishedSteel");
            FlatContext.Box(fr, .4, 7.4, .3, 2.4, 3.7, .1, "polishedSteel");
            FlatContext.Box(fr, .5, .7, .05, 3.2, 3.6, .12, "liftButton");
            FlatContext.M(fr, Prims.Circle(.12, 16), "glowPanel", 3.2, 3.6, .15).NoShadows();
            foreach (int s in new[] { -1, 1 })
            {
                var leaf = TW.Add(Node.Of(Prims.Box(2.2, 7, .08), "brushedSteel", $"LiftDoor{(s < 0 ? "L" : "R")}_L{lift}_F{floor}").At(lx + s * 1.1, y + 3.5, z + .05));
                leaf.Kind = NodeKind.Dynamic; leaf.Tag = "LiftDoor";
                leaf.SetMeta("lift", lift.ToString()).SetMeta("floor", floor.ToString()).SetMeta("side", s < 0 ? "L" : "R");
            }
        }

        static void LiftCar(Node TW, int lift, double lx, double y0, double bz0)
        {
            var car = TW.Add(new Node($"LiftCar_L{lift}").At(lx, y0, bz0).AsKind(NodeKind.Dynamic).WithTag("LiftCar"));
            car.SetMeta("lift", lift.ToString());
            FlatContext.Box(car, 6.8, .12, 8.8, 0, .06, 4.9, "lobbyFloor");
            FlatContext.Box(car, 6.8, .12, 8.8, 0, 7.7, 4.9, "polishedSteel");
            FlatContext.Box(car, 4.5, .04, 6, 0, 7.63, 4.9, "glowPanel").NoShadows();
            FlatContext.Box(car, .1, 7.6, 8.8, -3.4, 3.85, 4.9, "brushedSteel");
            FlatContext.Box(car, .1, 7.6, 8.8, 3.4, 3.85, 4.9, "brushedSteel");
            FlatContext.Box(car, 6.8, 7.6, .1, 0, 3.85, .5, "liftMirror");
            FlatContext.Box(car, .08, .08, 7.6, -3.25, 3.1, 4.9, "polishedSteel");
            FlatContext.Box(car, .08, .08, 7.6, 3.25, 3.1, 4.9, "polishedSteel");
            FlatContext.Box(car, 6.4, .08, .08, 0, 3.1, .65, "polishedSteel");
            FlatContext.Box(car, 1.2, 7.6, .1, -2.8, 3.85, 9.3, "brushedSteel");
            FlatContext.Box(car, 1.2, 7.6, .1, 2.8, 3.85, 9.3, "brushedSteel");
            FlatContext.Box(car, 6.8, .6, .1, 0, 7.4, 9.3, "brushedSteel");
            var disp = FlatContext.Box(car, 1.2, .6, .03, 0, 7.4, 9.22, "liftDisplay"); disp.Name = "FloorDisplay"; disp.NoShadows();
            foreach (int s in new[] { -1, 1 })
            {
                var d = TW.Add(Node.Of(Prims.Box(2.2, 7, .06), "brushedSteel", $"LiftCarDoor{(s < 0 ? "L" : "R")}_L{lift}").At(lx + s * 1.1, y0 + 3.5, bz0 + 9.25));
                d.Kind = NodeKind.Dynamic; d.Tag = "LiftCarDoor"; d.SetMeta("lift", lift.ToString()).SetMeta("side", s < 0 ? "L" : "R");
            }
        }

        // ---------------------------------------------------------------- forecourt: paving, signage, lamps, palms, car
        static void Forecourt(SiteFrame sf, TowerResult res, SeededRandom R, double minx, double maxx, double maxz)
        {
            double GY = sf.GroundY, fcx = (minx + maxx) / 2, fcz = maxz + 30, span = maxx - minx;
            res.ForecourtCentre = new V3(fcx, GY, fcz - 10); res.ForecourtRadius = Math.Max(90, span * .7);
            var fc = res.Root.Add(new Node("Forecourt").InGroup("Site/Forecourt"));
            // the site plan's water pond falls inside the forecourt: keep palms, lamps and the car out of it
            var pondPlan = sf.Site.Amenity("WATER POND");
            V2? pond = pondPlan.HasValue ? sf.ToFrame(pondPlan.Value) : (V2?)null;
            bool InPond(double x, double z, double margin) => pond.HasValue && Math.Pow((x - pond.Value.x) / (SiteBuilder.PondRx + margin), 2) + Math.Pow((z - pond.Value.y) / (SiteBuilder.PondRz + margin), 2) < 1;
            fc.Add(Node.Of(Prims.Box(span + 60, .4, 80), "paving").At(fcx, GY + .2, fcz).WithCollider());
            var sgn = fc.Add(new Node("Signage").At(fcx - span * .3, GY, fcz + 18));
            FlatContext.B(sgn, 22, 6, 1.5, 0, 3, 0, "signWall", .2);
            sgn.Add(Node.Of(Prims.Plane(20, 6.25), "signFace", "EntranceSign").At(0, 3, .76).AsKind(NodeKind.Keep).WithTag("Sign").SetMeta("text", "Piya Elite|PREMIUM APARTMENTS"));
            for (int i = 0; i < 9; i++)
            {
                double lx = fcx - span / 2 - 20 + i * (span + 40) / 8, lz = fcz + 30;
                if (InPond(lx, lz, 3)) continue;
                FlatContext.Cyl(fc, .12, .15, 12, lx, GY + 6, lz, "lampPost", 8);
                FlatContext.M(fc, Prims.Sphere(.5, 12, 8), "towerLed", lx, GY + 12.2, lz).NoShadows();
                res.Lights.Add(new LightSpec { Kind = LightKind.Street, Room = "Forecourt", Pos = new V3(lx, GY + 12.2, lz), Color = 0xffc070, Range = 40 });
            }
            for (int i = 0; i < 12; i++)
            {
                double px = fcx - span / 2 - 15 + i * (span + 30) / 11, pz = maxz + 12, h = 16 + R.Next() * 8;
                if (InPond(px, pz, 4)) continue;
                FlatContext.Cyl(fc, .45, .7, h, px, GY + h / 2, pz, "palmTrunk", 10);
                var fronds = new MeshData();
                for (int k = 0; k < 11; k++)
                {
                    double a = k / 11.0 * MathX.TAU;
                    var q = Q4.Euler(0, -a + Math.PI / 2, 0) * Q4.AxisAngle(new V3(1, 0, 0), 1.0);
                    fronds.Append(Prims.Plane(2.4, 9), M4.TRS(new V3(px + Math.Cos(a) * 3.2, GY + h - .6, pz + Math.Sin(a) * 3.2), q, V3.One), null);
                }
                fc.Add(Node.Of(fronds, "leafCard", "PalmFronds").WithTag("Plant"));
            }
            double carX = InPond(fcx + span * .25, fcz, 9) ? fcx - span * .25 : fcx + span * .25;
            var car = res.Root.Add(new Node("Car").At(carX, GY + .4, fcz).AsKind(NodeKind.Dynamic).WithTag("Car"));
            FlatContext.B(car, 15, 2.4, 6, 0, 1.9, 0, "carBody", .8);
            FlatContext.B(car, 8, 2, 5.4, -.5, 3.9, 0, "carGlass", .9);
            foreach (var (x, z) in new[] { (-4.6, -2.8), (4.6, -2.8), (-4.6, 2.8), (4.6, 2.8) })
                FlatContext.Cyl(car, 1.15, 1.15, .8, x, 1.1, z, "tyre", 16).Rot = Q4.Euler(Math.PI / 2, 0, 0);
        }
    }
}
