using System.Collections.Generic;
using PiyaElite.Core.Build;
using PiyaElite.Core.Geometry;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PiyaElite.EditorTools
{
    /// <summary>Tree prefabs with LOD groups (GPU-instanced materials) and their placement from TreeSpec lists.</summary>
    public static class TreeFactory
    {
        static readonly uint[] LeafTints = { 0xb9d79a, 0xa9cf8c, 0xc8dc9c };   // multiplied with the leaf texture: three gentle hue variants
        static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

        public static void BuildPrefabs()
        {
            prefabs.Clear();
            ProjectPaths.Ensure(ProjectPaths.TreePrefabs);
            var sink = new MeshAssetSink(ProjectPaths.GeneratedMeshes + "/Trees_Meshes.asset");
            for (int v = 0; v < 3; v++)
            {
                string leaf = MaterialCatalog.Tint("treeLeaf", LeafTints[v]);
                var mats = new[] { leaf, "treeCore", "trunk" };
                prefabs["Near" + v] = Prefab($"Tree_Near_{v}", sink, new[] { TreeModels.Near(v, 0), TreeModels.Near(v, 1), TreeModels.Near(v, 2) }, mats, new[] { .35f, .12f, .015f });
            }
            prefabs["Far"] = Prefab("Tree_Far", sink, new[] { TreeModels.Far(0), TreeModels.Far(1) }, TreeModels.FarMats, new[] { .08f, .006f });
        }

        static GameObject Prefab(string name, MeshAssetSink sink, MeshData[] lods, string[] mats, float[] heights)
        {
            var root = new GameObject(name);
            var lodArr = new LOD[lods.Length];
            for (int i = 0; i < lods.Length; i++)
            {
                var md = UnitySpace.Mesh(lods[i]);
                var mesh = MeshWriter.ToMesh(md, $"{name}_LOD{i}", false);
                sink.Add(mesh);
                var go = new GameObject($"LOD{i}");
                go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                var slotMats = new List<string>();
                for (int s = 0; s < md.Slots.Count; s++) slotMats.Add(mats[s]);
                r.sharedMaterials = MaterialLibrary.Get(slotMats);
                r.shadowCastingMode = i == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.receiveGI = ReceiveGI.LightProbes;
                lodArr[i] = new LOD(heights[i], new Renderer[] { r });
            }
            var group = root.AddComponent<LODGroup>();
            group.SetLODs(lodArr);
            group.RecalculateBounds();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{ProjectPaths.TreePrefabs}/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Places tree instances (Unity space) under <paramref name="parent"/>.</summary>
        public static void Place(IList<TreeSpec> trees, Transform parent, uint seed)
        {
            if (prefabs.Count == 0) BuildPrefabs();
            var rnd = new PiyaElite.Core.Math3.SeededRandom(seed);
            var near = new GameObject("Near").transform; near.SetParent(parent, false);
            var far = new GameObject("Far").transform; far.SetParent(parent, false);
            for (int i = 0; i < trees.Count; i++)
            {
                var t = trees[i];
                var prefab = t.Near ? prefabs["Near" + (t.Variant % 3)] : prefabs["Far"];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, t.Near ? near : far);
                go.name = $"{prefab.name}_{i}";
                TreeModels.InstanceScale(t.Radius, t.TrunkHeight, out double s, out double sy);
                go.transform.localPosition = MeshWriter.V(UnitySpace.Point(t.Pos));
                go.transform.localRotation = Quaternion.Euler(0, (float)(rnd.Next() * 360), 0);
                go.transform.localScale = new Vector3((float)s, (float)sy, (float)s);
                GameObjectUtility.SetStaticEditorFlags(go, MeshWriter.InstancedStatic);
            }
        }
    }
}
