// Loose and built-in furniture: furn boxes (wardrobes, units, seats), TV walls, sofas, extras (rugs, dining, planters, pots,
// side tables, chairs, coffee tables) and beds. Port of the matching blocks of build() in index.html.
using System;
using System.Collections.Generic;
using PiyaElite.Core.Data;
using PiyaElite.Core.Geometry;
using PiyaElite.Core.Math3;

namespace PiyaElite.Core.Build
{
    public static class FurnitureBuilder
    {
        public static void Build(FlatContext ctx)
        {
            Furn(ctx);
            TvWalls(ctx);
            Sofas(ctx);
            Extras(ctx);
            Beds(ctx);
        }

        // ------------------------------------------------------------------ furn boxes
        static void Furn(FlatContext ctx)
        {
            var mats = new Dictionary<string, string> { ["bed"] = "bed", ["wardrobe"] = "wardrobe", ["unit"] = "unit", ["seat"] = "seat", ["sofa"] = "sofaFabric", ["counter"] = "counter" };
            foreach (var fu in ctx.F.Furn)
            {
                double h = fu.H;
                var a = new Box(ctx.c(fu.R.x0) + .08, 0, ctx.c(fu.R.y0) + .08, ctx.c(fu.R.x1) - .08, h, ctx.c(fu.R.y1) - .08);
                var c = a.Center;
                var g = ctx.AddAt(c.x, c.z, "Furniture", new Node(fu.Kind));
                g.Add(Node.Of(Prims.BevelBoxes(new[] { a }, fu.Kind == "wardrobe" ? .03 : .1), mats.TryGetValue(fu.Kind, out var m) ? m : "default"));
                if (fu.Kind == "bed") g.Add(Node.Of(Prims.BevelBoxes(new[] { new Box(a.x0 + .15, h, a.z0 + .15, a.x1 - .15, h + .35, a.z1 - .15) }, .1), "bedTop"));
                if (fu.Kind == "counter") g.Add(Node.Of(Prims.Boxes(new[] { new Box(a.x0 - .05, h, a.z0 - .05, a.x1 + .05, h + .12, a.z1 + .05) }), "counterTop"));
                if (fu.Kind == "sofa") g.Add(Node.Of(Prims.BevelBoxes(new[] { new Box(a.x0 + .2, h, a.z0 + .2, a.x1 - .2, h + .25, a.z1 - .2) }, .1), "cushion"));
                if (fu.Kind == "wardrobe") WardrobeShutters(ctx, g, a);
            }
        }

        /// <summary>Shutter joints and brass pulls on the open face of a wardrobe (the face that looks into the room).</summary>
        static void WardrobeShutters(FlatContext ctx, Node g, Box a)
        {
            var s = a.Size; bool alongX = s.x >= s.z;
            // pick the face whose outside cell is walkable floor
            double cx = (a.x0 + a.x1) / 2, cz = (a.z0 + a.z1) / 2;
            double faceCoord; int sign;
            if (alongX)
            {
                bool front = ctx.F.Walkable((int)(cx * ctx.K), (int)((a.z1 + .5) * ctx.K));
                faceCoord = front ? a.z1 : a.z0; sign = front ? 1 : -1;
            }
            else
            {
                bool front = ctx.F.Walkable((int)((a.x1 + .5) * ctx.K), (int)(cz * ctx.K));
                faceCoord = front ? a.x1 : a.x0; sign = front ? 1 : -1;
            }
            double len = alongX ? s.x : s.z; int n = Math.Max(1, (int)Math.Round(len / 1.75)); double sw = len / n;
            var joints = new List<Box>(); var pulls = new List<Box>();
            for (int i = 0; i <= n; i++)
            {
                double t = (alongX ? a.x0 : a.z0) + i * sw;
                if (i > 0 && i < n) joints.Add(alongX ? new Box(t - .012, .15, faceCoord - .01 * sign, t + .012, s.y - .1, faceCoord + .005 * sign) : new Box(faceCoord - .01 * sign, .15, t - .012, faceCoord + .005 * sign, s.y - .1, t + .012));
                if (i < n)
                {
                    double px = (alongX ? a.x0 : a.z0) + (i + (i % 2 == 0 ? .85 : .15)) * sw;
                    pulls.Add(alongX ? new Box(px - .025, 3.2, faceCoord, px + .025, 4.6, faceCoord + .06 * sign) : new Box(faceCoord, 3.2, px - .025, faceCoord + .06 * sign, 4.6, px + .025));
                }
            }
            if (joints.Count > 0) g.Add(Node.Of(Prims.Boxes(joints), "black").NoShadows());
            g.Add(Node.Of(Prims.Boxes(pulls), "brass").NoShadows());
        }

        // ------------------------------------------------------------------ TV walls
        static void TvWalls(FlatContext ctx)
        {
            foreach (var t in ctx.F.Tvs)
            {
                double fa = t.Face / ctx.K, cc = t.C / ctx.K, pw = t.Pw, tw = Math.Min(t.Tw, pw - .6), th = tw * .5625;
                int n = t.Side == "N" || t.Side == "W" ? 1 : -1; bool ns = t.Side == "N" || t.Side == "S";
                Box B(double a0, double a1, double d0, double d1, double y0, double y1)
                {
                    double p0 = fa + n * d0, p1 = fa + n * d1, lo = Math.Min(p0, p1), hi = Math.Max(p0, p1);
                    return ns ? new Box(cc + a0, y0, lo, cc + a1, y1, hi) : new Box(lo, y0, cc + a0, hi, y1, cc + a1);
                }
                var room = ctx.F.RoomNamed(t.Room);
                var g = ctx.Root.Add(new Node("TvWall").InGroup(FlatContext.RoomGroup(room, "Furniture")));
                g.Add(Node.Of(Prims.Boxes(new[] { B(-pw / 2, pw / 2, 0, .14, .4, 8.2) }), "tvPanel"));
                g.Add(Node.Of(Prims.Boxes(new[] { B(-pw / 2 + .25, pw / 2 - .25, .14, .18, 7.6, 7.75) }), "tvStrip"));
                const double ty = 3.4;
                g.Add(Node.Of(Prims.Boxes(new[] { B(-tw / 2, tw / 2, .14, .3, ty, ty + th) }), "tvBody"));
                g.Add(Node.Of(Prims.Boxes(new[] { B(-tw / 2 + .05, tw / 2 - .05, .3, .31, ty + .05, ty + th - .05) }), "tvScreen"));
                double cw = Math.Min(pw * .85, t.Tw > 5 ? 7.5 : 5.5);
                g.Add(Node.Of(Prims.Boxes(new[] { B(-cw / 2, cw / 2, .14, 1.45, .55, 1.55) }), "tvConsole"));
                g.Add(Node.Of(Prims.Boxes(new[] { B(-cw / 2 + .1, cw / 2 - .1, .14, 1.35, .5, .55) }), "tvLeg"));
                // concealed LED wash above the panel strip
                var strip = B(-pw / 2 + .25, pw / 2 - .25, .14, .18, 7.6, 7.75).Center;
                ctx.Light(LightKind.Cove, t.Room, strip, 0xffd9a8, 6, ns ? new V3(1, 0, 0) : new V3(0, 0, 1), pw - .5);
            }
        }

        // ------------------------------------------------------------------ sofas with back and arms
        static void Sofas(FlatContext ctx)
        {
            foreach (var q in ctx.F.Sofas)
            {
                double x0 = ctx.c(q.R.x0) + .08, z0 = ctx.c(q.R.y0) + .08, x1 = ctx.c(q.R.x1) - .08, z1 = ctx.c(q.R.y1) - .08; const double bt = .75, at = .5;
                var baseB = new List<Box> { new Box(x0, 0, z0, x1, 1.15, z1) }; var back = new List<Box>(); var arm = new List<Box>(); var cush = new List<Box>();
                switch (q.Side)
                {
                    case "N": back.Add(new Box(x0, 0, z0, x1, 2.9, z0 + bt)); arm.Add(new Box(x0, 0, z0, x0 + at, 2.1, z1)); arm.Add(new Box(x1 - at, 0, z0, x1, 2.1, z1)); cush.Add(new Box(x0 + at, 1.15, z0 + bt, x1 - at, 1.55, z1 - .05)); break;
                    case "S": back.Add(new Box(x0, 0, z1 - bt, x1, 2.9, z1)); arm.Add(new Box(x0, 0, z0, x0 + at, 2.1, z1)); arm.Add(new Box(x1 - at, 0, z0, x1, 2.1, z1)); cush.Add(new Box(x0 + at, 1.15, z0 + .05, x1 - at, 1.55, z1 - bt)); break;
                    case "W": back.Add(new Box(x0, 0, z0, x0 + bt, 2.9, z1)); arm.Add(new Box(x0, 0, z0, x1, 2.1, z0 + at)); arm.Add(new Box(x0, 0, z1 - at, x1, 2.1, z1)); cush.Add(new Box(x0 + bt, 1.15, z0 + at, x1 - .05, 1.55, z1 - at)); break;
                    default: back.Add(new Box(x1 - bt, 0, z0, x1, 2.9, z1)); arm.Add(new Box(x0, 0, z0, x1, 2.1, z0 + at)); arm.Add(new Box(x0, 0, z1 - at, x1, 2.1, z1)); cush.Add(new Box(x0 + .05, 1.15, z0 + at, x1 - bt, 1.55, z1 - at)); break;
                }
                var g = ctx.AddAt((x0 + x1) / 2, (z0 + z1) / 2, "Furniture", new Node("Sofa"));
                g.Add(Node.Of(Prims.BevelBoxes(baseB, .08), "sofaBase"));
                g.Add(Node.Of(Prims.BevelBoxes(cush, .18), "sofaCushion"));
                g.Add(Node.Of(Prims.BevelBoxes(back, .18), "sofaBack"));
                g.Add(Node.Of(Prims.BevelBoxes(arm, .18), "sofaArm"));
            }
        }

        // ------------------------------------------------------------------ extras
        static readonly Dictionary<string, string> RugMat = new Dictionary<string, string> { ["grey"] = "rugGrey", ["sand"] = "rugSand", ["jute"] = "rugJute" };

        static void Extras(FlatContext ctx)
        {
            foreach (var e in ctx.F.Extras)
            {
                switch (e.T)
                {
                    case "rug": Rug(ctx, e); break;
                    case "dining": Dining(ctx, e); break;
                    case "planter": Planter(ctx, e); break;
                    case "pot": Pot(ctx, e); break;
                    case "rtable": RoundTable(ctx, e); break;
                    case "chair": Chair(ctx, ctx.c(e.X), ctx.c(e.Y), Math.Atan2(ctx.c(e.X) - ctx.c(e.Fx), ctx.c(e.Y) - ctx.c(e.Fy)), e.Small); break;
                    case "coffee": Coffee(ctx, e); break;
                }
            }
        }

        static void Rug(FlatContext ctx, Extra e)
        {
            double x0 = ctx.c(e.X0), z0 = ctx.c(e.Y0), x1 = ctx.c(e.X1), z1 = ctx.c(e.Y1), cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
            string m = RugMat.TryGetValue(e.C ?? "", out var k) ? k : "rugGrey";
            var g = ctx.AddAt(cx, cz, "Furniture", new Node("Rug").At(cx, 0, cz).NoShadows());
            FlatContext.B(g, x1 - x0, .04, z1 - z0, 0, .05, 0, m, .05);
            FlatContext.B(g, x1 - x0 - .8, .045, z1 - z0 - .8, 0, .022, 0, m + "Border", .05);
            FlatContext.B(g, x1 - x0 - 1.1, .05, z1 - z0 - 1.1, 0, .024, 0, m, .05);
        }

        static void Dining(FlatContext ctx, Extra e)
        {
            double x0 = ctx.c(e.X0), z0 = ctx.c(e.Y0), x1 = ctx.c(e.X1), z1 = ctx.c(e.Y1), cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
            double L = e.H ? x1 - x0 : z1 - z0, Wd = e.H ? z1 - z0 : x1 - x0;
            var g = ctx.AddAt(cx, cz, "Furniture", new Node("Dining"));
            FlatContext.B(g, x1 - x0, .18, z1 - z0, cx, 2.45, cz, "wood", .05);
            foreach (var (a, b) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
                FlatContext.B(g, .25, 2.36, .25, cx + a * ((x1 - x0) / 2 - .4), 1.18, cz + b * ((z1 - z0) / 2 - .4), "wood", .05);
            FlatContext.B(g, e.H ? L * .55 : .9, .03, e.H ? .9 : L * .55, cx, 2.555, cz, "fabric", .01, false);
            int n = L > 5.5 ? 3 : 2;
            for (int i = 0; i < n; i++)
            {
                double t = (i + .5) / n - .5;
                foreach (int sd in new[] { -1, 1 })
                {
                    double px = e.H ? cx + t * L * .92 : cx + sd * (Wd / 2 + .55), pz = e.H ? cz + sd * (Wd / 2 + .55) : cz + t * L * .92;
                    DiningChair(g, px, pz, e.H ? (sd > 0 ? 0 : Math.PI) : (sd > 0 ? -Math.PI / 2 : Math.PI / 2), 1.7, 2.35);
                }
            }
            if (L > 5.5)
                foreach (int sd in new[] { -1, 1 })
                {
                    double px = e.H ? cx + sd * (L / 2 + .55) : cx, pz = e.H ? cz : cz + sd * (L / 2 + .55);
                    DiningChair(g, px, pz, e.H ? (sd > 0 ? Math.PI / 2 : -Math.PI / 2) : (sd > 0 ? 0 : Math.PI), 1.9, 2.45);
                }
            // vase and pendant lights
            FlatContext.Cyl(g, .18, .13, .6, cx, 2.85, cz, "terracotta");
            ctx.Shrub(g, cx, cz, 2.9, .35);
            int pn = L > 5.5 ? 3 : 2; string room = ctx.RoomAtFeet(cx, cz)?.Name;
            for (int i = 0; i < pn; i++)
            {
                double t = (i + .5) / pn - .5, px = e.H ? cx + t * L * .7 : cx, pz = e.H ? cz : cz + t * L * .7;
                FlatContext.Cyl(g, .02, .02, 2.6, px, ctx.CEIL - 1.3, pz, "metal", 6).NoShadows();
                FlatContext.M(g, Prims.Cylinder(0, .55, .6, 24, true), "metal", px, ctx.CEIL - 2.75, pz).NoShadows();
                FlatContext.M(g, Prims.Sphere(.2, 12, 8), "glowWarm", px, ctx.CEIL - 2.95, pz).NoShadows();
                ctx.Light(LightKind.Pendant, room, new V3(px, ctx.CEIL - 3.0, pz), 0xffd9a0, 8);
            }
        }

        static void DiningChair(Node g, double px, double pz, double rot, double backH, double backY)
        {
            var ch = g.Add(new Node("DiningChair").At(px, 0, pz).RotY(rot));
            FlatContext.B(ch, 1.5, .3, 1.5, 0, 1.45, 0, "fabric", .05);
            foreach (var (a, c) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) }) FlatContext.B(ch, .12, 1.3, .12, a * .62, .65, c * .62, "wood", .05);
            FlatContext.B(ch, 1.5, backH, .18, 0, backY, .66, "fabric", .05);
        }

        static void Planter(FlatContext ctx, Extra e)
        {
            double x0 = ctx.c(e.X0), z0 = ctx.c(e.Y0), x1 = ctx.c(e.X1), z1 = ctx.c(e.Y1), cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, w = x1 - x0, d = z1 - z0;
            var g = ctx.AddAt(cx, cz, "Furniture", new Node("Planter"));
            FlatContext.B(g, w, 1.5, d, cx, .75, cz, "concrete", .05);
            FlatContext.B(g, w - .2, .05, d - .2, cx, 1.5, cz, "soil", .02, false);
            int n = Math.Max(2, (int)Math.Round(Math.Max(w, d) / 1.1));
            for (int i = 0; i < n; i++)
            {
                double t = (i + .5) / n - .5, px = w > d ? cx + t * w : cx, pz = w > d ? cz : cz + t * d;
                ctx.Shrub(g, px, pz, 1.45, .5);
                if (i % 2 == 0) ctx.Flowers(g, px, pz, 2.0, .35);
            }
            g.Tag = "Plant";
        }

        static void Pot(FlatContext ctx, Extra e)
        {
            double x = ctx.c(e.X), z = ctx.c(e.Y), r = ctx.c(e.R);
            var g = ctx.AddAt(x, z, "Furniture", new Node("Pot"));
            if (e.Tall)
            {
                FlatContext.Cyl(g, r * .9, r * .7, 1.6, x, .8, z, "concrete");
                for (int k = 0; k < 3; k++)
                {
                    var st = FlatContext.Cyl(g, .03, .04, 3.2, x + ctx.RR(-.15, .15), 3.0, z + ctx.RR(-.15, .15), "woodLight", 6);
                    double rz = ctx.RR(-.15, .15), rx = ctx.RR(-.15, .15); st.Rot = Q4.Euler(rx, 0, rz);
                }
                g.Add(Node.Of(ctx.LeafCluster(x, 2.4, z, .85, 70, .2, 3.2), "leafCard"));
            }
            else
            {
                FlatContext.Cyl(g, r, r * .75, 1.4, x, .7, z, "terracotta");
                FlatContext.Cyl(g, r * .95, r * .95, .05, x, 1.38, z, "soil").NoShadows();
                ctx.Shrub(g, x, z, 1.35, r * .9);
                ctx.Flowers(g, x, z, 2.2, r * .6);
            }
            g.Tag = "Plant";
        }

        static void RoundTable(FlatContext ctx, Extra e)
        {
            double x = ctx.c(e.X), z = ctx.c(e.Y), r = ctx.c(e.R), h = r > 1 ? 1.5 : 2.3;
            var g = ctx.AddAt(x, z, "Furniture", new Node("SideTable"));
            FlatContext.Cyl(g, r, r, .12, x, h, z, r > 1 ? "marbleTable" : "woodLight", 28);
            FlatContext.Cyl(g, .1, .1, h, x, h / 2, z, "metal", 8);
            FlatContext.Cyl(g, r * .55, r * .6, .08, x, .04, z, "metal", 20);
            FlatContext.Cyl(g, .12, .1, .35, x, h + .24, z, "terracotta", 10);
            ctx.Shrub(g, x, z, h + .3, .22);
        }

        /// <summary>chair(): wicker lounge chair or small cafe chair, facing its table.</summary>
        public static void Chair(FlatContext ctx, double x, double z, double face, bool small)
        {
            double w = small ? 1.5 : 2.3, d = small ? 1.5 : 2.2, sh = small ? 1.5 : 1.1;
            var g = ctx.AddAt(x, z, "Furniture", new Node(small ? "CafeChair" : "LoungeChair").At(x, 0, z).RotY(face));
            string m = small ? "metal" : "wicker";
            if (small)
            {
                FlatContext.B(g, w, .12, d, 0, sh, 0, "woodLight", .05);
                foreach (var (a, c) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) }) FlatContext.B(g, .08, sh, .08, a * (w / 2 - .1), sh / 2, c * (d / 2 - .1), m, .02);
                FlatContext.B(g, w, 1.2, .1, 0, sh + .65, d / 2 - .05, "woodLight", .03);
            }
            else
            {
                FlatContext.B(g, w, sh, d, 0, sh / 2, 0, m, .05);
                FlatContext.B(g, w - .4, .35, d - .5, 0, sh + .17, -.15, "cushionWhite", .1);
                FlatContext.B(g, w, 1.6, .35, 0, sh + .6, d / 2 - .17, m, .05);
                FlatContext.B(g, .3, .7, d, -w / 2 + .15, sh + .35, 0, m, .05);
                FlatContext.B(g, .3, .7, d, w / 2 - .15, sh + .35, 0, m, .05);
            }
        }

        static void Coffee(FlatContext ctx, Extra e)
        {
            double x0 = ctx.c(e.X0), z0 = ctx.c(e.Y0), x1 = ctx.c(e.X1), z1 = ctx.c(e.Y1), cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
            var g = ctx.AddAt(cx, cz, "Furniture", new Node("CoffeeTable"));
            FlatContext.B(g, x1 - x0, .12, z1 - z0, cx, 1.35, cz, "marbleTable", .05);
            FlatContext.B(g, x1 - x0 - .5, .9, z1 - z0 - .5, cx, .85, cz, "wood", .05);
            FlatContext.B(g, x1 - x0 - .3, .1, z1 - z0 - .3, cx, .35, cz, "wood", .05);
            FlatContext.Cyl(g, .2, .16, .5, cx, 1.66, cz, "terracotta");
            ctx.Shrub(g, cx, cz, 1.8, .25);
            bool wide = (x1 - x0) > (z1 - z0);
            FlatContext.B(g, .9, .12, .7, cx + (wide ? .9 : 0), 1.47, cz + (wide ? 0 : .9), "fabric", .03);
        }

        // ------------------------------------------------------------------ beds with headboard, side tables and lamps
        static void Beds(FlatContext ctx)
        {
            foreach (var b in ctx.F.Beds)
            {
                var rm = ctx.F.RoomNamed(b.Room);
                uint ac = ctx.RoomColour(rm, true), acL = Lerp(ac, 0xffffff, .55), hbC = Scale(ac, .9);
                bool ns = b.Head == "N" || b.Head == "S";
                double w = Math.Min(ns ? ctx.c(b.R.x1 - b.R.x0) : ctx.c(b.R.y1 - b.R.y0), b.Small ? 3.8 : 6.3);
                double l = Math.Min(ns ? ctx.c(b.R.y1 - b.R.y0) : ctx.c(b.R.x1 - b.R.x0), 7);
                double hb = b.Small ? 3.4 : 4.6;
                string duvet = MaterialCatalog.Tint("fabric", acL), throwM = MaterialCatalog.Tint("fabric", ac), head = MaterialCatalog.Groove(hbC);

                int hx = b.Head == "W" ? -1 : b.Head == "E" ? 1 : 0, hz = b.Head == "N" ? -1 : b.Head == "S" ? 1 : 0;
                double L0 = ns ? ctx.c(b.R.y1 - b.R.y0) : ctx.c(b.R.x1 - b.R.x0), sh = (L0 - l) / 2;
                double gx = ctx.c((b.R.x0 + b.R.x1) / 2.0) + hx * sh, gz = ctx.c((b.R.y0 + b.R.y1) / 2.0) + hz * sh;
                double rot = b.Head == "S" ? Math.PI : b.Head == "W" ? Math.PI / 2 : b.Head == "E" ? -Math.PI / 2 : 0;
                var g = ctx.Root.Add(new Node("Bed").At(gx, 0, gz).RotY(rot).InGroup(FlatContext.RoomGroup(rm, "Furniture")));
                const double R = .14;
                FlatContext.B(g, w, 1.0, l - .35, 0, .5, .17, "bedFrame", R);
                FlatContext.B(g, w - .25, .75, l - .6, 0, 1.37, .2, "mattress", R);
                FlatContext.B(g, w - .1, .14, (l - .6) * .68, 0, 1.8, .2 + (l - .6) * .16, duvet, R);
                FlatContext.B(g, w - .1, .7, .1, 0, 1.5, l / 2 - .05, duvet, R);
                FlatContext.B(g, .08, .7, (l - .6) * .68, -w / 2 + .02, 1.5, .2 + (l - .6) * .16, duvet, R);
                FlatContext.B(g, .08, .7, (l - .6) * .68, w / 2 - .02, 1.5, .2 + (l - .6) * .16, duvet, R);
                FlatContext.B(g, w + .05, .17, 1.2, 0, 1.86, l / 2 - 1.0, throwM, R);
                int np = b.Small ? 1 : 2;
                for (int i = 0; i < np; i++)
                {
                    double px = np == 1 ? 0 : (i == 1 ? 1 : -1) * w / 4;
                    FlatContext.B(g, w / np - .35, .45, 1.2, px, 1.95, -l / 2 + 1.05, "pillow", R).Rot = Q4.Euler(-.25, 0, 0);
                }
                if (!b.Small)
                    foreach (int sx in new[] { -1, 0, 1 })
                        FlatContext.B(g, 1.1, .85, .25, sx * 1.2, 2.15, -l / 2 + 1.75, sx != 0 ? throwM : duvet, R).Rot = Q4.Euler(-.2, 0, 0);
                FlatContext.B(g, w + .5, hb, .35, 0, hb / 2, -l / 2, head, R);
                FlatContext.B(g, w + .7, .12, .45, 0, hb + .06, -l / 2, "bedFrame", R);
                if (!b.Small)
                    foreach (int sd in new[] { -1, 1 })
                    {
                        double x = sd * (w / 2 + 1.15);
                        FlatContext.B(g, 1.6, 1.75, 1.5, x, .875, -l / 2 + .85, "bedSide", R);
                        FlatContext.B(g, 1.4, .04, .02, x, 1.2, -l / 2 + 1.61, "brass", .005, false);
                        FlatContext.Cyl(g, .18, .25, .9, x + .2, 2.2, -l / 2 + .7, "brass", 16);
                        FlatContext.Cyl(g, .42, .55, .7, x + .2, 2.95, -l / 2 + .7, "lampShade", 20);
                        // lamp position in flat space (rotate the local offset by the bed's yaw)
                        var lp = Q4.Yaw(rot).Rotate(new V3(x + .2, 2.95, -l / 2 + .7)) + new V3(gx, 0, gz);
                        ctx.Light(LightKind.Lamp, b.Room, lp, 0xffd8a0, 7);
                    }
            }
        }

        static uint Lerp(uint a, uint b, double t)
        {
            int ar = (int)(a >> 16) & 255, ag = (int)(a >> 8) & 255, ab = (int)a & 255, br = (int)(b >> 16) & 255, bg = (int)(b >> 8) & 255, bb = (int)b & 255;
            return (uint)((int)(ar + (br - ar) * t) << 16 | (int)(ag + (bg - ag) * t) << 8 | (int)(ab + (bb - ab) * t));
        }

        static uint Scale(uint a, double k) =>
            (uint)(Math.Min(255, (int)(((a >> 16) & 255) * k)) << 16 | Math.Min(255, (int)(((a >> 8) & 255) * k)) << 8 | Math.Min(255, (int)((a & 255) * k)));
    }
}
