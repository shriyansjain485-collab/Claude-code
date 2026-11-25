// Bathrooms (WC, vanity, shower, glass partition) and the smart kitchen (counters, uppers, hob, sink, fridge, tall unit, island).
using System;
using System.Collections.Generic;
using PiyaElite.Core.Data;
using PiyaElite.Core.Geometry;
using PiyaElite.Core.Math3;

namespace PiyaElite.Core.Build
{
    public static class WetAreaBuilder
    {
        public static void Build(FlatContext ctx)
        {
            foreach (var bt in ctx.F.Baths) foreach (var it in bt.Items) BathItem(ctx, it);
            foreach (var k in ctx.F.Kitchen) KitchenItem(ctx, k);
        }

        // ------------------------------------------------------------------ bathrooms
        static void BathItem(FlatContext ctx, BathItem it)
        {
            switch (it.T)
            {
                case "wc":
                {
                    var fp = ctx.Fpw(it.R, it.Wall); var g = ctx.Grp(fp.Cx, fp.Cz, it.Wall); double bz = -fp.D / 2;
                    FlatContext.B(g, Math.Min(fp.W, 1.9), 3.6, .45, 0, 1.8, bz + .22, "lacquerLight");
                    FlatContext.B(g, .7, .45, .03, 0, 3.2, bz + .46, "chrome");
                    FlatContext.Cyl(g, .62, .5, .9, 0, 1.25, bz + 1.25, "ceramic", 28).Scale = new V3(.85, 1, 1.25);
                    FlatContext.Cyl(g, .66, .66, .08, 0, 1.73, bz + 1.25, "ceramic", 28).Scale = new V3(.85, 1, 1.25);
                    FlatContext.B(g, 1.1, .9, .6, 0, 1.25, bz + .65, "ceramic");
                    break;
                }
                case "vanity":
                {
                    var fp = ctx.Fpw(it.R, it.Wall); var g = ctx.Grp(fp.Cx, fp.Cz, it.Wall); double bz = -fp.D / 2, w = fp.W, d = fp.D;
                    FlatContext.B(g, w, 1.3, d - .1, 0, 1.65, bz + (d - .1) / 2, "vanityWood");
                    FlatContext.B(g, w + .05, .12, d, 0, 2.36, bz + d / 2, "quartz");
                    FlatContext.Cyl(g, .55, .42, .42, 0, 2.63, bz + d * .55, "ceramic", 28).Scale = new V3(1.25, 1, 1);
                    FlatContext.Cyl(g, .05, .05, .9, 0, 2.85, bz + .25, "chrome", 10);
                    FlatContext.B(g, .06, .06, .5, 0, 3.28, bz + .48, "chrome");
                    // mirror cabinet with LED halo (replaces the flat mirror of the web version)
                    double mw = Math.Min(w, 3.2);
                    FlatContext.B(g, mw, 2.6, .45, 0, 4.9, bz + .23, "lacquerLight", .02);
                    FlatContext.B(g, mw - .1, 2.5, .03, 0, 4.9, bz + .47, "mirror", .01);
                    FlatContext.B(g, .02, 2.4, .02, 0, 4.9, bz + .49, "black", .005, false);
                    FlatContext.B(g, mw + .15, 2.75, .03, 0, 4.9, bz + .015, "led", .01, false);
                    FlatContext.B(g, .35, .04, .5, -w / 2 + .35, 2.45, bz + .4, "whiteStone");
                    var room = ctx.RoomAtFeet(fp.Cx, fp.Cz)?.Name;
                    ctx.Light(LightKind.Mirror, room, Q4.Yaw(FlatContext.RotFor(it.Wall)).Rotate(new V3(0, 4.9, bz + .6)) + new V3(fp.Cx, 0, fp.Cz), 0xfff1d6, 6);
                    break;
                }
                case "shower":
                {
                    double x0 = ctx.c(it.R.x0), z0 = ctx.c(it.R.y0), x1 = ctx.c(it.R.x1), z1 = ctx.c(it.R.y1);
                    bool ns = it.Wall == "N" || it.Wall == "S";
                    ctx.AddAt((x0 + x1) / 2, (z0 + z1) / 2, "Fixtures", Node.Of(Prims.Boxes(new[] { new Box(x0, 0, z0, x1, .04, z1) }), "stoneDark", "ShowerFloor"));
                    double cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, ww = ns ? x1 - x0 : z1 - z0, dd = ns ? z1 - z0 : x1 - x0;
                    var g = ctx.Grp(cx, cz, it.Wall); double bz = -dd / 2;
                    FlatContext.B(g, .08, .08, 1.3, 0, 7.3, bz + .65, "chrome", .02);
                    FlatContext.Cyl(g, .5, .5, .06, 0, 7.22, bz + 1.3, "chrome", 32);
                    FlatContext.B(g, .5, .5, .08, 0, 4.0, bz + .04, "chrome", .02);
                    FlatContext.Cyl(g, .1, .1, .18, 0, 4, bz + .15, "chrome", 12);
                    FlatContext.Cyl(g, .04, .04, 3.2, ww / 2 - .5, 4.6, bz + .05, "chrome", 8);
                    FlatContext.Cyl(g, .07, .05, .5, ww / 2 - .5, 6.0, bz + .15, "chrome", 10);
                    FlatContext.B(g, 1.6, 1.0, .12, -ww / 2 + 1.1, 4.6, bz + .06, "stoneDark");
                    FlatContext.B(g, 1.5, .05, .25, -ww / 2 + 1.1, 4.25, bz + .14, "whiteStone");
                    FlatContext.Cyl(g, .2, .2, .01, 0, .05, 0, "chrome", 16);
                    break;
                }
                case "glass":
                {
                    double at = ctx.c(it.At), a = ctx.c(it.A), b = ctx.c(it.B), L = b - a, gap = Math.Min(1.9, L * .4), g0 = a + .02, g1 = b - gap; const double H6 = 6.9;
                    bool ax = it.Axis == "x";
                    var pane = ax ? new Box(at - .03, .05, g0, at + .03, H6, g1) : new Box(g0, .05, at - .03, g1, H6, at + .03);
                    var fr = ax
                        ? new[] { new Box(at - .05, H6 - .06, g0, at + .05, H6, g1), new Box(at - .05, .04, g1 - .05, at + .05, H6, g1), new Box(at - .08, 0, g0, at + .08, .07, b) }
                        : new[] { new Box(g0, H6 - .06, at - .05, g1, H6, at + .05), new Box(g1 - .05, .04, at - .05, g1, H6, at + .05), new Box(g0, 0, at - .08, b, .07, at + .08) };
                    var c = pane.Center;
                    ctx.AddAt(c.x, c.z, "Fixtures", Node.Of(Prims.Boxes(new[] { pane }), "showerGlass", "ShowerGlass").ProbeLit().NoShadows());
                    ctx.AddAt(c.x, c.z, "Fixtures", Node.Of(Prims.Boxes(fr), "black", "ShowerFrame"));
                    break;
                }
            }
        }

        // ------------------------------------------------------------------ smart kitchen
        static double Edge(FlatContext ctx, string wall, int e) => wall == "N" ? ctx.c(e) : wall == "S" ? ctx.c(e + 1) : wall == "W" ? ctx.c(e) : ctx.c(e + 1);

        static void KitchenItem(FlatContext ctx, KitchenItem k)
        {
            var f = ctx.F; double CEIL = ctx.CEIL;
            if (k.T == "counters")
            {
                foreach (var sg in k.Segs)
                {
                    double a = ctx.c(sg.A), b = ctx.c(sg.B); int e = sg.E; const double D2 = 2.05;
                    bool ns = sg.Wall == "N" || sg.Wall == "S";
                    double edge = Edge(ctx, sg.Wall, e); int dir = sg.Wall == "N" || sg.Wall == "W" ? 1 : -1;
                    Box B(double p0, double p1, double y0, double y1, double d0, double d1)
                    {
                        double u0 = edge + dir * d0, u1 = edge + dir * d1, lo = Math.Min(u0, u1), hi = Math.Max(u0, u1);
                        return ns ? new Box(p0, y0, lo, p1, y1, hi) : new Box(lo, y0, p0, hi, y1, p1);
                    }
                    var cen = B(a, b, 0, 1, 0, 1).Center;
                    var g = ctx.AddAt(cen.x, cen.z, "Kitchen", new Node("Counter"));
                    g.Add(Node.Of(Prims.Boxes(new[] { B(a, b, .35, 2.75, 0, D2 - .05) }), "lacquer"));
                    g.Add(Node.Of(Prims.Boxes(new[] { B(a, b, 0, .35, 0, D2 - .25) }), "black"));
                    g.Add(Node.Of(Prims.Boxes(new[] { B(a, b, 2.75, 2.9, 0, D2 + .05) }), "quartz"));
                    g.Add(Node.Of(Prims.Boxes(new[] { B(a, b, 2.9, 4.8, 0, .04) }), "splash").NoShadows());
                    var hs = new List<Box>();
                    for (double t = a + 1; t < b - .5; t += 2) hs.Add(B(t - .6, t + .6, 2.45, 2.5, D2 - .05, D2));
                    if (hs.Count > 0) g.Add(Node.Of(Prims.Boxes(hs), "steel").NoShadows());
                    // uppers except over the window and the hob
                    KitchenItem hob = f.Kitchen.Find(q => q.T == "hob" && q.Wall == sg.Wall);
                    var segs = new List<(double p, double q)> { (a, b) };
                    void Cut(double lo, double hi)
                    {
                        var n = new List<(double, double)>();
                        foreach (var (p, q) in segs)
                        {
                            if (hi <= p || lo >= q) n.Add((p, q));
                            else { n.Add((p, Math.Max(p, lo))); n.Add((Math.Min(q, hi), q)); }
                        }
                        segs = n.FindAll(s => s.Item2 - s.Item1 > .9);
                    }
                    if (sg.Win != null && sg.Win.Length >= 2) Cut(ctx.c(sg.Win[0]) - .4, ctx.c(sg.Win[1]) + .4);
                    if (hob != null && Math.Abs(hob.E - e) < 4) Cut(ctx.c(hob.C) - 1.9, ctx.c(hob.C) + 1.9);
                    var ups = new List<Box>(); var leds = new List<Box>();
                    foreach (var (p, q) in segs) { ups.Add(B(p, q, 4.8, 7.4, 0, 1.15)); leds.Add(B(p + .05, q - .05, 4.76, 4.8, .2, 1.05)); }
                    if (ups.Count > 0)
                    {
                        g.Add(Node.Of(Prims.Boxes(ups), "upperCabinet"));
                        g.Add(Node.Of(Prims.Boxes(leds), "led").NoShadows());
                        var room = ctx.RoomAtFeet(cen.x, cen.z)?.Name;
                        foreach (var l in leds) ctx.Light(LightKind.UnderCabinet, room, l.Center, 0xfff1d6, 4, new V3(0, -1, 0), Math.Max(l.Size.x, l.Size.z));
                    }
                }
                return;
            }

            if (k.T == "hob" || k.T == "sink" || k.T == "fridge" || k.T == "tower")
            {
                double edge = Edge(ctx, k.Wall, k.E); int dir = k.Wall == "N" || k.Wall == "W" ? 1 : -1; bool ns = k.Wall == "N" || k.Wall == "S";
                double cxw = ns ? ctx.c(k.C) : edge + dir * 1.0, czw = ns ? edge + dir * 1.0 : ctx.c(k.C);
                var g = ctx.Grp(cxw, czw, k.Wall, "Kitchen");
                switch (k.T)
                {
                    case "hob":
                        FlatContext.B(g, 2.6, .04, 1.7, 0, 2.93, 0, "black");
                        foreach (var (x, z, r) in new[] { (-.6, -.35, .32), (.6, -.35, .28), (-.6, .4, .26), (.6, .4, .34) }) FlatContext.Cyl(g, r, r, .01, x, 2.955, z, "lacquer", 24);
                        FlatContext.B(g, .7, .01, .15, 0, 2.955, .75, "kitchenScreen");
                        FlatContext.B(g, 3.0, .5, 1.7, 0, 6.0, -.15, "steel");
                        FlatContext.B(g, 1.0, 2.3, .9, 0, 7.55, -.55, "steel");
                        FlatContext.B(g, 2.6, .03, 1.2, 0, 5.74, -.1, "led", .01, false);
                        break;
                    case "sink":
                        FlatContext.B(g, 2.4, .06, 1.5, 0, 2.92, 0, "steel");
                        FlatContext.B(g, 2.1, .04, 1.2, 0, 2.9, 0, "black", .01, false);
                        FlatContext.Cyl(g, .05, .05, 1.1, 0, 3.45, -.6, "steel", 10);
                        FlatContext.B(g, .06, .06, .6, 0, 3.98, -.32, "steel");
                        break;
                    case "fridge":
                        FlatContext.B(g, 3.0, 6.4, 2.3, 0, 3.2, .15, "steel");
                        FlatContext.B(g, .02, 5.2, .02, 0, 3.6, 1.31, "black", .005, false);
                        FlatContext.B(g, .08, 1.6, .08, -.2, 3.8, 1.34, "black");
                        FlatContext.B(g, .08, 1.6, .08, .2, 3.8, 1.34, "black");
                        FlatContext.B(g, .6, .9, .02, -.75, 4.6, 1.31, "kitchenScreen");
                        FlatContext.B(g, 3.0, .04, 2.3, 0, 1.6, .15, "black", .005, false);
                        break;
                    case "tower":
                        FlatContext.B(g, 2.5, 7.4, 2.0, 0, 3.7, 0, "lacquer");
                        FlatContext.B(g, 2.0, 1.6, .04, 0, 3.2, 1.01, "black");
                        FlatContext.B(g, 1.6, .12, .02, 0, 3.85, 1.03, "kitchenScreen");
                        FlatContext.B(g, 2.0, 1.15, .04, 0, 5.0, 1.01, "black");
                        FlatContext.B(g, .5, .1, .02, .6, 5.45, 1.03, "kitchenScreen");
                        break;
                }
                return;
            }

            if (k.T == "island")
            {
                double x0 = ctx.c(k.R.x0), z0 = ctx.c(k.R.y0), x1 = ctx.c(k.R.x1), z1 = ctx.c(k.R.y1), cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
                var g = ctx.AddAt(cx, cz, "Kitchen", new Node("Island"));
                g.Add(Node.Of(Prims.Boxes(new[] { new Box(x0 + .2, 0, z0 + .2, x1 - .2, 2.8, z1 - .2) }), "lacquer"));
                g.Add(Node.Of(Prims.Boxes(new[] { new Box(x0 - .1, 2.8, z0 - .4, x1 + .1, 2.95, z1 + .4) }), "quartz"));
                double L = k.H ? x1 - x0 : z1 - z0;
                for (int i = 0; i < 3; i++)
                {
                    double t = (i + .5) / 3 - .5, px = k.H ? cx + t * L * .8 : cx + ((x1 - x0) / 2 + .9), pz = k.H ? cz + ((z1 - z0) / 2 + .9) : cz + t * L * .8;
                    var s = g.Add(new Node("Stool").At(px, 0, pz));
                    FlatContext.Cyl(s, .5, .5, .12, 0, 2.5, 0, "vanityWood", 20);
                    FlatContext.Cyl(s, .04, .04, 2.4, 0, 1.25, 0, "black", 8);
                    FlatContext.Cyl(s, .35, .35, .03, 0, .02, 0, "black", 16);
                }
                var room = ctx.RoomAtFeet(cx, cz)?.Name;
                for (int i = 0; i < 2; i++)
                {
                    double t = (i + .5) / 2 - .5, px = k.H ? cx + t * L * .55 : cx, pz = k.H ? cz : cz + t * L * .55;
                    var p = g.Add(new Node("Pendant").At(px, 0, pz).NoShadows());
                    FlatContext.Cyl(p, .02, .02, 2.6, 0, CEIL - 1.3, 0, "black", 6);
                    FlatContext.Cyl(p, .45, .45, .6, 0, CEIL - 2.9, 0, "black", 20);
                    FlatContext.Cyl(p, .38, .38, .02, 0, CEIL - 3.21, 0, "led", 20);
                    ctx.Light(LightKind.Pendant, room, new V3(px, CEIL - 3.25, pz), 0xfff1d6, 8, new V3(0, -1, 0));
                }
            }
        }
    }
}
