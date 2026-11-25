// Builds one flat's interior and gathers everything later phases need (rooms, lights, path, stops, balconies, walk grid).
using System;
using System.Collections.Generic;
using PiyaElite.Core.Data;
using PiyaElite.Core.Geometry;
using PiyaElite.Core.Math3;

namespace PiyaElite.Core.Build
{
    public sealed class FlatBuildResult
    {
        public Flat Flat;
        public Node Root;                              // flat-local build space (feet): origin = grid (0,0) at finished floor level
        public List<LightSpec> Lights;
        public Dictionary<string, RoomInfo> Rooms;
        public List<V3> Path = new List<V3>();         // smoothed tour path, flat-local feet at floor level
        public List<int> Floors;                       // valid floors from floorsNote
        public int DefaultFloor;
    }

    public static class FlatBuilder
    {
        public static FlatBuildResult Build(Flat f, BuildConfig cfg)
        {
            Prims.ClearCache();
            var ctx = new FlatContext(f, cfg);
            ShellBuilder.Build(ctx);
            DoorBuilder.Build(ctx);
            FurnitureBuilder.Build(ctx);
            CeilingAndSoftBuilder.Build(ctx);
            WetAreaBuilder.Build(ctx);
            PujaAndPersonBuilder.Build(ctx);
            DetailBuilder.Build(ctx);

            var res = new FlatBuildResult
            {
                Flat = f, Root = ctx.Root, Lights = ctx.Lights, Rooms = ctx.Rooms,
                Floors = FlatDataParser.FloorsFromNote(f.FloorsNote, f.Parity),
                DefaultFloor = cfg.FloorFor(f.Parity)
            };
            res.Path = SmoothPath(f);
            return res;
        }

        /// <summary>Tour path from index.html: grid path -> feet, three passes of a 9-tap moving average that keeps points on walkable floor.</summary>
        public static List<V3> SmoothPath(Flat f)
        {
            var path = new List<V2>();
            foreach (var q in f.Path) path.Add(new V2(q[0] / (double)f.Cpf, q[1] / (double)f.Cpf));
            bool Free(double x, double z) => f.Walkable((int)Math.Floor(x * f.Cpf), (int)Math.Floor(z * f.Cpf));
            for (int pass = 0; pass < 3; pass++)
            {
                var src = new List<V2>(path);
                for (int i = 1; i < path.Count - 1; i++)
                {
                    double sx = 0, sz = 0; int n = 0;
                    for (int k = -4; k <= 4; k++) { var q = src[Math.Max(0, Math.Min(src.Count - 1, i + k))]; sx += q.x; sz += q.y; n++; }
                    double nx = sx / n, nz = sz / n;
                    if (Free(nx, nz)) path[i] = new V2(nx, nz);
                }
            }
            var o = new List<V3>();
            foreach (var p in path) o.Add(new V3(p.x, 0, p.y));
            return o;
        }
    }
}
