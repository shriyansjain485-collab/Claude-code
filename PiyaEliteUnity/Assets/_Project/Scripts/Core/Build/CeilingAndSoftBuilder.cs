// Curtains with pelmets, recessed downlights, cove-lit false ceilings with gypsum cornices, crystal chandeliers and framed art.
using System;
using System.Collections.Generic;
using PiyaElite.Core.Data;
using PiyaElite.Core.Geometry;
using PiyaElite.Core.Math3;

namespace PiyaElite.Core.Build
{
    public static class CeilingAndSoftBuilder
    {
        public static void Build(FlatContext ctx)
        {
            Curtains(ctx);
            Downlights(ctx);
            CoveCeilings(ctx);
            Chandeliers(ctx);
            Art(ctx);
        }

        // ------------------------------------------------------------------ pleated linen curtains + sheers + rods + pelmets
        static void Curtains(FlatContext ctx)
        {
            var f = ctx.F;
            foreach (var r in f.Wins)
            {
                bool hz = r.Horizontal; int mx = (r.x0 + r.x1) >> 1, my = (r.y0 + r.y1) >> 1;
                foreach (int sd in new[] { -1, 1 })
                {
                    int sx = hz ? mx : (sd < 0 ? r.x0 - 2 : r.x1 + 1), sy = hz ? (sd < 0 ? r.y0 - 2 : r.y1 + 1) : my;
                    var rm = f.RoomAt(sx, sy);
                    if (rm == null || !FlatContext.Is(rm.Name, "bedroom|living|drawing|dining")) continue;
                    double x0 = ctx.c(r.x0), z0 = ctx.c(r.y0), x1 = ctx.c(r.x1), z1 = ctx.c(r.y1);
                    const double off = .4, ch = 8.45, pw = 1.25; double cy = .2 + ch / 2, L = hz ? x1 - x0 : z1 - z0, ry = hz ? 0 : Math.PI / 2;
                    int folds = Math.Max(3, (int)Math.Round(L * 1.6));
                    string group = FlatContext.RoomGroup(rm, "Furniture");
                    Node Panel(MeshData g, string mat, double x, double z, bool sheer)
                    {
                        var n = Node.Of(g, mat, sheer ? "Sheer" : "Curtain").At(x, cy, z).RotY(ry).InGroup(group);
                        n.Kind = NodeKind.Dynamic; n.Tag = "Curtain";
                        if (sheer) n.CastShadows = false;
                        return ctx.Root.Add(n);
                    }
                    if (hz)
                    {
                        double z = sd < 0 ? z0 - off : z1 + off;
                        Panel(Prims.Pleat(pw, ch, .09, 4), "curtain", x0 - .25, z, false);
                        Panel(Prims.Pleat(pw, ch, .09, 4), "curtain", x1 + .25, z, false);
                        Panel(Prims.Pleat(L - .4, ch, .04, folds), "sheer", (x0 + x1) / 2, z + (sd < 0 ? .12 : -.12), true);
                        ctx.Root.Add(Node.Of(Prims.Boxes(new[] { new Box(x0 - 1.1, 8.7, z - .04, x1 + 1.1, 8.78, z + .04) }), "rod").InGroup(group).NoShadows());
                        // pelmet box hiding the track
                        double wallZ = sd < 0 ? z0 : z1, outZ = sd < 0 ? z0 - .62 : z1 + .62;
                        ctx.Root.Add(Node.Of(Prims.Boxes(new[] { new Box(x0 - 1.25, 8.55, wallZ, x1 + 1.25, ctx.CEIL, outZ), }), "pelmet").InGroup(group));
                    }
                    else
                    {
                        double x = sd < 0 ? x0 - off : x1 + off;
                        Panel(Prims.Pleat(pw, ch, .09, 4), "curtain", x, z0 - .25, false);
                        Panel(Prims.Pleat(pw, ch, .09, 4), "curtain", x, z1 + .25, false);
                        Panel(Prims.Pleat(L - .4, ch, .04, folds), "sheer", x + (sd < 0 ? .12 : -.12), (z0 + z1) / 2, true);
                        ctx.Root.Add(Node.Of(Prims.Boxes(new[] { new Box(x - .04, 8.7, z0 - 1.1, x + .04, 8.78, z1 + 1.1) }), "rod").InGroup(group).NoShadows());
                        double wallX = sd < 0 ? x0 : x1, outX = sd < 0 ? x0 - .62 : x1 + .62;
                        ctx.Root.Add(Node.Of(Prims.Boxes(new[] { new Box(wallX, 8.55, z0 - 1.25, outX, ctx.CEIL, z1 + 1.25) }), "pelmet").InGroup(group));
                    }
                }
            }
        }

        // ------------------------------------------------------------------ recessed ceiling lights
        static void Downlights(FlatContext ctx)
        {
            foreach (var rm in ctx.F.Rooms)
            {
                if (FlatContext.Is(rm.Name, "balcony|utility|dry")) continue;
                var discs = new MeshData();
                foreach (var q in rm.FloorRects)
                {
                    double w = (q.x1 - q.x0) / ctx.K, d = (q.y1 - q.y0) / ctx.K;
                    if (w < 3 || d < 3) continue;
                    int nx = Math.Max(1, (int)Math.Round(w / 6)), nz = Math.Max(1, (int)Math.Round(d / 6));
                    for (int a = 0; a < nx; a++)
                        for (int b = 0; b < nz; b++)
                        {
                            double x = ctx.c(q.x0) + (a + .5) * w / nx, z = ctx.c(q.y0) + (b + .5) * d / nz;
                            discs.Append(Prims.Cylinder(.2, .2, .03, 20), M4.TRS(new V3(x, ctx.CEIL - .015, z), Q4.Identity, V3.One), null);
                            ctx.Light(LightKind.Downlight, rm.Name, new V3(x, ctx.CEIL - .05, z), 0xfff1dc, 10, new V3(0, -1, 0));
                        }
                }
                if (discs.VertexCount > 0) ctx.Root.Add(Node.Of(discs, "downlight", "Downlights").InGroup(FlatContext.RoomGroup(rm, "Ceiling")).NoShadows());
            }
        }

        // ------------------------------------------------------------------ false ceiling with concealed warm cove + gypsum cornice
        // Section from the wall inwards: solid bulkhead (y0..CEIL), then a recessed shelf (y0..y0+.12) carrying the LED strip,
        // closed by an upstand lip (y0..y0+.3). Light spills over the lip onto the raised central ceiling.
        static void CoveCeilings(FlatContext ctx)
        {
            double CEIL = ctx.CEIL, drop = ctx.Cfg.FalseCeilingDropFt, cor = ctx.Cfg.CorniceFt;
            foreach (var rm in ctx.F.Rooms)
            {
                if (!FlatContext.Is(rm.Name, "living|drawing|dining|^bedroom")) continue;
                if (rm.FloorRects.Count == 0) continue;
                var q = ShellBuilder.LargestRect(ctx, rm);
                double x0 = q.x0 + .05, z0 = q.z0 + .05, x1 = q.x1 - .05, z1 = q.z1 - .05;
                if (x1 - x0 < 6 || z1 - z0 < 6) continue;
                double bw = Math.Min(1.8, (x1 - x0) * .18), y0 = CEIL - drop;
                List<Box> Ring(double i0, double i1, double ya, double yb) => new List<Box>
                {
                    new Box(x0 + i0, ya, z0 + i0, x1 - i0, yb, z0 + i1), new Box(x0 + i0, ya, z1 - i1, x1 - i0, yb, z1 - i0),
                    new Box(x0 + i0, ya, z0 + i1, x0 + i1, yb, z1 - i1), new Box(x1 - i1, ya, z0 + i1, x1 - i0, yb, z1 - i1)
                };
                string grp = FlatContext.RoomGroup(rm, "Ceiling");
                var bulk = Ring(0, bw - .45, y0, CEIL);
                bulk.AddRange(Ring(bw - .45, bw, y0, y0 + .12));            // shelf
                bulk.AddRange(Ring(bw - .05, bw, y0 + .12, y0 + .3));        // upstand lip
                ctx.Root.Add(Node.Of(Prims.Boxes(bulk), "falseCeiling", "FalseCeiling").InGroup(grp));
                ctx.Root.Add(Node.Of(Prims.Boxes(Ring(bw - .3, bw - .18, y0 + .12, y0 + .15)), "coveStrip", "CoveStrip").InGroup(grp).NoShadows());
                double cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, sy = y0 + .14, inner = bw - .24;
                ctx.Light(LightKind.Cove, rm.Name, new V3(cx, sy, z0 + inner), 0xffcf8a, 4, new V3(1, 0, 0), x1 - x0 - 2 * inner);
                ctx.Light(LightKind.Cove, rm.Name, new V3(cx, sy, z1 - inner), 0xffcf8a, 4, new V3(1, 0, 0), x1 - x0 - 2 * inner);
                ctx.Light(LightKind.Cove, rm.Name, new V3(x0 + inner, sy, cz), 0xffcf8a, 4, new V3(0, 0, 1), z1 - z0 - 2 * inner);
                ctx.Light(LightKind.Cove, rm.Name, new V3(x1 - inner, sy, cz), 0xffcf8a, 4, new V3(0, 0, 1), z1 - z0 - 2 * inner);

                // gypsum cornice where the bulkhead meets the walls (two-step profile)
                var cornice = Ring(-.05, .12, y0 - cor, y0);
                cornice.AddRange(Ring(-.05, .2, y0 - cor * .45, y0));
                ctx.Root.Add(Node.Of(Prims.Boxes(cornice), "cornice", "Cornice").InGroup(grp));
            }
        }

        // ------------------------------------------------------------------ crystal chandeliers in living & drawing rooms
        static void Chandeliers(FlatContext ctx)
        {
            var spots = new List<(double x, double z)>();
            foreach (var e in ctx.F.Extras) if (e.T == "coffee") spots.Add((ctx.c((e.X0 + e.X1) / 2), ctx.c((e.Y0 + e.Y1) / 2)));
            foreach (var rm in ctx.F.Rooms)
                if (FlatContext.Is(rm.Name, "drawing") && !spots.Exists(p => MathX.Hypot(p.x - ctx.c(rm.Cx), p.z - ctx.c(rm.Cy)) < 8)) spots.Add((ctx.c(rm.Cx), ctx.c(rm.Cy)));
            foreach (var (x, z) in spots)
            {
                var room = ctx.RoomAtFeet(x, z);
                var G = ctx.Root.Add(new Node("Chandelier").At(x, ctx.CEIL, z).InGroup(FlatContext.RoomGroup(room, "Lights")).AsKind(NodeKind.Keep).WithTag("Chandelier"));
                FlatContext.Cyl(G, .03, .03, 1.2, 0, -.6, 0, "chandelierGold", 8);
                var crystals = new MeshData();
                foreach (var (r, y, n) in new[] { (1.25, -1.4, 28), (.9, -1.95, 20), (.55, -2.45, 12) })
                {
                    var ring = Node.Of(Prims.Torus(r, .035, 8, 48), "chandelierGold").At(0, y, 0); ring.Rot = Q4.Euler(Math.PI / 2, 0, 0); G.Add(ring);
                    for (int i = 0; i < n; i++)
                    {
                        double a = (double)i / n * MathX.TAU;
                        for (int j = 0; j < 3; j++) crystals.Append(Prims.Octahedron(.08), M4.TRS(new V3(Math.Cos(a) * r, y - .18 - j * .17, Math.Sin(a) * r), Q4.Identity, new V3(1, 1.6, 1)), null);
                    }
                }
                G.Add(Node.Of(crystals, "crystal").NoShadows());
                G.Add(Node.Of(Prims.Sphere(.25, 16, 12), "bulb").At(0, -1.9, 0).NoShadows());
                ctx.Light(LightKind.Chandelier, room?.Name, new V3(x, ctx.CEIL - 1.9, z), 0xffe2b0, 14);
            }
        }

        // ------------------------------------------------------------------ framed art on feature walls
        static void Art(FlatContext ctx)
        {
            int ai = 0;
            foreach (var a in ctx.F.Accents)
            {
                bool ns = a.Side == "N" || a.Side == "S";
                double mid = ctx.c((a.A + a.B) / 2.0), fc = ctx.c(a.Face), len = ctx.c(a.B - a.A);
                if (len < 4) continue;
                bool blocked = ctx.F.Slides.Exists(r => ns ? (Math.Abs((r.y0 + r.y1) / 2.0 - a.Face) < 5 && r.x1 > a.A && r.x0 < a.B) : (Math.Abs((r.x0 + r.x1) / 2.0 - a.Face) < 5 && r.y1 > a.A && r.y0 < a.B));
                if (blocked) continue;
                double aw = Math.Min(a.Kind == "bed" ? 4.6 : 5.5, len * .55), ah = aw * .6, yc = a.Kind == "bed" ? 6.4 : 6.0;
                int dn = a.Side == "N" || a.Side == "W" ? 1 : -1;
                double px = ns ? mid : fc + dn * .09, pz = ns ? fc + dn * .09 : mid;
                double rot = ns ? (dn > 0 ? 0 : Math.PI) : (dn > 0 ? Math.PI / 2 : -Math.PI / 2);
                var room = ctx.F.RoomNamed(a.Room);
                var G = ctx.Root.Add(new Node("Art").At(px, yc, pz).RotY(rot).InGroup(FlatContext.RoomGroup(room, "Furniture")).AsKind(NodeKind.Keep).WithTag("Art"));
                G.SetMeta("index", (ai % 4).ToString());
                G.Add(Node.Of(Prims.BevelBox(aw + .25, ah + .25, .12, .03), "artFrame"));
                G.Add(Node.Of(Prims.Plane(aw, ah), "art" + (ai++ % 4)).At(0, 0, .065));
            }
        }
    }
}
