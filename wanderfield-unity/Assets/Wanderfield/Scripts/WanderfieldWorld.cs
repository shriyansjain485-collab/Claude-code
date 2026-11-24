using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wanderfield
{
    [Serializable]
    public class FoundEntry
    {
        public string id, title, type;
        public double x, z;
        public int day;
    }

    [Serializable]
    public class Waypoint
    {
        public double x, z;
        public string label;
    }

    [Serializable]
    class SaveData
    {
        public double x, z;
        public float y = float.NaN, yaw, time = 0.32f, dist;
        public int day = 1;
        public List<string> relics = new List<string>();
        public List<FoundEntry> found = new List<FoundEntry>();
        public bool hasWaypoint;
        public Waypoint waypoint = new Waypoint();
    }

    /// <summary>
    /// Entry point. Builds the whole game at runtime: no scene setup, prefabs or art assets needed.
    /// Press Play in any scene and this creates itself (see AutoStart).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class WanderfieldWorld : MonoBehaviour
    {
        /// <summary>Set to false if you want to place the component yourself instead of having it start in every scene.</summary>
        public static bool AutoStart = true;
        public static float LanternBoost;

        [Header("World")]
        [Tooltip("Leave empty to continue the last world, or a random one on first run.")]
        public string seed = "";
        [Range(1, 4)] public int viewRadius = 2;
        [Tooltip("Resolution of generated ground textures. 1024 looks sharper and takes longer to start.")]
        public int textureSize = 512;
        public float dayLengthMinutes = 12f;
        [Range(0, 1)] public float startTimeOfDay = 0.32f;

        [Header("Your own art (optional)")]
        [Tooltip("0 Grass, 1 Forest floor, 2 Sand, 3 Rock, 4 Snow, 5 Dry grass, 6 Desert, 7 Mud")]
        public TerrainLayer[] terrainLayerOverrides = new TerrainLayer[8];
        [Tooltip("See Library.TreeSlotNames: 0-2 Oak, 3-4 Autumn oak, 5-7 Pine, 8-9 Snowy pine, 10-11 Palm, 12-13 Acacia, 14-15 Jungle, 16 Dead, 17-18 Cactus, 19-20 Bush, 21-22 Rock, 23-24 Boulder, 25 Snowy rock")]
        public GameObject[] treePrefabOverrides = new GameObject[26];

        public Transform WorldRoot { get; private set; }
        public PlayerController Player { get; private set; }
        public DayNight Sky { get; private set; }
        public Weather WeatherSystem { get; private set; }
        public TerrainStreamer Streamer { get; private set; }
        public Hud Hud { get; private set; }
        public bool Loading { get; private set; } = true;

        public readonly HashSet<string> Relics = new HashSet<string>();
        public readonly List<FoundEntry> Found = new List<FoundEntry>();
        public Waypoint CurrentWaypoint { get; set; }
        public double SpawnX { get; private set; }
        public double SpawnZ { get; private set; }
        public string RegionLabel { get; private set; } = "";
        public Biome CurrentBiome { get; private set; }

        Library lib;
        double originX, originZ;
        GameObject water;
        Material waterMat;
        float saveTimer, regionTimer, pendingTime, loadTimer;
        string regionKey = "", pendingKey = "";
        float temperature;
        bool hadSavedY;

        const string Prefix = "wanderfield.v1.";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!AutoStart) return;
            if (FindFirstObjectByType<WanderfieldWorld>() != null) return;
            new GameObject("Wanderfield").AddComponent<WanderfieldWorld>();
        }

        // ------------------------------------------------------------------ coordinates (floating origin)

        public Vector3 ToLocal(double x, float y, double z) => new Vector3((float)(x - originX), y, (float)(z - originZ));
        public double WorldX(Vector3 p) => p.x + originX;
        public double WorldZ(Vector3 p) => p.z + originZ;
        public double PlayerX => Player.transform.position.x + originX;
        public double PlayerZ => Player.transform.position.z + originZ;
        public bool HasRelic(string id) => Relics.Contains(id);

        // ------------------------------------------------------------------ setup

        void Start()
        {
            QuietTheScene();
            WorldRoot = new GameObject("World").transform;

            lib = new Library(transform, Mathf.ClosestPowerOfTwo(Mathf.Clamp(textureSize, 128, 2048)), terrainLayerOverrides, treePrefabOverrides);

            var pgo = new GameObject("Player");
            pgo.AddComponent<CharacterController>();
            Player = pgo.AddComponent<PlayerController>();

            WeatherSystem = new GameObject("Weather").AddComponent<Weather>();
            WeatherSystem.Init(Player.transform, lib);

            Sky = gameObject.AddComponent<DayNight>();
            Sky.dayLengthMinutes = dayLengthMinutes;
            Sky.Init(Player.Cam, WeatherSystem);

            Mats.SetupPostProcessing(Player.Cam);
            MakeWater();

            Streamer = gameObject.AddComponent<TerrainStreamer>();
            Streamer.Init(this, lib);
            ApplyViewRadius(viewRadius);

            Hud = gameObject.AddComponent<Hud>();
            Hud.Init(this);

            string s = Clean(seed);
            if (s.Length == 0) s = PlayerPrefs.GetString(Prefix + "last", "");
            if (s.Length == 0) s = RandomSeed();
            LoadWorld(s);
        }

        /// <summary>Turns off the template scene's camera, sun and volumes so they don't fight ours.</summary>
        void QuietTheScene()
        {
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) l.enabled = false;
            foreach (var a in FindObjectsByType<AudioListener>(FindObjectsSortMode.None)) a.enabled = false;
            Mats.DisableOtherVolumes();
        }

        public void ApplyViewRadius(int r)
        {
            viewRadius = Mathf.Clamp(r, 1, 4);
            Streamer.viewRadius = viewRadius;
            Sky.fogEnd = viewRadius * TerrainStreamer.Size + 120f;
            Player.Cam.farClipPlane = Sky.fogEnd + 600f;
            Streamer.treeDistance = Sky.fogEnd;
        }

        void MakeWater()
        {
            water = new GameObject("Water");
            var mf = water.AddComponent<MeshFilter>();
            var mesh = new Mesh { name = "WaterPlane" };
            const float half = 3000f, tile = 12f;
            const int n = 24; // a grid so vertex fog and lights behave over the large plane
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>(); var nrm = new List<Vector3>();
            for (int z = 0; z <= n; z++)
                for (int x = 0; x <= n; x++)
                {
                    var p = new Vector3(-half + 2 * half * x / n, 0, -half + 2 * half * z / n);
                    verts.Add(p); nrm.Add(Vector3.up); uvs.Add(new Vector2(p.x / tile, p.z / tile));
                }
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int i = z * (n + 1) + x;
                    tris.Add(i); tris.Add(i + n + 1); tris.Add(i + 1);
                    tris.Add(i + 1); tris.Add(i + n + 1); tris.Add(i + n + 2);
                }
            mesh.SetVertices(verts); mesh.SetNormals(nrm); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds(); mesh.RecalculateTangents();
            mf.sharedMesh = mesh;
            var mr = water.AddComponent<MeshRenderer>();
            waterMat = lib.water;
            mr.sharedMaterial = waterMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ------------------------------------------------------------------ worlds and saving

        public static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new System.Text.StringBuilder();
            foreach (char ch in s.Trim().ToLowerInvariant())
            {
                if ((ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '-') sb.Append(ch);
                else if (ch == ' ') sb.Append('-');
                if (sb.Length >= 32) break;
            }
            return sb.ToString();
        }

        static readonly string[] W1 = { "amber", "quiet", "salt", "iron", "hollow", "misty", "golden", "wild", "ember", "frost", "silver", "green", "lost", "north", "river", "storm", "cedar", "old" };
        static readonly string[] W2 = { "fjord", "vale", "marsh", "crown", "harbor", "moor", "dune", "grove", "ridge", "tide", "hearth", "lantern", "cove", "field", "pass", "reach" };
        public static string RandomSeed() => W1[UnityEngine.Random.Range(0, W1.Length)] + "-" + W2[UnityEngine.Random.Range(0, W2.Length)] + "-" + UnityEngine.Random.Range(100, 1000);

        public void LoadWorld(string newSeed)
        {
            if (!Loading && WorldGen.SeedName.Length > 0) SaveNow();
            string s = Clean(newSeed);
            if (s.Length == 0) s = RandomSeed();
            seed = s;
            WorldGen.SetSeed(s);
            Streamer.Clear();
            Relics.Clear();
            Found.Clear();
            CurrentWaypoint = null;
            regionKey = pendingKey = "";

            var sp = WorldGen.FindSpawn();
            SpawnX = sp.x; SpawnZ = sp.y;

            SaveData save = null;
            string json = PlayerPrefs.GetString(Prefix + s, "");
            if (json.Length > 0) { try { save = JsonUtility.FromJson<SaveData>(json); } catch (Exception) { save = null; } }

            double px = SpawnX, pz = SpawnZ;
            float yaw = 0;
            hadSavedY = false;
            Sky.time01 = startTimeOfDay; Sky.day = 1;
            Player.DistanceWalked = 0;
            if (save != null)
            {
                px = save.x; pz = save.z; yaw = save.yaw;
                Sky.time01 = save.time; Sky.day = Mathf.Max(1, save.day);
                Player.DistanceWalked = save.dist;
                foreach (var r in save.relics) Relics.Add(r);
                Found.AddRange(save.found);
                if (save.hasWaypoint) CurrentWaypoint = save.waypoint;
            }
            LanternBoost = Mathf.Min(20, Relics.Count) * 0.04f;

            originX = Math.Round(px / TerrainStreamer.Size) * TerrainStreamer.Size;
            originZ = Math.Round(pz / TerrainStreamer.Size) * TerrainStreamer.Size;
            float ground = WorldGen.Height(px, pz);
            float y = save != null && !float.IsNaN(save.y) ? save.y : Mathf.Max(ground, WorldGen.SeaLevel - 1.3f) + 0.3f;
            hadSavedY = save != null && !float.IsNaN(save.y);
            Player.Teleport(ToLocal(px, y, pz));
            Player.SetLook(yaw, 0);
            Player.Frozen = true;
            Loading = true;
            loadTimer = 0;
            WeatherSystem.ClearParticles();
            PlayerPrefs.SetString(Prefix + "last", s);
            PlayerPrefs.Save();
        }

        public void SaveNow()
        {
            if (Player == null || WorldGen.SeedName.Length == 0) return;
            var d = new SaveData
            {
                x = PlayerX, z = PlayerZ, y = Player.transform.position.y, yaw = Player.Yaw,
                time = Sky.time01, day = Sky.day, dist = Player.DistanceWalked,
                relics = new List<string>(Relics), found = new List<FoundEntry>(Found),
                hasWaypoint = CurrentWaypoint != null, waypoint = CurrentWaypoint ?? new Waypoint()
            };
            PlayerPrefs.SetString(Prefix + WorldGen.SeedName, JsonUtility.ToJson(d));
            PlayerPrefs.SetString(Prefix + "last", WorldGen.SeedName);
            PlayerPrefs.Save();
        }

        public void ForgetWorld()
        {
            PlayerPrefs.DeleteKey(Prefix + WorldGen.SeedName);
            string s = WorldGen.SeedName;
            Loading = true; // skip the save in LoadWorld
            LoadWorld(s);
        }

        public void ReturnToSpawn()
        {
            float ground = WorldGen.Height(SpawnX, SpawnZ);
            originX = Math.Round(SpawnX / TerrainStreamer.Size) * TerrainStreamer.Size;
            originZ = Math.Round(SpawnZ / TerrainStreamer.Size) * TerrainStreamer.Size;
            Streamer.Clear();
            Player.Teleport(ToLocal(SpawnX, Mathf.Max(ground, -1.3f) + 0.3f, SpawnZ));
            hadSavedY = false;
            Player.Frozen = true;
            Loading = true;
            loadTimer = 0;
        }

        void OnApplicationQuit() { if (!Loading) SaveNow(); }
        void OnApplicationPause(bool paused) { if (paused && !Loading) SaveNow(); }

        // ------------------------------------------------------------------ frame

        void Update()
        {
            if (Player == null) return;
            double px = PlayerX, pz = PlayerZ;
            Streamer.Tick(px, pz);

            if (Loading)
            {
                loadTimer += Time.deltaTime;
                if (Streamer.IsLoaded(px, pz) && loadTimer > 0.3f)
                {
                    // settle the player onto the real terrain collider
                    var p = Player.transform.position;
                    foreach (var t in Terrain.activeTerrains)
                    {
                        var tp = t.transform.position; var size = t.terrainData.size;
                        if (p.x < tp.x || p.z < tp.z || p.x > tp.x + size.x || p.z > tp.z + size.z) continue;
                        float ground = t.SampleHeight(p) + tp.y;
                        if (!hadSavedY || p.y < ground) Player.Teleport(new Vector3(p.x, Mathf.Max(ground, -1.3f) + 0.2f, p.z));
                        break;
                    }
                    Loading = false;
                    Player.Frozen = false;
                }
                return;
            }

            Sky.TimeLapse = !Player.InputBlocked && In.Held(K.T);

            // region, biome and weather (a few times a second is plenty)
            regionTimer -= Time.deltaTime;
            if (regionTimer <= 0f)
            {
                regionTimer = 0.25f;
                var s = WorldGen.At(px, pz);
                CurrentBiome = s.b;
                temperature = s.t;
                string name = WorldGen.RegionName(s.b, px, pz, out string key);
                if (key != regionKey)
                {
                    if (key != pendingKey) { pendingKey = key; pendingTime = 0f; }
                    else if (pendingTime > 1f || regionKey.Length == 0)
                    {
                        bool first = regionKey.Length == 0;
                        regionKey = key;
                        RegionLabel = name;
                        if (!first) Hud.Toast(WorldGen.BiomeNames[(int)s.b], name, Hud.ToastKind.Region);
                    }
                }
            }
            pendingTime += Time.deltaTime;
            WeatherSystem.Tick(CurrentBiome, temperature, Player.transform.position.y);

            Discoveries(px, pz);

            // water follows the player in whole texture tiles so the waves never jump
            var pp = Player.transform.position;
            water.transform.position = new Vector3(Mathf.Round(pp.x / 48f) * 48f, WorldGen.SeaLevel, Mathf.Round(pp.z / 48f) * 48f);
            Vector2 off = new Vector2(Time.time * 0.012f, Time.time * 0.008f);
            waterMat.SetTextureOffset("_BaseMap", off);
            waterMat.SetTextureOffset("_MainTex", off);

            // floating origin: keep the player near (0,0) so precision stays sharp anywhere in the world
            if (Mathf.Abs(pp.x) > 1024f || Mathf.Abs(pp.z) > 1024f)
            {
                var shift = new Vector3(Mathf.Round(pp.x / TerrainStreamer.Size) * TerrainStreamer.Size, 0, Mathf.Round(pp.z / TerrainStreamer.Size) * TerrainStreamer.Size);
                originX += shift.x; originZ += shift.z;
                Streamer.Shift(-shift);
                Player.Teleport(pp - shift);
                WeatherSystem.ClearParticles();
            }

            saveTimer += Time.deltaTime;
            if (saveTimer > 10f) { saveTimer = 0f; SaveNow(); }
        }

        void Discoveries(double px, double pz)
        {
            foreach (var lm in Streamer.ActiveLandmarks)
            {
                var p = lm.plan;
                if (Found.Exists(f => f.id == p.id)) continue;
                double dx = p.x - px, dz = p.z - pz;
                if (dx * dx + dz * dz > 32 * 32) continue;
                Found.Add(new FoundEntry { id = p.id, title = p.title, type = p.type, x = p.x, z = p.z, day = Sky.day });
                Hud.Toast("Discovered · " + WorldGen.LandmarkLabel(p.type), p.title, Hud.ToastKind.Discovery);
                if (CurrentWaypoint != null && Math.Abs(CurrentWaypoint.x - p.x) < 20 && Math.Abs(CurrentWaypoint.z - p.z) < 20) CurrentWaypoint = null;
                SaveNow();
            }

            var cam = Player.transform.position + Vector3.up * 1f;
            for (int i = Streamer.ActiveRelics.Count - 1; i >= 0; i--)
            {
                var r = Streamer.ActiveRelics[i];
                if (r == null) { Streamer.ActiveRelics.RemoveAt(i); continue; }
                if ((r.transform.position - cam).sqrMagnitude > 2.4f * 2.4f) continue;
                Relics.Add(r.id);
                Streamer.ForgetRelic(r);
                Destroy(r.gameObject);
                LanternBoost = Mathf.Min(20, Relics.Count) * 0.04f;
                int n = Relics.Count;
                Hud.Toast("Relic gathered", n % 10 == 0 ? n + " relics. Your lantern burns brighter." : n + (n == 1 ? " relic" : " relics") + " in your pack", Hud.ToastKind.Relic);
                SaveNow();
            }

            if (CurrentWaypoint != null)
            {
                double dx = CurrentWaypoint.x - px, dz = CurrentWaypoint.z - pz;
                if (dx * dx + dz * dz < 12 * 12)
                {
                    Hud.Toast("Arrived", CurrentWaypoint.label, Hud.ToastKind.Region);
                    CurrentWaypoint = null;
                }
            }
        }
    }
}
