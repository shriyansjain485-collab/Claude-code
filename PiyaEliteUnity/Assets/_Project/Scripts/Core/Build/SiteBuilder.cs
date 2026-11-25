// Piya Elite Phase III campus in the tower frame: ground, internal drive, external roads, blocks A–G with floor-by-floor facades
// and terrace gardens, Block F rooftop infinity pool, social garden, urban forest, courts, kids' play area, pond, utilities,
// perimeter green belt and jogging track, avenue trees; plus the landscape beyond (houses, layered hills, ring of trees).
using System;
using System.Collections.Generic;
using PiyaElite.Core.Data;
using PiyaElite.Core.Geometry;
using PiyaElite.Core.Math3;

namespace PiyaElite.Core.Build
{
    public sealed class TreeSpec
    {
        public V3 Pos;           // base of trunk, tower frame (feet)
        public double Radius, TrunkHeight, Hue;
        public bool Near;        // near trees use the detailed (leaf-cluster) LOD chain; far trees the cheap one
        public int Variant;
    }

    public sealed class BlockLods { public string Name; public Node Lod0, Lod1; public V3 Centre; public double Height; }

    public sealed class SiteResult
    {
        public Node Root;                                                            // tower frame
        public readonly List<BlockLods> Blocks = new List<BlockLods>();
        public readonly List<TreeSpec> Trees = new List<TreeSpec>();
        public readonly Dictionary<string, V3> Anchors = new Dictionary<string, V3>();   // camera anchors for the film (PoolCam.p0, Garden.lawn, ...)
        public readonly List<LightSpec> Lights = new List<LightSpec>();
    }

    public static class SiteBuilder
    {
        public const double PondRx = 32, PondRz = 26;   // feet
        public static SiteResult Build(SiteFrame sf, TowerResult tower)
        {
            var cfg = sf.Cfg; double FH = cfg.FloorToFloorFt, F = cfg.SiteScaleFeetPerUnit, GY = sf.GroundY;
            var R = SeededRandom.FromString(cfg.Seed, "campus");
            var res = new SiteResult { Root = new Node("Campus") };
            var CG = res.Root;
            var bnd = sf.Boundary;
            double area = 0; for (int i = 0; i < bnd.Count; i++) { var a = bnd[i]; var b = bnd[(i + 1) % bnd.Count]; area += a.x * b.y - b.x * a.y; }
            int sg = area > 0 ? 1 : -1;
            var gz = new List<(double x, double z, double r)>();   // keep-out circles for avenue trees

            // ground and drives
            CG.Add(Node.Of(Prims.FlatPoly(bnd, GY + .08), "lawn", "CampusGround").InGroup("Site/Ground").ProbeLit().WithCollider());
            var drive = new MeshData();
            for (int i = 0; i < bnd.Count; i++)
            {
                var a = bnd[i]; var b = bnd[(i + 1) % bnd.Count]; double L = (b - a).Length; if (L < 12) continue;
                double ux = (b.x - a.x) / L, uz = (b.y - a.y) / L, nx = -uz * sg, nz = ux * sg;
                drive.Append(Prims.Box(L, .2, 20), M4.TRS(new V3((a.x + b.x) / 2 + nx * 18, GY + .18, (a.y + b.y) / 2 + nz * 18), Q4.Yaw(-Math.Atan2(uz, ux)), V3.One), null);
            }
            CG.Add(Node.Of(drive, "road", "InternalDrive").InGroup("Site/Roads").ProbeLit());
            RoadBy(sf, CG, "8.46M WIDE ROAD", 8.46);
            RoadBy(sf, CG, "4.5 M", 4.5);

            // blocks A–G
            foreach (var nm in new[] { "A", "B", "C", "D", "E", "F", "G" })
            {
                var bk = sf.Site.Block(nm); if (bk == null) continue;
                var pts = sf.ToFrame(bk.Poly);
                int floors = nm == "F" ? 5 : nm == "G" ? 4 : 13; double Hb = floors * FH + 2;
                var lods = BlockFacadeBuilder.Build(nm, pts, floors, cfg, SeededRandom.FromString(cfg.Seed, "block-" + nm));
                res.Blocks.Add(lods);
                var c = EarClip.Centroid(pts); double ry = GY + Hb;
                if (nm == "F") { InfinityPool(sf, res, pts, c.x, c.y, ry); continue; }
                var terrace = CG.Add(new Node("Terrace_" + nm).InGroup("Site/Terraces").ProbeLit());
                var inset = new List<V2>(); foreach (var q in pts) inset.Add(new V2(c.x + (q.x - c.x) * .82, c.y + (q.y - c.y) * .82));
                terrace.Add(Node.Of(Prims.FlatPoly(inset, ry + .25), "terraceLawn"));
                double ang = SiteFrame.Axis(pts, out _); double sxx = 0, szz = 0;
                foreach (var q in pts) { sxx += (q.x - c.x) * (q.x - c.x); szz += (q.y - c.y) * (q.y - c.y); }
                double ex = Math.Sqrt(sxx / pts.Count) * 1.2, ez = Math.Sqrt(szz / pts.Count) * 1.2;
                terrace.Add(Node.Of(Prims.Box(Math.Min(60, ex * .9), .3, Math.Min(32, ez * .6)), "court").At(c.x, ry + .4, c.y).RotY(-ang));
                for (int k = 0; k < 6; k++)
                {
                    double a = k / 6.0 * MathX.TAU + .4, r = Math.Min(ex, ez) * .55, sc = 3 + R.Next() * 2;
                    res.Trees.Add(new TreeSpec { Pos = new V3(c.x + Math.Cos(a) * r * 1.4, ry + .3, c.y + Math.Sin(a) * r), Radius = sc * 1.1, TrunkHeight = 2.6 + sc * .4, Hue = .21 + R.Next() * .08, Near = true, Variant = k % 3 });
                }
                var pg = terrace.Add(new Node("Pergola").At(c.x + Math.Cos(ang) * ex * .55, ry, c.y + Math.Sin(ang) * ex * .55).RotY(-ang));
                foreach (var (x, z) in new[] { (-6, -5), (6, -5), (-6, 5), (6, 5) }) FlatContext.Box(pg, .6, 9, .6, x, 4.5, z, "pergola");
                for (double i = -6; i <= 6; i += 1.5) FlatContext.Box(pg, .3, .5, 11, i, 9, 0, "pergola");
                var par = Prims.Prism(pts, ry, 3.5); par.Slots[0].Clear();   // sides only
                terrace.Add(Node.Of(par, new[] { "blockParapet", "blockParapet" }));
            }

            SocialGarden(sf, res, gz);

            // amenities at their marked positions
            V2? At(string lab, int i = 0) { var p = sf.Site.Amenity(lab, i); return p.HasValue ? sf.ToFrame(p.Value) : (V2?)null; }
            double AxisOf(string nm) => SiteFrame.Axis(sf.ToFrame(sf.Site.Block(nm).Poly), out _);
            var am = CG.Add(new Node("Amenities").InGroup("Site/Amenities").ProbeLit());
            for (int i = 0; i < 2; i++)
            {
                var p = At("BADMINTON COURT", i); if (!p.HasValue) continue; double a = AxisOf(i == 0 ? "C" : "A");
                am.Add(Node.Of(Prims.Box(44, .3, 20), "court", "BadmintonCourt").At(p.Value.x, GY + .3, p.Value.y).RotY(-a));
                am.Add(Node.Of(CourtLines(44, 20), "courtLine").At(p.Value.x, GY + .46, p.Value.y).RotY(-a).NoShadows());
                am.Add(Node.Of(Prims.Box(.1, 5, 20), "net").At(p.Value.x, GY + 2.8, p.Value.y).RotY(-a).NoShadows());
            }
            {
                var p = At("KIDS PLAY AREA");
                if (p.HasValue)
                {
                    var k0 = am.Add(new Node("KidsPlay").At(p.Value.x, 0, p.Value.y));
                    FlatContext.Cyl(k0, 26, 26, .3, 0, GY + .3, 0, "kidsBase", 40);
                    for (int k = 0; k < 5; k++)
                    {
                        double a = k / 5.0 * MathX.TAU;
                        FlatContext.B(k0, 4, 3 + k % 3 * 2, 4, Math.Cos(a) * 13, GY + 2 + k % 3, Math.Sin(a) * 13, "play" + (k % 4), .5);
                    }
                    FlatContext.Box(k0, 3, .4, 12, 0, GY + 3, 0, "play0").Rot = Q4.Euler(.45, 0, 0);
                }
            }
            {
                var p = At("WATER POND");
                if (p.HasValue)
                {
                    // exactly at the site-plan label (the web version nudged it 40 ft west); it reads as a forecourt water feature
                    am.Add(Node.Of(Prims.Cylinder(1, 1, .25, 48), "pondWater", "Pond").At(p.Value.x, GY + .3, p.Value.y).Scaled(PondRx, 1, PondRz).WithTag("Water"));
                    var rim = am.Add(Node.Of(Prims.Torus(1, .06, 6, 48), "pondRim").At(p.Value.x, GY + .4, p.Value.y)); rim.Rot = Q4.Euler(Math.PI / 2, 0, 0); rim.Scale = new V3(PondRx, PondRz, 8);
                }
            }
            foreach (var lab in new[] { "SUB STATION", "STP" })
            {
                var p = At(lab); if (!p.HasValue) continue;
                am.Add(Node.Of(Prims.Box(20, 10, 14), "utility", lab == "STP" ? "STP" : "Substation").At(p.Value.x, GY + 5, p.Value.y));
            }

            // perimeter green belt and jogging track
            {
                var belt = new MeshData(); var jog = new MeshData();
                for (int i = 0; i < bnd.Count; i++)
                {
                    var a = bnd[i]; var b = bnd[(i + 1) % bnd.Count]; double L = (b - a).Length; if (L < 12) continue;
                    double ux = (b.x - a.x) / L, uz = (b.y - a.y) / L, nx = -uz * sg, nz = ux * sg; var q = Q4.Yaw(-Math.Atan2(uz, ux));
                    belt.Append(Prims.Box(L, 2.4, 9), M4.TRS(new V3((a.x + b.x) / 2 + nx * 5, GY + 1.2, (a.y + b.y) / 2 + nz * 5), q, V3.One), null);
                    jog.Append(Prims.Box(L, .25, 6), M4.TRS(new V3((a.x + b.x) / 2 + nx * 33, GY + .2, (a.y + b.y) / 2 + nz * 33), q, V3.One), null);
                }
                CG.Add(Node.Of(belt, "greenBelt", "GreenBelt").InGroup("Site/Landscape").ProbeLit());
                CG.Add(Node.Of(jog, "jogTrack", "JoggingTrack").InGroup("Site/Landscape").ProbeLit());
            }

            // avenue trees inside the campus along the drive
            {
                var blockPts = new List<List<V2>>();
                foreach (var n in new[] { "A", "B", "C", "D", "E", "F", "G", "H" }) { var b = sf.Site.Block(n); if (b != null) blockPts.Add(sf.ToFrame(b.Poly)); }
                var fc = tower.ForecourtCentre; double fcr = tower.ForecourtRadius; int count = 0;
                for (int i = 0; i < bnd.Count && count < 900; i++)
                {
                    var a = bnd[i]; var b = bnd[(i + 1) % bnd.Count]; double L = (b - a).Length; if (L < 1e-6) continue;
                    double ux = (b.x - a.x) / L, uz = (b.y - a.y) / L, nx = -uz * sg, nz = ux * sg;
                    for (double d = 0; d < L && count < 900; d += 26)
                        foreach (double off in new[] { 5.0, 48.0 })
                        {
                            double x = a.x + ux * d + nx * off, z = a.y + uz * d + nz * off;
                            if (!EarClip.Contains(bnd, x, z)) continue;
                            if (blockPts.Exists(bp => EarClip.Contains(bp, x, z))) continue;
                            if (gz.Exists(q => MathX.Hypot(q.x - x, q.z - z) < q.r)) continue;
                            if (MathX.Hypot(fc.x - x, fc.z - z) < fcr) continue;
                            double r = 5 + R.Next() * 4;
                            res.Trees.Add(new TreeSpec { Pos = new V3(x, GY, z), Radius = r, TrunkHeight = r * .9 + 7, Hue = .25 + R.Next() * .05, Near = true, Variant = count % 3 });
                            count++;
                        }
                }
            }

            Landscape(sf, res, R);
            return res;
        }

        static MeshData CourtLines(double w, double d)
        {
            var b = new List<Box>(); double t = .15;
            b.Add(new Box(-w / 2, 0, -d / 2, w / 2, .02, -d / 2 + t)); b.Add(new Box(-w / 2, 0, d / 2 - t, w / 2, .02, d / 2));
            b.Add(new Box(-w / 2, 0, -d / 2, -w / 2 + t, .02, d / 2)); b.Add(new Box(w / 2 - t, 0, -d / 2, w / 2, .02, d / 2));
            b.Add(new Box(-t / 2, 0, -d / 2, t / 2, .02, d / 2)); b.Add(new Box(-w / 2, 0, -t / 2, w / 2, .02, t / 2));
            return Prims.Boxes(b);
        }

        // external roads beside the nearest boundary edge to the label
        static void RoadBy(SiteFrame sf, Node CG, string label, double widthM)
        {
            var lp = sf.Site.Amenity(label); if (!lp.HasValue) return;
            var p = sf.ToFrame(lp.Value); var P = sf.Boundary;
            int bestI = -1; double bestD = double.MaxValue;
            for (int i = 0; i < P.Count; i++)
            {
                var a = P[i]; var b = P[(i + 1) % P.Count]; double vx = b.x - a.x, vz = b.y - a.y, l2 = vx * vx + vz * vz; if (l2 < 400) continue;
                double t = MathX.Clamp(((p.x - a.x) * vx + (p.y - a.y) * vz) / l2, 0, 1), dx = a.x + vx * t - p.x, dz = a.y + vz * t - p.y, d = dx * dx + dz * dz;
                if (d < bestD) { bestD = d; bestI = i; }
            }
            if (bestI < 0) return;
            var A = P[bestI]; var B = P[(bestI + 1) % P.Count];
            double Lr = (B - A).Length + 120, mx = (A.x + B.x) / 2, mz = (A.y + B.y) / 2, nx = -(B.y - A.y), nz = B.x - A.x, nl = MathX.Hypot(nx, nz); nx /= nl; nz /= nl;
            if (sf.InSiteEnlarged(mx + nx * 10, mz + nz * 10) && !sf.InSiteEnlarged(mx - nx * 80, mz - nz * 80)) { nx = -nx; nz = -nz; }
            double w = widthM * sf.Cfg.SiteScaleFeetPerUnit;
            CG.Add(Node.Of(Prims.Box(Lr, .3, w), "roadExternal", "Road_" + label).At(mx + nx * (w / 2 + 4), sf.GroundY + .1, mz + nz * (w / 2 + 4)).RotY(-Math.Atan2(B.y - A.y, B.x - A.x)).InGroup("Site/Roads").ProbeLit());
        }

        // ------------------------------------------------------------------ Block F rooftop infinity pool, vanishing edge facing the hills
        static void InfinityPool(SiteFrame sf, SiteResult res, List<V2> pts, double cx, double cz, double ry)
        {
            double sxx = 0, szz = 0, sxz = 0;
            foreach (var q in pts) { double dx = q.x - cx, dz = q.y - cz; sxx += dx * dx; szz += dz * dz; sxz += dx * dz; }
            double ang = .5 * Math.Atan2(2 * sxz, sxx - szz);
            var ax = new V2(Math.Cos(ang), Math.Sin(ang)); var az = new V2(-Math.Sin(ang), Math.Cos(ang));
            double a0 = 1e9, a1 = -1e9, b0 = 1e9, b1 = -1e9;
            foreach (var q in pts) { double dx = q.x - cx, dz = q.y - cz, pa = dx * ax.x + dz * ax.y, pb = dx * az.x + dz * az.y; a0 = Math.Min(a0, pa); a1 = Math.Max(a1, pa); b0 = Math.Min(b0, pb); b1 = Math.Max(b1, pb); }
            var cands = new[] { (ax, a1, a0, b1 - b0), (new V2(-ax.x, -ax.y), -a0, -a1, b1 - b0), (az, b1, b0, a1 - a0), (new V2(-az.x, -az.y), -b0, -b1, a1 - a0) };
            var best = cands[0];
            foreach (var c in cands) if (-c.Item1.x > -best.Item1.x) best = c;
            var (dir, far, near, width) = best;
            double depthAll = far - near, ccx = cx + dir.x * (far + near) / 2, ccz = cz + dir.y * (far + near) / 2, yaw = Math.Atan2(dir.x, dir.y);
            var G = res.Root.Add(new Node("InfinityPool").At(ccx, ry, ccz).RotY(yaw).InGroup("Site/Pool").ProbeLit());
            double D = depthAll - 1, Wd = width - 1.5, pd = Math.Min(28, D * .48), pw = Wd - 8, zf = D / 2 - .2, zb = zf - pd;
            Node b(double w, double h, double d, double x, double y, double z, string m) => FlatContext.Box(G, w, h, d, x, y, z, m);
            b(Wd, .4, D, 0, .2, 0, "deckWood");
            b(pw + 2, 3.4, 1, 0, 1.9, zb - .5, "stoneDeck"); b(1, 3.4, pd + .6, -pw / 2 - .5, 1.9, zb + pd / 2, "stoneDeck"); b(1, 3.4, pd + .6, pw / 2 + .5, 1.9, zb + pd / 2, "stoneDeck");
            b(pw, .2, pd, 0, .5, zb + pd / 2, "poolTile");
            b(pw, 3.0, pd, 0, 2.0, zb + pd / 2, "water").Tag = "Water";
            b(pw + 2, .6, 1.6, 0, .7, zf + .9, "trough");
            var spill = b(pw + 2, .25, .15, 0, 3.45, zf + .08, "water"); spill.Tag = "WaterSpill"; spill.Name = "InfinityEdge";
            for (int i = -2; i <= 2; i++) b(.8, .5, .06, i * pw / 5, 1.1, zb + .03, "poolLight").NoShadows();
            int nL = Math.Max(2, (int)Math.Floor(pw / 7));
            for (int i = 0; i < nL; i++)
            {
                double x = -pw / 2 + 3.5 + i * (pw - 7) / Math.Max(1, nL - 1);
                var g = G.Add(new Node("Lounger").At(x, .4, zb - 5));
                FlatContext.B(g, 2.4, .5, 6.2, 0, .9, 0, "deckWood", .15);
                FlatContext.B(g, 2.2, .35, 4.2, 0, 1.3, .9, "lounger", .15);
                FlatContext.B(g, 2.2, .35, 2.2, 0, 1.9, -1.9, "lounger", .15).Rot = Q4.Euler(-.6, 0, 0);
                if (i % 2 == 0)
                {
                    FlatContext.Cyl(g, .08, .08, 8, 1.8, 4, -.5, "deckWood", 8);
                    FlatContext.M(g, Prims.Cylinder(0, 4, 1.4, 16, true), "umbrella", 1.8, 8, -.5);
                }
            }
            var cb = G.Add(new Node("Cabana").At(-Wd / 2 + 7, .4, -D / 2 + 7));
            foreach (var (x, z) in new[] { (-4, -4), (4, -4), (-4, 4), (4, 4) }) FlatContext.Box(cb, .5, 9, .5, x, 4.5, z, "deckWood");
            FlatContext.Box(cb, 9.4, .5, 9.4, 0, 9, 0, "deckWood");
            FlatContext.B(cb, 7, 1.3, 3, 0, .65, -2.5, "lounger", .3); FlatContext.B(cb, 7, 1.6, .8, 0, 1.8, -3.7, "lounger", .3);
            var R = SeededRandom.FromString(sf.Cfg.Seed, "pool");
            for (int i = 0; i < 4; i++)
            {
                double x = -Wd / 2 + 4 + i * (Wd - 8) / 3;
                b(5, 2, 2.4, x, 1.2, -D / 2 + 1.6, "stoneDeck");
                var leaves = new MeshData();
                for (int k = 0; k < 14; k++) leaves.Append(Prims.Plane(1.2, 1.2), M4.TRS(new V3(x + (R.Next() - .5) * 4, 2.6 + R.Next() * 1.6, -D / 2 + 1.6 + (R.Next() - .5) * 1.6), Q4.Euler(R.Next() * 2, R.Next() * 6, R.Next()), V3.One), null);
                G.Add(Node.Of(leaves, "leafCard"));
            }
            b(.1, 3.6, D, -Wd / 2, 2.2, 0, "railGlass").NoShadows(); b(.1, 3.6, D, Wd / 2, 2.2, 0, "railGlass").NoShadows(); b(Wd, 3.6, .1, 0, 2.2, -D / 2, "railGlass").NoShadows();
            V3 ToW(double lx, double ly, double lz) => new V3(ccx + lx * Math.Cos(yaw) + lz * Math.Sin(yaw), ry + ly, ccz - lx * Math.Sin(yaw) + lz * Math.Cos(yaw));
            res.Anchors["PoolCam.p0"] = ToW(-pw * .12, 7.6, zb - 2); res.Anchors["PoolCam.p1"] = ToW(pw * .12, 6.6, zb + 1.5);
            res.Anchors["PoolCam.l0"] = ToW(0, 2, zf + 140); res.Anchors["PoolCam.l1"] = ToW(pw * .1, 1, zf + 180);
        }

        // ------------------------------------------------------------------ social garden west of Block F and the urban forest towards Block H
        static void SocialGarden(SiteFrame sf, SiteResult res, List<(double x, double z, double r)> gzOut)
        {
            var bF = sf.Site.Block("F"); var bH = sf.Site.Block("H"); if (bF == null || bH == null) return;
            var Fp = sf.ToFrame(bF.Poly); var Hp = sf.ToFrame(bH.Poly); double GY = sf.GroundY;
            double ang = SiteFrame.Axis(Fp, out var c); double cx = c.x, cz = c.y;
            var u = new V2(Math.Cos(ang), Math.Sin(ang)); var v = new V2(-Math.Sin(ang), Math.Cos(ang));
            if (v.y > 0) v = new V2(-v.x, -v.y);
            if (u.x > 0) u = new V2(-u.x, -u.y);
            double Proj(V2 q, V2 d) => (q.x - cx) * d.x + (q.y - cz) * d.y;
            double hw = double.MinValue, hl = 0, hE = double.MaxValue;
            foreach (var q in Fp) { hw = Math.Max(hw, Proj(q, v)); hl = Math.Max(hl, Math.Abs(Proj(q, u))); }
            foreach (var q in Hp) hE = Math.Min(hE, Proj(q, new V2(-v.x, -v.y)));
            const double m = 3.281; double rotY = -Math.Atan2(u.y, u.x);
            var R = SeededRandom.FromString(sf.Cfg.Seed, "garden");
            Node Grp(double a, double b, double y = 0) => res.Root.Add(new Node("Garden").At(cx + u.x * a + v.x * b, GY + y, cz + u.y * a + v.y * b).RotY(rotY).InGroup("Site/Garden").ProbeLit());
            Node box(Node g, double w, double h, double d, double x, double y, double z, string mat) => FlatContext.Box(g, w, h, d, x, y, z, mat);

            // swimming pool 26.5 x 11 m with kids' pool, deck, loungers and changing-room gazebo
            {
                var g = Grp(0, hw + (3 + 5.5) * m); g.Name = "GardenPool";
                gzOut.Add((g.Pos.x, g.Pos.z, 25 * m));
                box(g, 34 * m, .7, 19 * m, 0, .35, 0, "poolDeck");
                box(g, 26.5 * m, .3, 11 * m, -2 * m, .72, 0, "water").Tag = "Water";
                box(g, 5 * m, .3, 11 * m, 13.5 * m, .66, 0, "water").Tag = "Water";
                box(g, 27 * m, .8, .4, -2 * m, 1.1, 5.7 * m, "sculpture"); box(g, 27 * m, .8, .4, -2 * m, 1.1, -5.7 * m, "sculpture");
                for (int i = 0; i < 6; i++)
                {
                    var l = g.Add(new Node("Lounger").At(-14 * m + i * 5 * m, .7, 8 * m));
                    FlatContext.B(l, 2.4, .5, 6.2, 0, .9, 0, "deckWood", .15).Rot = Q4.Yaw(Math.PI / 2);
                    FlatContext.B(l, 2.2, .35, 4.2, 0, 1.3, 0, "lounger", .15).Rot = Q4.Yaw(Math.PI / 2);
                }
                var gzb = g.Add(new Node("Gazebo").At(21 * m, .7, 0));
                box(gzb, 9 * m, 9, 7 * m, 0, 4.5, 0, "gazebo"); box(gzb, 10 * m, .6, 8 * m, 0, 9.3, 0, "pergola");
                res.Anchors["Garden.pool"] = g.Pos;
            }
            // social gathering lawn, ring walkway, gym strip, palm mound, sculptures, pavilion, shrub beds, benches
            {
                var g = Grp(-2 * m, hw + (3 + 11 + 6 + 21) * m); g.Name = "GardenLawn";
                gzOut.Add((g.Pos.x, g.Pos.z, 38 * m));
                res.Anchors["Garden.lawn"] = g.Pos;
                g.Add(Node.Of(Prims.Ellipse(40 * m, 30 * m, .12), "gardenLawn2"));
                g.Add(Node.Of(Prims.Ellipse(30 * m, 21 * m, .22, 27.8 * m, 18.8 * m), "gardenPaving"));
                g.Add(Node.Of(Prims.Ellipse(27.8 * m, 18.8 * m, .2), "gardenLawn"));
                box(g, 30 * m, .25, 4 * m, 0, .25, -21 * m, "rubber");
                for (int i = 0; i < 5; i++) box(g, 1.2, 4, 1.2, -12 * m + i * 6 * m, 2, -21 * m, "play" + i);
                void Palm(double x, double z, double h)
                {
                    FlatContext.Cyl(g, .4, .65, h, x, h / 2 + 1, z, "palmTrunk", 8);
                    var fr = new MeshData();
                    for (int j = 0; j < 9; j++) { double b = j / 9.0 * MathX.TAU; fr.Append(Prims.Plane(2.4, 9), M4.TRS(new V3(x + Math.Cos(b) * 3.2, h + .4, z + Math.Sin(b) * 3.2), Q4.Euler(0, -b + Math.PI / 2, 0) * Q4.AxisAngle(new V3(1, 0, 0), 1.0), V3.One), null); }
                    g.Add(Node.Of(fr, "leafCard").WithTag("Plant"));
                }
                Palm(-9 * m, 4 * m, 20); Palm(-8 * m, 6 * m, 17); Palm(-11 * m, 3 * m, 22);
                foreach (var (x, z) in new[] { (-10 * m, 5 * m), (8 * m, 22 * m), (-30 * m, 10 * m) })
                {
                    FlatContext.M(g, Prims.TorusKnot(1.4, .38, 90, 12, 2, 3), "sculpture", x, 4.2, z);
                    box(g, 2.6, 1.6, 2.6, x, .8, z, "gardenPaving");
                }
                var pv = g.Add(new Node("Pavilion").At(-34 * m, .2, 16 * m).RotY(.5));
                box(pv, 9 * m, .4, 6 * m, 0, .2, 0, "gardenPaving");
                foreach (var (x, z) in new[] { (-4, -2.6), (4, -2.6), (-4, 2.6), (4, 2.6) }) box(pv, .6, 10, .6, x * m, 5, z * m, "pergola");
                for (double i = -4; i <= 4.001; i += .8) box(pv, .3, .5, 6 * m, i * m, 10.2, 0, "pergola");
                for (int k = 0; k < 7; k++) { double a = -1.9 + k * .28; box(g, 9 * m, 1.4, 2 * m, Math.Cos(a) * 36 * m, .7, Math.Sin(a) * 27 * m, "shrub").Rot = Q4.Yaw(-a - Math.PI / 2); }
                for (int k = 0; k < 10; k++) { double a = k / 10.0 * MathX.TAU; box(g, 6, 1.5, 1.6, Math.Cos(a) * 30.8 * m, .95, Math.Sin(a) * 21.6 * m, "bench").Rot = Q4.Yaw(-a); }
            }
            // urban forest between Block F and Block H, with a winding trail
            {
                double near = hw + 4 * m, far = Math.Max(near + 30, hE - 6 * m), mid = (near + far) / 2;
                var g = Grp(0, -mid); g.Name = "UrbanForest";
                box(g, (2 * hl / m + 10) * m, .25, far - near, 0, .18, 0, "gardenLawn2");
                var gm = M4.TRS(g.Pos, g.Rot, V3.One);
                for (int k = 0; k < sf.Cfg.ForestTreeCount; k++)
                {
                    double x = (R.Next() - .5) * (2 * hl + 8 * m), z = (R.Next() - .5) * (far - near - 6), r = 4.5 + R.Next() * 4, hT = r * .9 + 7;
                    var wp = gm.Point(new V3(x, 0, z));
                    res.Trees.Add(new TreeSpec { Pos = new V3(wp.x, GY, wp.z), Radius = r, TrunkHeight = hT, Hue = .24 + R.Next() * .07, Near = true, Variant = k % 3 });
                }
                var trail = new List<V2>();
                for (int i = 0; i <= 48; i++) { double t = i / 48.0; trail.Add(new V2((t - .5) * (2 * hl + 6 * m), Math.Sin(t * MathX.TAU) * (far - near) * .25)); }
                g.Add(Node.Of(Prims.Ribbon(trail, 4.8, .32), "gardenPaving", "ForestTrail"));
            }
        }

        // ------------------------------------------------------------------ landscape beyond the campus
        static void Landscape(SiteFrame sf, SiteResult res, SeededRandom R)
        {
            double GY = sf.GroundY, cx = sf.SiteCentre.x, cz = sf.SiteCentre.y, cfgNear = sf.Cfg.NearTreeRadiusFt;
            var L = res.Root.Add(new Node("Landscape").InGroup("Site/Landscape").ProbeLit());
            L.Add(Node.Of(Prims.Ellipse(3600, 3600, GY - .02, 0, 0, 96), "ground", "Ground").WithCollider());
            // ring of trees: within NearTreeRadius they get the detailed model, beyond it the cheap one
            for (int k = 0; k < sf.Cfg.RingTreeCount; k++)
            {
                double a = 0, d = 0; int tries = 0;
                do { a = R.Next() * 6.283; d = 90 + Math.Pow(R.Next(), .8) * 900; } while (sf.InSiteEnlarged(cx + Math.Cos(a) * d, cz + Math.Sin(a) * d) && ++tries < 30);
                double r = 6 + R.Next() * 9, hT = r * .8 + 6;
                res.Trees.Add(new TreeSpec { Pos = new V3(cx + Math.Cos(a) * d, GY, cz + Math.Sin(a) * d), Radius = d < cfgNear ? r * .9 : r, TrunkHeight = hT, Hue = .24 + R.Next() * .06, Near = d < cfgNear, Variant = k % 3 });
            }
            // low-rise rooftops between the trees
            var walls = new MeshData(); var roofs = new MeshData(); var roofs2 = new MeshData();
            for (int k = 0; k < 70; k++)
            {
                double a = R.Next() * 6.283, d = 140 + R.Next() * 820, x = cx + Math.Cos(a) * d, z = cz + Math.Sin(a) * d;
                double w = 18 + R.Next() * 22, dp = 16 + R.Next() * 18, h = 10 + R.Next() * 16, ry = R.Next() * 3;
                if (sf.InSiteEnlarged(x, z)) continue;
                walls.Append(Prims.Box(w, h, dp), M4.TRS(new V3(x, GY + h / 2, z), Q4.Yaw(ry), V3.One), null);
                (k % 3 != 0 ? roofs : roofs2).Append(Prims.Box(w + 1, 1, dp + 1), M4.TRS(new V3(x, GY + h + .5, z), Q4.Yaw(ry), V3.One), null);
            }
            L.Add(Node.Of(walls, "house", "Houses")); L.Add(Node.Of(roofs, "house")); L.Add(Node.Of(roofs2, "houseRoof"));
            // layered hills (blue with distance; height fog in Phase 2 completes the look)
            var noise = new Noise2D(SeededRandom.FromString(sf.Cfg.Seed, "hills"));
            // Each hill range is a height-field band (rows across its width) with a rounded cross-section, tapered at both ends.
            void Ridge(double rad, double hgt, double dist, string mat, double count, double seed)
            {
                var m = new MeshData(); const int segs = 240, rows = 8; const double arc = 2.9, a0 = Math.PI - 1.45;
                var idx = new int[segs + 1, rows + 1];
                for (int i = 0; i <= segs; i++)
                {
                    double t = i / (double)segs, an = a0 + t * arc;
                    double n = noise.Noise(Math.Cos(an) * count + seed, Math.Sin(an) * count), n2 = noise.Noise(Math.Cos(an) * count * 2.5 + seed, Math.Sin(an) * count * 2.5) * .18;
                    double peak = hgt * MathX.Clamp(.62 + .38 * n + n2, .18, 1.2) * MathX.SmoothStep(0, .08, t) * MathX.SmoothStep(1, .92, t);
                    for (int j = 0; j <= rows; j++)
                    {
                        double u = j / (double)rows, r = dist + rad * .35 - u * rad * 1.35, prof = Math.Pow(Math.Sin(Math.PI * u), 1.4);
                        var p = new V3(cx + Math.Cos(an) * r, GY + peak * prof, cz + Math.Sin(an) * r);
                        idx[i, j] = m.V(p, V3.Up, new V2(t * 40, u * 4));
                    }
                }
                for (int i = 0; i < segs; i++)
                    for (int j = 0; j < rows; j++)
                    {
                        int p00 = idx[i, j], p10 = idx[i + 1, j], p01 = idx[i, j + 1], p11 = idx[i + 1, j + 1];
                        m.TriFacing(p00, p10, p11, V3.Up); m.TriFacing(p00, p11, p01, V3.Up);
                    }
                m.ComputeSmoothNormals();
                L.Add(Node.Of(m, mat, "Hills").NoShadows());
            }
            Ridge(700, 210, 1500, "hill0", 2.2, 1.3); Ridge(800, 300, 2200, "hill1", 1.8, 5.1); Ridge(900, 380, 3000, "hill2", 1.5, 9.7);
        }
    }

    /// <summary>Blocks A–G: floor-by-floor facades (slab edges, framed windows in projecting surrounds, balconies) + a simple LOD1 mass.</summary>
    public static class BlockFacadeBuilder
    {
        // material slots of the LOD0 mesh
        static readonly string[] Mats = { "blockFacade", "blockRoof", "blockSlab", "blockWindow", "blockWindowLitA", "blockWindowLitB", "blockFrame", "blockRail" };

        public static BlockLods Build(string name, List<V2> pts, int floors, BuildConfig cfg, SeededRandom R)
        {
            double FH = cfg.FloorToFloorFt, plinth = cfg.PlinthFt, Hb = floors * FH + plinth;
            var c = EarClip.Centroid(pts);
            var mass = Prims.Prism(pts, 0, Hb);
            var lod1 = new Node("Block_" + name + "_LOD1").InGroup("Blocks/" + name);
            lod1.Add(Node.Of(mass, new[] { "blockRoof", "blockFacade" }));

            var m = new MeshData();
            m.Append(mass, M4.Identity, new[] { 1, 0 });
            for (int i = 0; i < pts.Count; i++)
            {
                var a = pts[i]; var b = pts[(i + 1) % pts.Count]; double L = (b - a).Length; if (L < 6) continue;
                double ux = (b.x - a.x) / L, uz = (b.y - a.y) / L;
                // outward normal (test against centroid)
                double nx = uz, nz = -ux; var mid = new V2((a.x + b.x) / 2, (a.y + b.y) / 2);
                if ((mid.x - c.x) * nx + (mid.y - c.y) * nz < 0) { nx = -nx; nz = -nz; }
                double yaw = -Math.Atan2(uz, ux);
                // local frame: x along the edge (boxes are symmetric in depth, so only the centre offset uses the outward normal)
                var q = Q4.Yaw(yaw);
                void Box(int slot, double along, double y, double outw, double w, double h, double d)
                {
                    var centre = new V3(a.x + ux * along + nx * outw, y, a.y + uz * along + nz * outw);
                    m.Append(Prims.Box(w, h, d), M4.TRS(centre, q, V3.One), new[] { slot });
                }
                int bays = Math.Max(1, (int)Math.Floor(L / 11)); double bay = L / bays;
                for (int k = 0; k < floors; k++)
                {
                    double yf = plinth + k * FH;
                    Box(2, L / 2, yf + .05, .22, L, .6, .44);                                        // slab edge band
                    if (k == 0) continue;                                                             // ground floor: plain base
                    for (int j = 0; j < bays; j++)
                    {
                        double along = (j + .5) * bay;
                        bool balcony = L > 40 && j % 3 == 1 && k < floors - 1;
                        if (balcony)
                        {
                            Box(2, along, yf + .2, 2.2, 8.4, .4, 4.4);                                // balcony slab
                            Box(7, along, yf + 2.0, 4.35, 8.4, 3.3, .08);                             // glass rail (front)
                            Box(6, along, yf + 3.7, 4.35, 8.6, .12, .14);                             // handrail
                            Box(6, along, yf + 4.1, .06, 6.2, 8.0, .14);                              // sliding door frame
                            Box(3 + R.Int(0, 3), along, yf + 4.0, .1, 5.8, 7.6, .06);                 // sliding door glass
                        }
                        else
                        {
                            double ww = Math.Min(5.5, bay - 2.5), wh = 4.6, wy = yf + 2.6 + wh / 2;
                            Box(0, along, wy, .14, ww + .9, wh + .9, .28);                            // projecting surround
                            Box(6, along, wy, .2, ww + .2, wh + .2, .2);                              // dark frame
                            Box(3 + R.Int(0, 3), along, wy, .31, ww, wh, .04);                        // glass (3 groups so nights can light a random mix)
                            Box(2, along, yf + 2.5, .32, ww + 1.1, .16, .45);                         // sill
                        }
                    }
                }
            }
            var lod0 = new Node("Block_" + name + "_LOD0").InGroup("Blocks/" + name);
            lod0.Add(Node.Of(m, Mats));
            return new BlockLods { Name = name, Lod0 = lod0, Lod1 = lod1, Centre = new V3(c.x, 0, c.y), Height = Hb };
        }
    }
}
