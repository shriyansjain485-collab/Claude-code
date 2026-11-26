using System.IO;
using PiyaElite.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PiyaElite.EditorTools
{
    /// <summary>
    /// Piya Elite > Render Previews: saves three PNGs (campus, dollhouse top view, interior eye level) of a built flat
    /// to &lt;project&gt;/Previews. Also runs headless: -executeMethod PiyaElite.EditorTools.PreviewRender.RenderFlatA
    /// </summary>
    public static class PreviewRender
    {
        const int W = 1600, H = 900;

        [MenuItem("Piya Elite/Render Previews (Flat A)", priority = 60)]
        public static void RenderFlatA() => Render("A");

        public static void Render(string flat)
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Previews"));
            Directory.CreateDirectory(outDir);
            EditorSceneManager.OpenScene(ProjectPaths.SiteScene, OpenSceneMode.Single);
            var flatScene = EditorSceneManager.OpenScene(ProjectPaths.FlatScene(flat), OpenSceneMode.Additive);
            FlatInterior interior = null;
            foreach (var go in flatScene.GetRootGameObjects()) if (interior == null) interior = go.GetComponent<FlatInterior>();
            if (interior == null) { Debug.LogError("[PiyaElite] Build the flat first."); return; }
            var hider = interior.GetComponent<ShellHider>(); if (hider != null) hider.Apply(true);

            var cam = new GameObject("PreviewRenderCamera").AddComponent<Camera>();
            cam.nearClipPlane = .05f; cam.farClipPlane = 5000; cam.fieldOfView = 45;
            var root = interior.transform;
            var b = new Bounds(root.position, Vector3.zero);
            foreach (var r in root.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);

            // 1) campus establishing shot
            var tower = GameObject.Find("BlockH");
            var centre = tower != null ? Bounds(tower).center : b.center;
            cam.transform.position = centre + new Vector3(-160, 95, -150);
            cam.transform.LookAt(centre + Vector3.down * 10);
            Save(cam, Path.Combine(outDir, $"Flat{flat}_1_campus.png"));

            // 2) dollhouse: ceilings and everything above / around the flat hidden, looking down
            var hiddenRoots = new System.Collections.Generic.List<GameObject>();
            foreach (var go in EditorSceneManager.GetSceneAt(0).GetRootGameObjects()) if (go.activeSelf && go != cam.gameObject) { go.SetActive(false); hiddenRoots.Add(go); }
            var ceilings = new System.Collections.Generic.List<GameObject>();
            foreach (var t in root.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("Ceiling") && t.gameObject.activeSelf) { t.gameObject.SetActive(false); ceilings.Add(t.gameObject); }
            var sunGo = new GameObject("PreviewSun"); var sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.6f; sun.shadows = LightShadows.Soft; sunGo.transform.rotation = Quaternion.Euler(60, 150, 0);
            cam.transform.position = b.center + new Vector3(-b.extents.x * 1.3f, b.extents.magnitude * 1.6f, -b.extents.z * 1.6f);
            cam.transform.LookAt(b.center);
            Save(cam, Path.Combine(outDir, $"Flat{flat}_2_dollhouse.png"));
            cam.transform.position = b.center + Vector3.up * b.extents.magnitude * 2.4f;
            cam.transform.rotation = Quaternion.Euler(90, 0, 0);
            Save(cam, Path.Combine(outDir, $"Flat{flat}_3_plan_top.png"));
            foreach (var c in ceilings) c.SetActive(true);
            Object.DestroyImmediate(sunGo);
            foreach (var go in hiddenRoots) go.SetActive(true);

            // 3) interior at eye level from the start of the tour path, looking along it
            var data = interior.data;
            if (data != null && data.tourPath.Count > 8)
            {
                float eye = 5f * FlatRuntimeData.FeetToMetres;
                var p0 = root.TransformPoint(data.tourPath[0]) + Vector3.up * eye;
                var p1 = root.TransformPoint(data.tourPath[8]) + Vector3.up * eye;
                cam.fieldOfView = 60;
                cam.transform.position = p0; cam.transform.LookAt(p1);
                Save(cam, Path.Combine(outDir, $"Flat{flat}_4_interior.png"));
            }
            Object.DestroyImmediate(cam.gameObject);
            Debug.Log("[PiyaElite] Previews saved to " + outDir);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        static Bounds Bounds(GameObject go)
        {
            var b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            return b;
        }

        static void Save(Camera cam, string path)
        {
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        }
    }
}
