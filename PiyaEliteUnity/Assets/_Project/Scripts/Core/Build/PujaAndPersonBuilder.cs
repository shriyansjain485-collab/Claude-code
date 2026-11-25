// Puja unit with Bhagwan Ram, diyas and bell; the person relaxing on the main balcony with a cup of tea.
using System;
using System.Collections.Generic;
using PiyaElite.Core.Data;
using PiyaElite.Core.Geometry;
using PiyaElite.Core.Math3;

namespace PiyaElite.Core.Build
{
    public static class PujaAndPersonBuilder
    {
        public static void Build(FlatContext ctx)
        {
            if (ctx.F.Puja != null) Puja(ctx);
            Person(ctx);
        }

        static Node IB(Node parent, MeshData geo, string mat, double x, double y, double z) => parent.Add(Node.Of(geo, mat).At(x, y, z));

        // ------------------------------------------------------------------ puja unit
        static void Puja(FlatContext ctx)
        {
            var p = ctx.F.Puja; var fp = ctx.Fpw(p.R, p.Wall);
            var g = ctx.Grp(fp.Cx, fp.Cz, p.Wall, "Puja");
            g.Name = "Puja";
            double w = fp.W, d = fp.D, bz = -d / 2;
            FlatContext.B(g, w, 2.5, d, 0, 1.25, 0, "teak");
            FlatContext.B(g, w - .3, .04, .02, 0, 1.9, d / 2 + .01, "gold", .005, false);
            FlatContext.B(g, w - .3, .04, .02, 0, 1.1, d / 2 + .01, "gold", .005, false);
            FlatContext.B(g, w + .1, .15, d + .1, 0, 2.57, 0, "whiteStone");
            FlatContext.B(g, w - .2, 3.6, .1, 0, 4.45, bz + .06, "jaali");
            foreach (int sx in new[] { -1, 1 })
            {
                FlatContext.Cyl(g, .13, .15, 3.6, sx * (w / 2 - .2), 4.45, bz + d - .25, "teak", 16);
                FlatContext.Cyl(g, .18, .18, .12, sx * (w / 2 - .2), 6.2, bz + d - .25, "gold", 16);
                FlatContext.Cyl(g, .18, .18, .12, sx * (w / 2 - .2), 2.7, bz + d - .25, "gold", 16);
            }
            FlatContext.B(g, w, .25, d, 0, 6.4, 0, "teak");
            FlatContext.B(g, w + .15, .08, d + .15, 0, 6.55, 0, "gold");
            IB(g, Prims.Cylinder(0, w * .42, 1.4, 4), "teak", 0, 7.3, 0).Rot = Q4.Yaw(Math.PI / 4);
            FlatContext.Cyl(g, .12, .18, .3, 0, 8.1, 0, "gold", 16);
            IB(g, Prims.Sphere(.12, 12, 10), "gold", 0, 8.35, 0);
            FlatContext.Cyl(g, .01, .01, .5, 0, 8.6, 0, "gold", 4);
            IB(g, Prims.Cylinder(0, .12, .25, 3), "red", .08, 8.75, 0);
            // arch / toran
            IB(g, Prims.Torus(w * .38, .05, 8, 24, Math.PI), "gold", 0, 5.0, bz + d - .3);
            for (int i = 0; i < 9; i++) { double t = (i / 8.0 - .5) * w * .8; IB(g, Prims.Sphere(.07, 8, 6), "marigold", t, 6.15 - Math.Abs(t) * .15, bz + d - .25); }

            // Bhagwan Ram idol
            var I = g.Add(new Node("Idol").At(0, 2.65, bz + .75)); I.Scale = new V3(1.3, 1.3, 1.3);
            IB(I, Prims.Cylinder(.42, .48, .12, 24), "gold", 0, .06, 0);
            for (int k = 0; k < 10; k++)
            {
                double a = k / 10.0 * MathX.TAU;
                var pet = IB(I, Prims.Sphere(.13, 10, 8), "lotus", Math.Cos(a) * .3, .19, Math.Sin(a) * .3);
                pet.Scale = new V3(1, .5, 1.8); pet.Rot = Q4.Yaw(-a);
            }
            IB(I, Prims.Cylinder(.3, .3, .08, 20), "lotus", 0, .22, 0);
            IB(I, Prims.Cylinder(.13, .25, .85, 16), "pitambar", 0, .68, 0);
            IB(I, Prims.Cylinder(.08, .08, .08, 10), "idolSkin", -.07, .28, .08);
            IB(I, Prims.Cylinder(.08, .08, .08, 10), "idolSkin", .07, .28, .08);
            IB(I, Prims.Cylinder(.15, .13, .5, 16), "idolSkin", 0, 1.35, 0);
            IB(I, Prims.Torus(.15, .03, 8, 20), "gold", 0, 1.15, 0).Rot = Q4.Euler(Math.PI / 2, 0, 0);
            IB(I, Prims.Torus(.16, .035, 8, 24), "marigold", 0, 1.38, .06).Rot = Q4.Euler(1.25, 0, 0);
            IB(I, Prims.Sphere(.15, 20, 16), "idolSkin", 0, 1.78, 0);
            IB(I, Prims.Cylinder(.11, .15, .12, 16), "gold", 0, 1.95, 0);
            IB(I, Prims.Cylinder(0, .11, .32, 16), "gold", 0, 2.16, 0);
            IB(I, Prims.Sphere(.035, 8, 6), "red", 0, 1.98, .14);
            IB(I, Prims.Torus(.3, .035, 8, 32), "gold", 0, 1.85, -.12);
            IB(I, Prims.Circle(.29, 32), "halo", 0, 1.85, -.14);
            IB(I, Prims.Cylinder(.045, .04, .55, 10), "idolSkin", -.22, 1.32, .05).Rot = Q4.Euler(0, 0, .35);
            IB(I, Prims.Cylinder(.045, .04, .5, 10), "idolSkin", .21, 1.36, .1).Rot = Q4.Euler(-.4, 0, -.5);
            IB(I, Prims.Torus(.55, .022, 6, 32, Math.PI * .9), "bow", -.42, 1.15, .08).Rot = Q4.Euler(0, 0, Math.PI / 2 + .15);
            IB(I, Prims.Cylinder(.004, .004, 1.05, 4), "whiteStone", -.32, 1.15, .08);
            IB(I, Prims.Cylinder(.012, .012, .9, 6), "gold", .33, 1.25, .18).Rot = Q4.Euler(0, 0, -.1);
            IB(I, Prims.Cylinder(0, .03, .09, 6), "gold", .37, 1.73, .18);

            // diyas (flames flicker at runtime), kalash with marigolds, bell, thali
            string room = ctx.F.Puja.Room;
            foreach (int sx in new[] { -1, 1 })
            {
                double x = sx * (w / 2 - .55);
                FlatContext.Cyl(g, .13, .08, .08, x, 2.7, bz + d - .35, "clay", 12);
                var flame = IB(g, Prims.Cylinder(0, .04, .14, 8), "flame", x, 2.82, bz + d - .35);
                flame.Kind = NodeKind.Dynamic; flame.Tag = "Diya"; flame.Name = "DiyaFlame"; flame.CastShadows = false;
                FlatContext.Cyl(g, .12, .1, .25, x * .7, 2.78, bz + .5, "gold", 12);
                for (int k = 0; k < 5; k++) IB(g, Prims.Sphere(.06, 8, 6), "marigold", x * .7 + (ctx.R.Next() - .5) * .15, 2.95, bz + .5 + (ctx.R.Next() - .5) * .15);
                var wp = Q4.Yaw(FlatContext.RotFor(p.Wall)).Rotate(new V3(x, 2.9, bz + d - .35)) + new V3(fp.Cx, 0, fp.Cz);
                ctx.Light(LightKind.Diya, room, wp, 0xffb45a, 7);
            }
            FlatContext.Cyl(g, .01, .01, .6, w / 2 - .45, 5.9, bz + d - .5, "gold", 4);
            IB(g, Prims.Cylinder(0, .12, .2, 16, true), "gold", w / 2 - .45, 5.5, bz + d - .5);
            FlatContext.B(g, 1.2, .06, .7, 0, 2.66, bz + d - .45, "gold");
        }

        // ------------------------------------------------------------------ person on the main balcony with tea
        static void Person(FlatContext ctx)
        {
            var f = ctx.F;
            if (f.Balconies.Count == 0) return;
            var bal = f.Balconies[0];
            Extra best = null; double bd = double.MaxValue;
            foreach (var ch in f.Extras)
            {
                if (ch.T != "chair") continue;
                var rm = f.RoomAt((int)ch.X, (int)ch.Y);
                if (rm == null || !FlatContext.Is(rm.Name, "balcony") || FlatContext.Is(rm.Name, "dry")) continue;
                double d = (ch.Small ? 50 : 0) + MathX.Hypot(ch.X - bal.X, ch.Y - bal.Y) / ctx.K;
                if (d < bd) { bd = d; best = ch; }
            }
            var P = new Node("Person") { Kind = NodeKind.Dynamic, Tag = "Person" };
            Node pb(MeshData geo, string m, double x, double y, double z, double rx = 0, double ry = 0, double rz = 0)
            {
                var o = Node.Of(geo, m).At(x, y, z); o.Rot = Q4.Euler(rx, ry, rz); return P.Add(o);
            }
            MeshData CYL(double r1, double r2, double h) => Prims.Cylinder(r1, r2, h, 18);
            MeshData SPH(double r) => Prims.Sphere(r, 24, 18);
            void limb(V3 A, V3 B, double r1, double r2, string m)
            {
                double L = (B - A).Length;
                var o = Node.Of(CYL(r2, r1, L), m).At((A + B) * .5); o.Rot = Q4.FromUnitVectors(V3.Up, (B - A).Normalized); P.Add(o);
                pb(SPH(r1 * 1.02), m, A.x, A.y, A.z); pb(SPH(r2 * 1.02), m, B.x, B.y, B.z);
            }
            V3 v(double x, double y, double z) => new V3(x, y, z);

            if (best != null)
            {
                double sh = best.Small ? 1.62 : 1.5, hipY = sh + .32;
                pb(SPH(.5), "pant", 0, hipY, .32).Scale = v(1.05, .62, .8);
                limb(v(0, hipY + .15, .36), v(0, hipY + 1.55, .52), .43, .5, "kurta");
                pb(SPH(.5), "kurta", 0, hipY + 1.55, .52).Scale = v(1.22, .55, .72);
                limb(v(0, hipY + 1.75, .52), v(0, hipY + 2.02, .48), .13, .12, "skin");
                pb(SPH(.33), "skin", 0, hipY + 2.33, .44).Scale = v(.86, 1.08, .98);
                pb(Prims.Sphere(.35, 24, 16, 0, MathX.TAU, 0, Math.PI * .52), "hair", 0, hipY + 2.4, .49, -.32).Scale = v(.9, .95, 1.02);
                pb(SPH(.07), "skin", -.28, hipY + 2.33, .46); pb(SPH(.07), "skin", .28, hipY + 2.33, .46);
                foreach (double sx in new[] { -.27, .27 })
                {
                    limb(v(sx, hipY, .25), v(sx * 1.05, sh + .38, -1.15), .22, .18, "pant");
                    limb(v(sx * 1.05, sh + .38, -1.15), v(sx * 1.1, .22, -1.32), .17, .12, "pant");
                    pb(Prims.BevelBox(.32, .2, .75, .08), "shoe", sx * 1.1, .1, -1.5);
                }
                limb(v(-.62, hipY + 1.5, .5), v(-.72, hipY + .75, .25), .13, .11, "kurta"); limb(v(-.72, hipY + .75, .25), v(-.7, hipY + .62, -.45), .1, .08, "skin"); pb(SPH(.1), "skin", -.7, hipY + .6, -.55);
                limb(v(.62, hipY + 1.5, .5), v(.68, hipY + .78, .25), .13, .11, "kurta"); limb(v(.68, hipY + .78, .25), v(.3, hipY + 1.15, -.38), .1, .08, "skin"); pb(SPH(.1), "skin", .27, hipY + 1.18, -.45);
                pb(CYL(.12, .1, .26), "cup", .22, hipY + 1.32, -.5); pb(CYL(.11, .11, .015), "tea", .22, hipY + 1.45, -.5);
                double face = Math.Atan2(best.X - best.Fx, best.Y - best.Fy);
                P.At(ctx.c(best.X), 0, ctx.c(best.Y)).RotY(face);
                P.SetMeta("teaCup", $"{.22},{hipY + 1.47},{-.5}");     // local point for the steam effect
                ctx.AddAt(ctx.c(best.X), ctx.c(best.Y), "Furniture", P);
                // newspaper / book and teapot on the side table
                Extra tb = f.Extras.Find(e => e.T == "rtable" && MathX.Hypot(e.X - best.Fx, e.Y - best.Fy) < 2);
                if (tb != null)
                {
                    double r_ = ctx.c(tb.R), h = r_ > 1 ? 1.5 : 2.3;
                    ctx.AddAt(ctx.c(tb.X), ctx.c(tb.Y), "Furniture", Node.Of(Prims.Box(.8, .1, .6), "book").At(ctx.c(tb.X) + .3, h + .12, ctx.c(tb.Y)).RotY(.4));
                    ctx.AddAt(ctx.c(tb.X), ctx.c(tb.Y), "Furniture", Node.Of(CYL(.25, .3, .45), "cup").At(ctx.c(tb.X) - .35, h + .28, ctx.c(tb.Y) + .1));
                }
            }
            else
            {
                // standing at the railing looking at the hills
                pb(CYL(.2, .17, 2.9), "pant", -.25, 1.5, 0); pb(CYL(.2, .17, 2.9), "pant", .25, 1.5, 0);
                pb(CYL(.42, .48, 2.1), "kurta", 0, 3.95, 0); pb(SPH(.46), "kurta", 0, 4.95, 0); pb(CYL(.13, .15, .25), "skin", 0, 5.2, 0);
                pb(SPH(.36), "skin", 0, 5.55, 0).Scale = v(.9, 1.1, .95); pb(Prims.Sphere(.38, 16, 12, 0, MathX.TAU, 0, Math.PI * .55), "hair", 0, 5.62, .05, .2);
                pb(CYL(.12, .11, 1.9), "kurta", -.58, 4.1, 0, 0, 0, .08); pb(CYL(.12, .11, 1.1), "kurta", .58, 4.45, -.25, .6); pb(CYL(.1, .09, .9), "skin", .45, 4.35, -.75, 1.4, 0, .3);
                pb(CYL(.13, .1, .28), "cup", .3, 4.45, -1.15);
                var d = Dir(bal.Side);
                P.At(ctx.c(bal.X) + d.x * 2.2, 0, ctx.c(bal.Y) + d.y * 2.2).RotY(Math.Atan2(-d.x, -d.y));
                P.SetMeta("teaCup", $"{.3},{4.6},{-1.15}");
                ctx.AddAt(P.Pos.x, P.Pos.z, "Furniture", P);
            }
        }

        /// <summary>Plan direction of a side letter: N = up the drawing (-y), S = down, W = left, E = right.</summary>
        public static V2 Dir(string side) => side == "N" ? new V2(0, -1) : side == "S" ? new V2(0, 1) : side == "W" ? new V2(-1, 0) : new V2(1, 0);
    }
}
