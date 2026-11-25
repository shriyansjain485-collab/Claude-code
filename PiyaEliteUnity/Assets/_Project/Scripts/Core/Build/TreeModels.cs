// Tree LOD meshes (build space, feet) at a reference size; instances are scaled per TreeSpec.
// Near trees: LOD0 overlapping alpha-tested leaf clusters around dark cores, LOD1 soft blobs, LOD2 one blob.
// Far trees: LOD0 one rounded canopy, LOD1 a 20-triangle blob.
using System;
using PiyaElite.Core.Geometry;
using PiyaElite.Core.Math3;

namespace PiyaElite.Core.Build
{
    public static class TreeModels
    {
        public const double RefRadius = 7, RefTrunk = 12;
        public static readonly string[] NearMats = { "treeLeaf", "treeCore", "trunk" };   // slot order
        public static readonly string[] FarMats = { "treeFar", "trunk" };

        /// <summary>Uniform scale and vertical scale for an instance of radius r and trunk height h.</summary>
        public static void InstanceScale(double r, double h, out double s, out double sy)
        {
            s = r / RefRadius;
            sy = (h + 1.6 * r) / (RefTrunk + 1.6 * RefRadius);
        }

        public static MeshData Near(int variant, int lod)
        {
            var R = new SeededRandom((uint)(99 + variant * 7919));
            var m = new MeshData();
            double r = RefRadius, hT = RefTrunk;
            // trunk (slot 2) with two short limbs on LOD0
            m.Append(Prims.Cylinder(.45, .75, hT + r * .4, lod == 0 ? 10 : 6, true), M4.TRS(new V3(0, (hT + r * .4) / 2, 0), Q4.Identity, V3.One), new[] { 2 });
            if (lod == 0)
                for (int i = 0; i < 2; i++)
                {
                    double a = i * Math.PI + R.Next();
                    m.Append(Prims.Cylinder(.18, .3, r * .9, 6, true), M4.TRS(new V3(Math.Cos(a) * r * .25, hT + r * .15, Math.Sin(a) * r * .25), Q4.FromUnitVectors(V3.Up, new V3(Math.Cos(a), 1.3, Math.Sin(a)).Normalized), V3.One), new[] { 2 });
                }
            // canopy clusters: one on top, four around
            var clusters = new (V3 p, double s)[5];
            clusters[0] = (new V3(0, hT + r * .85, 0), r * .75);
            for (int i = 0; i < 4; i++)
            {
                double a = i * 1.571 + R.Next() * .9;
                clusters[i + 1] = (new V3(Math.Cos(a) * r * .6, hT + r * (.3 + R.Next() * .3), Math.Sin(a) * r * .6), r * (.5 + R.Next() * .18));
            }
            if (lod == 2)
            {
                m.Append(Prims.Icosahedron(1, 1), M4.TRS(new V3(0, hT + r * .6, 0), Q4.Identity, new V3(r * 1.05, r * .95, r * 1.05)), new[] { 1 });
                return m;
            }
            foreach (var (p, s) in clusters)
            {
                var q = Q4.Euler((R.Next() - .5) * .6, R.Next() * 6.283, (R.Next() - .5) * .6);
                if (lod == 1) { m.Append(Prims.Icosahedron(1, 1), M4.TRS(p, q, new V3(s * 1.15, s * .95, s * 1.15)), new[] { 1 }); continue; }
                // dark core keeps the canopy dense; leaf cards give the silhouette
                m.Append(Prims.Icosahedron(.42, 1), M4.TRS(p, q, new V3(s * 1.2, s, s * 1.2)), new[] { 1 });
                for (int c = 0; c < 22; c++)
                {
                    double size = (.95 + R.Next() * .55) * s;
                    var cq = q * Q4.Euler((R.Next() - .5) * 2.6, R.Next() * 6.283, 0);
                    double a = R.Next() * 6.283, e = (R.Next() - .35) * 1.5, rr = (.3 + R.Next() * .45) * s;
                    var cp = p + new V3(Math.Cos(a) * Math.Cos(e) * rr * 1.2, Math.Sin(e) * rr * .75, Math.Sin(a) * Math.Cos(e) * rr * 1.2);
                    m.Append(Prims.Plane(size, size), M4.TRS(cp, cq, V3.One), new[] { 0 });
                }
            }
            return m;
        }

        public static MeshData Far(int lod)
        {
            var m = new MeshData();
            double r = RefRadius, hT = RefTrunk;
            m.Append(Prims.Cylinder(.5, .7, hT + r * .4, lod == 0 ? 6 : 4, true), M4.TRS(new V3(0, (hT + r * .4) / 2, 0), Q4.Identity, V3.One), new[] { 1 });
            m.Append(Prims.Icosahedron(1, lod == 0 ? 2 : 0), M4.TRS(new V3(0, hT + r * .55, 0), Q4.Identity, new V3(r, r * .85, r)), new[] { 0 });
            return m;
        }
    }
}
