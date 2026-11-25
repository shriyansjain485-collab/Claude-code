using System.Collections.Generic;
using PiyaElite.Core.Build;
using PiyaElite.Core.Geometry;
using PiyaElite.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PiyaElite.EditorTools
{
    /// <summary>Block H tower (instanced shells with LODs), campus (blocks A–G with LODs, gardens, roads), trees, and Site.unity.</summary>
    public static class SitePipeline
    {
        public static List<string> Build(bool saveScene)
        {
            var report = new List<string>();
            var cfg = FlatPipeline.Settings().ToConfig();
            var flats = FlatPipeline.LoadFlats();
            var sf = new SiteFrame(flats, FlatPipeline.LoadSite(), cfg);
            try
            {
                EditorUtility.DisplayProgressBar("Piya Elite", "Tower and campus geometry…", .05f);
                MaterialLibrary.ClearCache();
                var tower = TowerBuilder.Build(sf);
                var campus = SiteBuilder.Build(sf, tower);
                ProjectPaths.Ensure(ProjectPaths.SitePrefabs);

                // ---- shell prefabs (one per flat type) with LODs
                EditorUtility.DisplayProgressBar("Piya Elite", "Flat shells…", .15f);
                var shellSink = new MeshAssetSink(ProjectPaths.GeneratedMeshes + "/Shells_Meshes.asset");
                var shellPrefabs = new Dictionary<string, GameObject>();
                foreach (var kv in tower.ShellLods)
                    shellPrefabs[kv.Key] = LodPrefab($"Shell_{kv.Key}", new[] { kv.Value[0], kv.Value[1] }, new[] { .3f, .02f }, shellSink, ProjectPaths.SitePrefabs);

                // ---- tower
                EditorUtility.DisplayProgressBar("Piya Elite", "Block H tower…", .3f);
                var towerSink = new MeshAssetSink(ProjectPaths.GeneratedMeshes + "/BlockH_Meshes.asset");
                var towerGo = new GameObject("BlockH");
                var towerCombined = Combiner.Combine(tower.Root);
                MeshWriter.Emit(towerCombined, towerGo.transform, towerSink, false);
                var shells = MeshWriter.EnsurePath(towerGo.transform, "Shells");
                foreach (var s in tower.Shells)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(shellPrefabs[s.Flat], shells);
                    inst.name = $"Shell_{s.Flat}_F{s.Floor}";
                    inst.transform.localPosition = MeshWriter.V(UnitySpace.Point(s.Pos));
                    GameObjectUtility.SetStaticEditorFlags(inst, MeshWriter.InstancedStatic);
                }
                AddLights(tower.Lights, MeshWriter.EnsurePath(towerGo.transform, "LightAnchors"));
                var towerPrefab = PrefabUtility.SaveAsPrefabAsset(towerGo, ProjectPaths.SitePrefabs + "/BlockH.prefab");
                Object.DestroyImmediate(towerGo);

                // ---- campus
                EditorUtility.DisplayProgressBar("Piya Elite", "Campus, blocks A–G…", .5f);
                var campusSink = new MeshAssetSink(ProjectPaths.GeneratedMeshes + "/Campus_Meshes.asset");
                var campusGo = new GameObject("Campus");
                var campusCombined = Combiner.Combine(campus.Root);
                MeshWriter.Emit(campusCombined, campusGo.transform, campusSink, false);
                var blocks = MeshWriter.EnsurePath(campusGo.transform, "Blocks");
                int blockTris = 0;
                foreach (var b in campus.Blocks)
                {
                    var go = LodObject($"Block_{b.Name}", new[] { b.Lod0, b.Lod1 }, new[] { .12f, .01f }, campusSink, out int tris);
                    go.transform.SetParent(blocks, false);
                    blockTris += tris;
                }
                var anchors = MeshWriter.EnsurePath(campusGo.transform, "CameraAnchors");
                foreach (var kv in campus.Anchors)
                {
                    var a = new GameObject(kv.Key); a.transform.SetParent(anchors, false);
                    a.transform.localPosition = MeshWriter.V(UnitySpace.Point(kv.Value));
                }
                AddLights(campus.Lights, MeshWriter.EnsurePath(campusGo.transform, "LightAnchors"));
                EditorUtility.DisplayProgressBar("Piya Elite", "Trees…", .7f);
                TreeFactory.BuildPrefabs();
                TreeFactory.Place(campus.Trees, MeshWriter.EnsurePath(campusGo.transform, "Trees"), cfg.Seed);
                var campusPrefab = PrefabUtility.SaveAsPrefabAsset(campusGo, ProjectPaths.SitePrefabs + "/Campus.prefab");
                Object.DestroyImmediate(campusGo);

                if (saveScene) SaveSiteScene(towerPrefab, campusPrefab, sf);
                AssetDatabase.SaveAssets();
                int near = campus.Trees.FindAll(t => t.Near).Count;
                report.Add($"Tower: {tower.Shells.Count} instanced flat shells ({tower.ShellLods.Count} types, 2 LODs), {towerCombined.Triangles:N0} core/reception triangles, {towerCombined.Objects.Count} objects (lift doors, cars, signs).");
                report.Add($"Campus: {campusCombined.Triangles:N0} triangles + blocks A–G {blockTris:N0} (LOD0), {campus.Trees.Count} trees ({near} detailed near, {campus.Trees.Count - near} far).");
            }
            finally { EditorUtility.ClearProgressBar(); }
            return report;
        }

        static void AddLights(List<LightSpec> lights, Transform parent)
        {
            foreach (var l in lights)
            {
                var go = new GameObject($"{l.Kind}_{l.Room}");
                go.transform.SetParent(parent, false);
                go.transform.localPosition = MeshWriter.V(UnitySpace.Point(l.Pos));
                var a = go.AddComponent<LightAnchor>();
                a.kind = l.Kind.ToString(); a.room = l.Room; a.range = (float)(l.Range * Units.FT);
                a.color = new Color(((l.Color >> 16) & 255) / 255f, ((l.Color >> 8) & 255) / 255f, (l.Color & 255) / 255f);
            }
        }

        /// <summary>Object with a LODGroup; each LOD is a combined node tree (one or more renderers).</summary>
        static GameObject LodObject(string name, Node[] lods, float[] heights, MeshAssetSink sink, out int lod0Tris)
        {
            var root = new GameObject(name);
            var lodArr = new LOD[lods.Length];
            lod0Tris = 0;
            for (int i = 0; i < lods.Length; i++)
            {
                var c = Combiner.Combine(lods[i]);
                if (i == 0) lod0Tris = c.Triangles;
                var holder = new GameObject($"LOD{i}").transform; holder.SetParent(root.transform, false);
                var rs = new List<Renderer>();
                foreach (var b in c.Batches)
                {
                    var go = MeshWriter.EmitBatch(b, holder, $"{name}_LOD{i}_{rs.Count}", sink, false);
                    var r = go.GetComponent<MeshRenderer>();
                    if (i > 0) r.shadowCastingMode = ShadowCastingMode.Off;
                    GameObjectUtility.SetStaticEditorFlags(go, MeshWriter.InstancedStatic);
                    rs.Add(r);
                }
                lodArr[i] = new LOD(heights[i], rs.ToArray());
            }
            var group = root.AddComponent<LODGroup>();
            group.SetLODs(lodArr);
            group.RecalculateBounds();
            return root;
        }

        static GameObject LodPrefab(string name, Node[] lods, float[] heights, MeshAssetSink sink, string folder)
        {
            var go = LodObject(name, lods, heights, sink, out _);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{folder}/{name}.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        static void SaveSiteScene(GameObject towerPrefab, GameObject campusPrefab, SiteFrame sf)
        {
            ProjectPaths.Ensure(ProjectPaths.Scenes);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrefabUtility.InstantiatePrefab(campusPrefab);
            PrefabUtility.InstantiatePrefab(towerPrefab);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 2.2f; sun.color = new Color(1f, .95f, .88f);
            sun.shadows = LightShadows.Soft; sun.lightmapBakeType = LightmapBakeType.Mixed;
            sun.transform.rotation = Quaternion.Euler(48, 140, 0);
            RenderSettings.sun = sun;

            var centre = MeshWriter.V(UnitySpace.Point(new PiyaElite.Core.Math3.V3((sf.MinX + sf.MaxX) / 2, 60, (sf.MinZ + sf.MaxZ) / 2)));
            var cam = new GameObject("PreviewCamera").AddComponent<Camera>();
            cam.transform.position = centre + new Vector3(-150, 110, -170);
            cam.transform.LookAt(centre);
            cam.farClipPlane = 4000; cam.nearClipPlane = .1f;
            cam.gameObject.tag = "MainCamera";

            EditorSceneManager.SaveScene(scene, ProjectPaths.SiteScene);
        }
    }
}
