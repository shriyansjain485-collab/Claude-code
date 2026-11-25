// The shared world frame for the tower and campus ("tower frame", build space feet):
// X/Z = Block H layout coordinates from flats.json bldg.pos (feet), Y = 0 at finished ground level.
// A flat on floor k sits at (pos.x, k*FH + plinth, pos.z). siteXform() from index.html is re-expressed in this frame.
using System;
using System.Collections.Generic;
using PiyaElite.Core.Data;
using PiyaElite.Core.Geometry;
using PiyaElite.Core.Math3;

namespace PiyaElite.Core.Build
{
    public sealed class SiteFrame
    {
        public readonly List<Flat> Flats;
        public readonly SiteData Site;
        public readonly BuildConfig Cfg;
        public readonly BuildingLayout Even, Odd;
        public double MinX = double.MaxValue, MaxX = double.MinValue, MinZ = double.MaxValue, MaxZ = double.MinValue;   // tower footprint
        public readonly List<V2> Boundary = new List<V2>();   // site boundary in the tower frame (x, z)
        public V2 SiteCentre;
        readonly double cxB, czB;

        public SiteFrame(List<Flat> flats, SiteData site, BuildConfig cfg)
        {
            Flats = flats; Site = site; Cfg = cfg;
            Even = flats[0].Even; Odd = flats[0].Odd;
            foreach (var lay in new[] { Even, Odd })
                foreach (var kv in lay.Pos)
                {
                    var g = ByName(kv.Key); if (g == null) continue;
                    MinX = Math.Min(MinX, kv.Value[0]); MaxX = Math.Max(MaxX, kv.Value[0] + g.W / (double)g.Cpf);
                    MinZ = Math.Min(MinZ, kv.Value[1]); MaxZ = Math.Max(MaxZ, kv.Value[1] + g.H / (double)g.Cpf);
                }
            cxB = (MinX + MaxX) / 2; czB = (MinZ + MaxZ) / 2;
            foreach (var p in site.Boundary) Boundary.Add(ToFrame(p));
            SiteCentre = EarClip.Centroid(Boundary);
        }

        public Flat ByName(string n) => Flats.Find(f => f.Name == n);
        public BuildingLayout Layout(string parity) => parity == "odd" ? Odd : Even;
        public double GroundY => 0;
        public double FloorY(int floor) => floor * Cfg.FloorToFloorFt + Cfg.PlinthFt;

        /// <summary>Flat origin (grid 0,0 at finished floor) for a flat on a given floor, in the tower frame.</summary>
        public V3 FlatOrigin(Flat f, int floor)
        {
            var p = Layout(f.Parity).Pos.TryGetValue(f.Name, out var v) ? v : f.Place;
            return new V3(p[0], FloorY(floor), p[1]);
        }

        /// <summary>siteXform().toW: site plan (E, S) -> tower frame (x, z). Block H's outline centre maps onto the tower footprint centre.</summary>
        public V2 ToFrame(V2 site)
        {
            var H = Site.Block("H"); double F = Cfg.SiteScaleFeetPerUnit;
            return new V2(cxB - (site.y - H.Cy) * F, czB + (site.x - H.Cx) * F);
        }

        public List<V2> ToFrame(IList<V2> pts) { var l = new List<V2>(); foreach (var p in pts) l.Add(ToFrame(p)); return l; }

        /// <summary>Inside the site boundary enlarged by 18% about its centroid (used to keep landscape trees off the campus).</summary>
        public bool InSiteEnlarged(double x, double z)
        {
            var big = new List<V2>();
            foreach (var q in Boundary) big.Add(new V2(SiteCentre.x + (q.x - SiteCentre.x) * 1.18, SiteCentre.y + (q.y - SiteCentre.y) * 1.18));
            return EarClip.Contains(big, x, z);
        }

        /// <summary>Principal axis angle of a polygon (as used for block orientation in index.html).</summary>
        public static double Axis(IList<V2> pts, out V2 centre)
        {
            centre = EarClip.Centroid(pts); double sxx = 0, szz = 0, sxz = 0;
            foreach (var q in pts) { double dx = q.x - centre.x, dz = q.y - centre.y; sxx += dx * dx; szz += dz * dz; sxz += dx * dz; }
            return .5 * Math.Atan2(2 * sxz, sxx - szz);
        }
    }
}
