using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PiyaElite.Core.Build;
using PiyaElite.Core.Data;
using PiyaElite.Core.Geometry;
using PiyaElite.Core.Math3;
using PiyaElite.Core.Validation;
using PiyaElite.EditorTools;
using UnityEditor;
using UnityEngine;

namespace PiyaElite.Tests
{
    /// <summary>Window > General > Test Runner > EditMode > Run All.</summary>
    public class Phase1Tests
    {
        static List<Flat> flats;
        static List<Flat> Flats => flats ??= FlatDataParser.Parse(File.ReadAllText(ProjectPaths.FlatsJson));

        [Test]
        public void RidPairs_DecodeLikeIndexHtml()
        {
            var g = Rle.DecodePairs(new[] { 0, 3, 5, 2, 1, 1 }, 6);
            CollectionAssert.AreEqual(new short[] { 0, 0, 0, 5, 5, 1 }, g);
        }

        [Test]
        public void WalkRuns_AlternateStartingWithZero()
        {
            var g = Rle.DecodeAlternating(new[] { 2, 3, 1 }, 6);
            CollectionAssert.AreEqual(new byte[] { 0, 0, 1, 1, 1, 0 }, g);
        }

        [Test]
        public void AllSixFlats_ParseAndDecode()
        {
            Assert.AreEqual(6, Flats.Count);
            CollectionAssert.AreEquivalent(new[] { "A", "B", "C", "D", "A1", "B1" }, Flats.Select(f => f.Name));
            foreach (var f in Flats)
            {
                Assert.AreEqual(f.W * f.H, f.Rid.Length, f.Name);
                Assert.AreEqual(f.W * f.H, f.Walk.Length, f.Name);
                Assert.LessOrEqual(f.Rid.Max(), f.Rooms.Count, f.Name);
                Assert.Greater(f.Walk.Count(v => v == 1), 1000, f.Name);
            }
        }

        [Test]
        public void Mapping_IsNotMirrored()
        {
            var rep = new List<string>();
            bool ok = OrientationCheck.CheckMapping(Flats, rep);
            Assert.IsTrue(ok, string.Join("\n", rep.Where(l => l.StartsWith("FAIL"))));
        }

        [Test]
        public void OrientationCheck_RejectsAMirroredPlan()
        {
            var rep = new List<string>(); bool ok = true;
            foreach (var f in Flats)
            {
                double k = f.Cpf;
                ok &= OrientationCheck.CheckFlat(f, r => new V3(r.Cx / k * Units.FT, 0, r.Cy / k * Units.FT), new V3(0, 0, 0), new V3(f.W / k * Units.FT, 0, f.H / k * Units.FT), rep);
            }
            Assert.IsFalse(ok, "A plan mapped with z = +y (mirrored) must fail the check.");
        }

        [Test]
        public void Floors_FromFloorsNote()
        {
            CollectionAssert.AreEqual(new[] { 2, 4, 6, 8, 10, 12 }, FlatDataParser.FloorsFromNote("2nd–12th even floors", "even"));
            CollectionAssert.AreEqual(new[] { 1, 3, 5, 7, 9, 11 }, FlatDataParser.FloorsFromNote("1st–11th odd floors", "odd"));
            CollectionAssert.AreEqual(new[] { 2, 4, 6, 8, 10, 12 }, FlatDataParser.FloorsFromNote("2nd–12th floors", "even"));
        }

        [Test]
        public void FlatBuild_IsDeterministic()
        {
            var cfg = new BuildConfig();
            var a = Combiner.Combine(FlatBuilder.Build(Flats[0], cfg).Root);
            var b = Combiner.Combine(FlatBuilder.Build(Flats[0], cfg).Root);
            Assert.AreEqual(a.Triangles, b.Triangles);
            Assert.AreEqual(a.Batches.Count, b.Batches.Count);
            for (int i = 0; i < a.Batches.Count; i++)
            {
                a.Batches[i].Mesh.Bounds(out var amin, out var amax); b.Batches[i].Mesh.Bounds(out var bmin, out var bmax);
                Assert.AreEqual(amin.x, bmin.x, 1e-9); Assert.AreEqual(amax.z, bmax.z, 1e-9);
            }
        }

        [Test]
        public void GeneratedPrefabs_AreNotMirrored()
        {
            int checkedCount = 0;
            foreach (var f in Flats)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectPaths.FlatPrefab(f.Name));
                if (prefab == null) continue;
                var rep = FlatPipeline.Verify(f, prefab);
                Assert.IsFalse(rep.Any(l => l.StartsWith("FAIL")), string.Join("\n", rep));
                checkedCount++;
            }
            if (checkedCount == 0) Assert.Ignore("No flat prefabs yet: run Piya Elite > Build Flat first.");
        }
    }
}
