using System.Collections.Generic;
using System.IO;
using PiyaElite.Core.Build;
using PiyaElite.Core.Data;
using PiyaElite.Core.Geometry;
using PiyaElite.Core.Math3;
using PiyaElite.Core.Validation;
using PiyaElite.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PiyaElite.EditorTools
{
    /// <summary>flats.json -> one flat's interior prefab, runtime data asset and scene, followed by the orientation check.</summary>
    public static class FlatPipeline
    {
        public static List<Flat> LoadFlats() => FlatDataParser.Parse(File.ReadAllText(ProjectPaths.FlatsJson));
        public static SiteData LoadSite() => SiteData.Parse(File.ReadAllText(ProjectPaths.SiteJson));

        public static BuildSettings Settings()
        {
            var s = AssetDatabase.LoadAssetAtPath<BuildSettings>(ProjectPaths.BuildSettingsAsset);
            if (s != null) return s;
            s = ScriptableObject.CreateInstance<BuildSettings>();
            ProjectPaths.Ensure(ProjectPaths.Data);
            AssetDatabase.CreateAsset(s, ProjectPaths.BuildSettingsAsset);
            return s;
        }

        /// <summary>Builds the interior of <paramref name="flatName"/>; returns the orientation report.</summary>
        public static List<string> Build(string flatName, int floor, bool saveScene)
        {
            var report = new List<string>();
            var settings = Settings(); var cfg = settings.ToConfig();
            var flats = LoadFlats(); var flat = flats.Find(f => f.Name == flatName);
            if (flat == null) { report.Add($"FAIL flat '{flatName}' not found in flats.json"); return report; }
            var sf = new SiteFrame(flats, LoadSite(), cfg);
            if (floor <= 0) floor = cfg.FloorFor(flat.Parity);

            EditorUtility.DisplayProgressBar("Piya Elite", $"Building Flat {flatName}…", .1f);
            try
            {
                MaterialLibrary.ClearCache();
                var result = FlatBuilder.Build(flat, cfg);
                var combined = Combiner.Combine(result.Root);

                var root = new GameObject($"Flat_{flatName}");
                var interior = root.AddComponent<FlatInterior>();
                var hider = root.AddComponent<ShellHider>();
                hider.flatName = flatName; hider.floor = floor;

                EditorUtility.DisplayProgressBar("Piya Elite", $"Flat {flatName}: meshes and lightmap UVs…", .3f);
                var sink = new MeshAssetSink($"{ProjectPaths.GeneratedMeshes}/Flat_{flatName}_Meshes.asset");
                MeshWriter.Emit(combined, root.transform, sink, true);

                // room markers on Rooms/<key>
                foreach (var kv in result.Rooms)
                {
                    var info = kv.Value;
                    var t = MeshWriter.EnsurePath(root.transform, "Rooms/" + kv.Key);
                    var mk = t.gameObject.AddComponent<RoomMarker>();
                    mk.roomName = info.Name; mk.dimension = info.Dim;
                    mk.localBounds = UnityBounds(info.Bounds);
                    mk.balcony = info.IsBalcony; mk.wet = info.IsWet; mk.main = info.IsMain; mk.bedroom = info.IsBedroom;
                }

                // light anchors
                var anchors = MeshWriter.EnsurePath(root.transform, "LightAnchors");
                foreach (var l in result.Lights)
                {
                    var go = new GameObject($"{l.Kind}_{l.Room}");
                    go.transform.SetParent(anchors, false);
                    go.transform.localPosition = MeshWriter.V(UnitySpace.Point(l.Pos));
                    var d = MeshWriter.V(UnitySpace.Dir(l.Dir));
                    if (l.Length > 0 && d.sqrMagnitude > 0) go.transform.localRotation = Quaternion.FromToRotation(Vector3.right, d);
                    else if (d.sqrMagnitude > 0) go.transform.localRotation = Quaternion.LookRotation(d);
                    var a = go.AddComponent<LightAnchor>();
                    a.kind = l.Kind.ToString(); a.room = l.Room; a.color = Hex(l.Color); a.range = (float)(l.Range * Units.FT); a.length = (float)(l.Length * Units.FT);
                }

                // runtime data
                var data = BuildRuntimeData(flat, result);
                interior.data = data; interior.floor = floor;
                var origin = sf.FlatOrigin(flat, 0);
                interior.planOrigin = MeshWriter.V(UnitySpace.Point(new V3(origin.x, 0, origin.z)));
                interior.floorToFloor = (float)(cfg.FloorToFloorFt * Units.FT);
                interior.plinth = (float)(cfg.PlinthFt * Units.FT);

                EditorUtility.DisplayProgressBar("Piya Elite", $"Flat {flatName}: prefab…", .8f);
                ProjectPaths.Ensure(ProjectPaths.FlatPrefabs);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, ProjectPaths.FlatPrefab(flatName));
                Object.DestroyImmediate(root);

                report.AddRange(Verify(flat, prefab));
                if (saveScene) SaveScene(flatName, prefab, sf.FlatOrigin(flat, floor));
                AssetDatabase.SaveAssets();
                report.Insert(0, $"Flat {flatName}: {combined.Batches.Count} meshes, {combined.Objects.Count} objects, {combined.Triangles:N0} triangles, {result.Lights.Count} light anchors, floor {floor}.");
            }
            finally { EditorUtility.ClearProgressBar(); }
            return report;
        }

        static Bounds UnityBounds(Box b)
        {
            var a = MeshWriter.V(UnitySpace.Point(b.Min)); var c = MeshWriter.V(UnitySpace.Point(b.Max));
            var bounds = new Bounds(a, Vector3.zero); bounds.Encapsulate(c);
            return bounds;
        }

        static Color Hex(uint rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        static FlatRuntimeData BuildRuntimeData(Flat f, FlatBuildResult r)
        {
            ProjectPaths.Ensure(ProjectPaths.GeneratedData);
            string path = ProjectPaths.FlatData(f.Name);
            var d = AssetDatabase.LoadAssetAtPath<FlatRuntimeData>(path);
            bool created = d == null;
            if (created) d = ScriptableObject.CreateInstance<FlatRuntimeData>();
            d.flatName = f.Name; d.parity = f.Parity; d.floorsNote = f.FloorsNote; d.floors = new List<int>(r.Floors); d.defaultFloor = r.DefaultFloor;
            d.sbua = f.Sbua; d.carpet = f.Carpet; d.balconyArea = f.BalcArea;
            d.gridWidth = f.W; d.gridHeight = f.H; d.cellsPerFoot = f.Cpf; d.walk = (byte[])f.Walk.Clone();
            d.rooms.Clear();
            foreach (var kv in r.Rooms)
                d.rooms.Add(new FlatRuntimeData.RoomRecord { name = kv.Key, dim = kv.Value.Dim, centre = MeshWriter.V(UnitySpace.Point(kv.Value.Centre)), bounds = UnityBounds(kv.Value.Bounds), balcony = kv.Value.IsBalcony, wet = kv.Value.IsWet, main = kv.Value.IsMain, bedroom = kv.Value.IsBedroom });
            d.tourPath.Clear(); foreach (var p in r.Path) d.tourPath.Add(MeshWriter.V(UnitySpace.Point(p)));
            d.stops.Clear();
            foreach (var s in f.Stops)
                d.stops.Add(new FlatRuntimeData.StopRecord { name = s.Name, pathIndex = s.PathIndex, hasLook = s.HasLook, look = s.HasLook ? MeshWriter.V(UnitySpace.Point(new V3(s.LookX / (double)f.Cpf, 0, s.LookY / (double)f.Cpf))) : Vector3.zero });
            d.balconies.Clear();
            foreach (var b in f.Balconies)
                d.balconies.Add(new FlatRuntimeData.BalconyRecord { name = b.Name, dim = b.Dim, side = b.Side, position = MeshWriter.V(UnitySpace.Point(new V3(b.X / (double)f.Cpf, 0, b.Y / (double)f.Cpf))), yawDeg = (float)UnitySpace.YawDeg(b.Yaw) });
            d.lights.Clear();
            foreach (var l in r.Lights)
                d.lights.Add(new FlatRuntimeData.LightRecord { kind = l.Kind.ToString(), room = l.Room, position = MeshWriter.V(UnitySpace.Point(l.Pos)), direction = MeshWriter.V(UnitySpace.Dir(l.Dir)), color = Hex(l.Color), range = (float)(l.Range * Units.FT), length = (float)(l.Length * Units.FT) });
            if (f.Entry != null)
            {
                d.entryPosition = MeshWriter.V(UnitySpace.Point(new V3(f.Entry.X / f.Cpf, 0, f.Entry.Y / (double)f.Cpf)));
                d.entryInward = MeshWriter.V(UnitySpace.Dir(new V3(0, 0, -f.Entry.Dz)));
            }
            if (f.Person != null) d.personPosition = MeshWriter.V(UnitySpace.Point(new V3(f.Person.X / (double)f.Cpf, 0, f.Person.Y / (double)f.Cpf)));
            if (created) AssetDatabase.CreateAsset(d, path); else EditorUtility.SetDirty(d);
            return d;
        }

        /// <summary>Orientation check on the generated prefab: label facts via RoomMarkers + floor-mesh geometry per room.</summary>
        public static List<string> Verify(Flat f, GameObject prefab)
        {
            var report = new List<string>();
            var markers = prefab.GetComponentsInChildren<RoomMarker>(true);
            var t = prefab.transform;
            double W = f.W / (double)f.Cpf * Units.FT, H = f.H / (double)f.Cpf * Units.FT;
            var min = new V3(0, 0, -H); var max = new V3(W, 0, 0);
            V3? LabelPos(Room rm)
            {
                var data = prefab.GetComponent<FlatInterior>()?.data;
                if (data == null) return null;
                foreach (var r in data.rooms) if (r.name == rm.Key) return new V3(r.centre.x, r.centre.y, r.centre.z);
                return null;
            }
            V3? FloorCentre(Room rm)
            {
                var floorT = t.Find("Rooms/" + rm.Key + "/Floor");
                var mf = floorT ? floorT.GetComponent<MeshFilter>() : null;
                if (mf == null || mf.sharedMesh == null) return null;
                var c = mf.sharedMesh.bounds.center;   // mesh is in flat-local space
                return new V3(c.x, c.y, c.z);
            }
            bool ok = OrientationCheck.CheckFlat(f, LabelPos, min, max, report);
            ok &= OrientationCheck.CheckGeometry(f, FloorCentre, min, max, report);
            report.Add(ok ? $"Orientation check PASSED for Flat {f.Name}: the plan is not mirrored." : $"Orientation check FAILED for Flat {f.Name}: see the lines above.");
            return report;
        }

        static void SaveScene(string flatName, GameObject prefab, V3 originFeet)
        {
            ProjectPaths.Ensure(ProjectPaths.FlatScenes);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.position = MeshWriter.V(UnitySpace.Point(originFeet));
            EditorSceneManager.SaveScene(scene, ProjectPaths.FlatScene(flatName));
        }

        /// <summary>Opens Site.unity with the flat scene loaded additively and frames the flat in the Scene view.</summary>
        public static void OpenPreview(string flatName)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ProjectPaths.SiteScene)) EditorSceneManager.OpenScene(ProjectPaths.SiteScene, OpenSceneMode.Single);
            string fs = ProjectPaths.FlatScene(flatName);
            if (!File.Exists(fs)) { Debug.LogWarning($"Build Flat {flatName} first."); return; }
            var scene = EditorSceneManager.OpenScene(fs, File.Exists(ProjectPaths.SiteScene) ? OpenSceneMode.Additive : OpenSceneMode.Single);
            foreach (var go in scene.GetRootGameObjects())
                if (go.GetComponent<FlatInterior>() != null) { Selection.activeGameObject = go; SceneView.lastActiveSceneView?.FrameSelected(); }
        }
    }
}
