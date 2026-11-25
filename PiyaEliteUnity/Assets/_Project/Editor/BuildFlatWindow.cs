using System.Collections.Generic;
using System.Linq;
using PiyaElite.Core.Data;
using PiyaElite.Core.Validation;
using UnityEditor;
using UnityEngine;

namespace PiyaElite.EditorTools
{
    /// <summary>Piya Elite > Build Flat: generates flat interiors, the tower and the campus from flats.json and site.json.</summary>
    public sealed class BuildFlatWindow : EditorWindow
    {
        List<Flat> flats;
        string[] flatNames = new string[0];
        int flatIndex, floorIndex;
        bool saveScenes = true;
        Vector2 scroll;
        readonly List<string> log = new List<string>();

        [MenuItem("Piya Elite/Build Flat", priority = 0)]
        public static void Open() => GetWindow<BuildFlatWindow>("Build Flat").minSize = new Vector2(420, 420);

        [MenuItem("Piya Elite/Build Everything (site + six flats)", priority = 20)]
        public static void BuildEverything()
        {
            var w = GetWindow<BuildFlatWindow>("Build Flat");
            w.Log(SitePipeline.Build(true));
            foreach (var f in FlatPipeline.LoadFlats()) w.Log(FlatPipeline.Build(f.Name, 0, true));
        }

        [MenuItem("Piya Elite/Run Orientation Check (data)", priority = 40)]
        public static void CheckData()
        {
            var rep = new List<string>();
            bool ok = OrientationCheck.CheckMapping(FlatPipeline.LoadFlats(), rep);
            rep.Add(ok ? "Mapping check PASSED: drawing-right = +X, drawing-up = +Z in Unity's Top view." : "Mapping check FAILED.");
            GetWindow<BuildFlatWindow>("Build Flat").Log(rep);
        }

        void OnEnable() => Reload();

        void Reload()
        {
            try { flats = FlatPipeline.LoadFlats(); flatNames = flats.Select(f => f.Name).ToArray(); }
            catch (System.Exception e) { flats = new List<Flat>(); flatNames = new string[0]; log.Add("FAIL could not read flats.json: " + e.Message); }
        }

        void Log(IEnumerable<string> lines)
        {
            foreach (var l in lines) { log.Add(l); if (l.StartsWith("FAIL")) Debug.LogError(l); else Debug.Log(l); }
            Repaint();
        }

        void OnGUI()
        {
            EditorGUILayout.LabelField("Piya Elite · Block H", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Builds real meshes, prefabs and scenes from Data/flats.json and Data/site.json. Build the site once, then any flat. Re-running a build replaces its generated assets.", MessageType.None);
            if (flatNames.Length == 0) { if (GUILayout.Button("Reload flats.json")) Reload(); return; }

            flatIndex = EditorGUILayout.Popup("Flat", Mathf.Clamp(flatIndex, 0, flatNames.Length - 1), flatNames);
            var flat = flats[flatIndex];
            var floors = FlatDataParser.FloorsFromNote(flat.FloorsNote, flat.Parity);
            var floorLabels = floors.Select(f => $"Floor {f}").ToArray();
            int def = Mathf.Max(0, floors.IndexOf(FlatPipeline.Settings().ToConfig().FloorFor(flat.Parity)));
            if (floorIndex >= floors.Count) floorIndex = def;
            floorIndex = EditorGUILayout.Popup("Floor", floorIndex, floorLabels);
            EditorGUILayout.LabelField(" ", $"{flat.FloorsNote} · carpet {flat.Carpet:N0} sq ft · SBUA {flat.Sbua:N0} sq ft");
            saveScenes = EditorGUILayout.Toggle("Save scenes", saveScenes);

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Build Site & Tower", GUILayout.Height(32))) Log(SitePipeline.Build(saveScenes));
                if (GUILayout.Button($"Build Flat {flat.Name}", GUILayout.Height(32))) Log(FlatPipeline.Build(flat.Name, floors.Count > 0 ? floors[floorIndex] : 0, saveScenes));
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Build All Six Flats")) foreach (var f in flats) Log(FlatPipeline.Build(f.Name, 0, saveScenes));
                if (GUILayout.Button($"Open Preview ({flat.Name})")) FlatPipeline.OpenPreview(flat.Name);
                if (GUILayout.Button("Orientation Check")) CheckData();
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Log", EditorStyles.boldLabel);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            var pass = new GUIStyle(EditorStyles.label) { wordWrap = true };
            var fail = new GUIStyle(pass); fail.normal.textColor = new Color(.9f, .3f, .25f);
            foreach (var l in log) EditorGUILayout.LabelField(l, l.StartsWith("FAIL") || l.Contains("FAILED") ? fail : pass);
            EditorGUILayout.EndScrollView();
            if (GUILayout.Button("Clear log")) log.Clear();
        }
    }
}
