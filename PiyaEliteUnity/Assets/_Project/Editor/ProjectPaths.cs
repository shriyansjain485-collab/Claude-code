using System.IO;
using UnityEditor;

namespace PiyaElite.EditorTools
{
    /// <summary>Folder layout under Assets/_Project and helpers to create folders.</summary>
    public static class ProjectPaths
    {
        public const string Root = "Assets/_Project";
        public const string Data = Root + "/Data";
        public const string FlatsJson = Data + "/flats.json";
        public const string SiteJson = Data + "/site.json";
        public const string GeneratedData = Data + "/Generated";
        public const string BuildSettingsAsset = Data + "/BuildSettings.asset";
        public const string Materials = Root + "/Materials";
        public const string GeneratedMaterials = Materials + "/Generated";
        public const string Textures = Root + "/Textures";
        public const string GeneratedTextures = Textures + "/Generated";
        public const string Models = Root + "/Models";
        public const string GeneratedMeshes = Models + "/Generated";
        public const string Prefabs = Root + "/Prefabs";
        public const string FlatPrefabs = Prefabs + "/Flats";
        public const string SitePrefabs = Prefabs + "/Site";
        public const string TreePrefabs = Prefabs + "/Trees";
        public const string Scenes = Root + "/Scenes";
        public const string FlatScenes = Scenes + "/Flats";
        public const string SiteScene = Scenes + "/Site.unity";

        public static string FlatScene(string flat) => $"{FlatScenes}/Flat_{flat}.unity";
        public static string FlatPrefab(string flat) => $"{FlatPrefabs}/Flat_{flat}.prefab";
        public static string FlatData(string flat) => $"{GeneratedData}/FlatData_{flat}.asset";

        /// <summary>Creates every folder in an "Assets/..." path that does not exist yet.</summary>
        public static void Ensure(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder)) return;
            string parent = Path.GetDirectoryName(assetFolder).Replace('\\', '/');
            Ensure(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(assetFolder));
        }
    }
}
