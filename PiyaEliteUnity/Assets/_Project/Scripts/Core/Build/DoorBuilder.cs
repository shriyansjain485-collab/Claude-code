// Laminated ply doors with teak frames, brass lever handles and lintels, open 78 degrees towards the drawn swing.
using System;
using System.Collections.Generic;
using PiyaElite.Core.Data;
using PiyaElite.Core.Geometry;
using PiyaElite.Core.Math3;

namespace PiyaElite.Core.Build
{
    public static class DoorBuilder
    {
        public static void Build(FlatContext ctx)
        {
            var f = ctx.F; var cfg = ctx.Cfg;
            var doors = new List<Door>(f.Doors);
            if (f.Entry != null)
            {
                var e = f.Entry; double half = e.W * ctx.K / 2;
                doors.Add(new Door { Hx = e.X - half, Hy = e.Y, Cx = e.X + half, Cy = e.Y, Ox = e.X - half, Oy = e.Y - e.Dz * e.W * ctx.K, Main = true });
            }
            foreach (var d in doors)
            {
                V2 h = new V2(ctx.c(d.Hx), ctx.c(d.Hy)), C = new V2(ctx.c(d.Cx), ctx.c(d.Cy)), O = new V2(ctx.c(d.Ox), ctx.c(d.Oy));
                double w = (C - h).Length;
                if (w < 1.4 || w > 4.8) continue;
                var u = (C - h) * (1 / w); var o = O - h; double ol = o.Length; if (ol < 1e-9) ol = 1; var v = o * (1 / ol);
                double mx = (h.x + C.x) / 2, mz = (h.y + C.y) / 2;
                bool main = d.Main;
                double DH = main ? cfg.MainDoorHeightFt : cfg.DoorHeightFt, T = main ? .18 : .13, CEIL = ctx.CEIL;
                var roomAt = ctx.RoomAtFeet(mx + v.x * 1.2, mz + v.y * 1.2) ?? ctx.RoomAtFeet(mx - v.x * 1.2, mz - v.y * 1.2);
                string group = FlatContext.RoomGroup(roomAt, "Doors");

                // frame (chaukhat): two jambs + head, lintel to the ceiling
                double ang = Math.Atan2(u.y, u.x);
                var G = ctx.Root.Add(new Node("DoorFrame").At(mx, 0, mz).RotY(-ang).InGroup(group));
                FlatContext.B(G, .28, DH + .25, .5, -w / 2 - .1, (DH + .25) / 2, 0, "doorFrame", .02);
                FlatContext.B(G, .28, DH + .25, .5, w / 2 + .1, (DH + .25) / 2, 0, "doorFrame", .02);
                FlatContext.B(G, w + .5, .25, .5, 0, DH + .12, 0, "doorFrame", .02);
                FlatContext.B(G, w + .5, CEIL - DH - .25, .42, 0, (CEIL + DH + .25) / 2, 0, "wall", .02);

                // leaf, open towards the drawn swing
                double a = cfg.DoorOpenDeg * Math.PI / 180;
                var dir = new V2(Math.Cos(a) * u.x + Math.Sin(a) * v.x, Math.Cos(a) * u.y + Math.Sin(a) * v.y);
                var L = ctx.Root.Add(new Node(main ? "MainDoorLeaf" : "DoorLeaf").At(h.x + dir.x * .02, 0, h.y + dir.y * .02).RotY(-Math.Atan2(dir.y, dir.x)).InGroup(group));
                L.Tag = "DoorLeaf";
                double lw = w - .12;
                FlatContext.B(L, lw, DH - .05, T, lw / 2 + .06, (DH - .05) / 2 + .02, 0, main ? "laminateDark" : "laminateLight", .015);
                FlatContext.B(L, lw - .5, .02, T + .01, lw / 2 + .06, DH * .72, 0, "brass", .005);
                if (main)
                {
                    FlatContext.B(L, .05, DH - 1.2, T + .01, lw * .3, DH / 2, 0, "brass", .005);
                    FlatContext.B(L, .05, DH - 1.2, T + .01, lw * .36, DH / 2, 0, "brass", .005);
                }
                foreach (int sd in new[] { -1, 1 })
                {
                    FlatContext.B(L, .08, .08, .18, lw - .25, 3.4, sd * (T / 2 + .09), "brass", .01);
                    FlatContext.B(L, .55, .07, .07, lw - .48, 3.4, sd * (T / 2 + .17), "brass", .01);
                    FlatContext.B(L, .12, .5, .03, lw - .25, 3.4, sd * (T / 2 + .015), "brass", .01);
                }
            }
        }
    }
}
