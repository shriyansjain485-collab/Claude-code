using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Wanderfield
{
    /// <summary>Everything needed to build one terrain tile, computed off the main thread.</summary>
    public sealed class ChunkData
    {
        public int cx, cz, generation;
        public float[,] heights;
        public float[,,] alpha;
        public int[][,] details;
        public TreeInstance[] trees;
        public LandmarkPlan landmark;
        public readonly List<Vector3d> relics = new List<Vector3d>();
        public Exception error;
    }

    public struct Vector3d
    {
        public double x, z; public float y;
        public Vector3d(double x, float y, double z) { this.x = x; this.y = y; this.z = z; }
    }

    /// <summary>
    /// Streams an endless grid of Unity Terrain tiles around the player. Heights, splat maps,
    /// grass and tree placement are computed on worker threads; one tile is applied per frame.
    /// </summary>
    public sealed class TerrainStreamer : MonoBehaviour
    {
        public const int Size = WorldGen.ChunkSize;
        const int HRes = Size + 1;      // 1 m heightmap spacing
        const int ARes = 256;           // 1 m splat texels
        const int DRes = 128;           // 2 m grass cells
        const int Layers = 8;

        public int viewRadius = 2;
        public float treeDistance = 650f;
        public float grassDistance = 110f;

        sealed class Chunk
        {
            public GameObject go;
            public Terrain terrain;
            public TerrainData data;
            public Landmark landmark;
            public readonly List<Relic> relics = new List<Relic>();
        }

        readonly Dictionary<Vector2Int, Chunk> chunks = new Dictionary<Vector2Int, Chunk>();
        readonly HashSet<Vector2Int> pending = new HashSet<Vector2Int>();
        readonly ConcurrentQueue<ChunkData> ready = new ConcurrentQueue<ChunkData>();
        readonly List<Vector2Int> wanted = new List<Vector2Int>();
        int generation;
        Library lib;
        WanderfieldWorld world;

        public readonly List<Landmark> ActiveLandmarks = new List<Landmark>();
        public readonly List<Relic> ActiveRelics = new List<Relic>();

        public void Init(WanderfieldWorld w, Library library) { world = w; lib = library; }

        public void Clear()
        {
            generation++;
            pending.Clear();
            while (ready.TryDequeue(out _)) { }
            foreach (var c in chunks.Values) DestroyChunk(c);
            chunks.Clear();
            ActiveLandmarks.Clear();
            ActiveRelics.Clear();
        }

        public bool IsLoaded(double wx, double wz)
        {
            var k = new Vector2Int((int)Math.Floor(wx / Size), (int)Math.Floor(wz / Size));
            return chunks.ContainsKey(k);
        }

        public int LoadedCount => chunks.Count;

        /// <summary>Move every tile by delta (floating-origin shift).</summary>
        public void Shift(Vector3 delta)
        {
            foreach (var c in chunks.Values) c.go.transform.position += delta;
        }

        public void Tick(double px, double pz)
        {
            int pcx = (int)Math.Floor(px / Size), pcz = (int)Math.Floor(pz / Size);

            // queue missing tiles, nearest first, a few at a time
            wanted.Clear();
            for (int dz = -viewRadius; dz <= viewRadius; dz++)
                for (int dx = -viewRadius; dx <= viewRadius; dx++)
                {
                    var k = new Vector2Int(pcx + dx, pcz + dz);
                    if (!chunks.ContainsKey(k) && !pending.Contains(k)) wanted.Add(k);
                }
            wanted.Sort((a, b) => ((a.x - pcx) * (a.x - pcx) + (a.y - pcz) * (a.y - pcz)).CompareTo((b.x - pcx) * (b.x - pcx) + (b.y - pcz) * (b.y - pcz)));
            int maxJobs = Mathf.Max(2, SystemInfo.processorCount - 1);
            foreach (var k in wanted)
            {
                if (pending.Count >= maxJobs) break;
                pending.Add(k);
                int gen = generation, cx = k.x, cz = k.y;
                Task.Run(() =>
                {
                    ChunkData d;
                    try { d = Build(cx, cz); }
                    catch (Exception e) { d = new ChunkData { cx = cx, cz = cz, error = e }; }
                    d.generation = gen;
                    ready.Enqueue(d);
                });
            }

            // apply at most one finished tile per frame to keep frame times smooth
            if (ready.TryDequeue(out var data))
            {
                var key = new Vector2Int(data.cx, data.cz);
                if (data.generation == generation)
                {
                    pending.Remove(key);
                    if (data.error != null) Debug.LogException(data.error);
                    else if (!chunks.ContainsKey(key)) Apply(data);
                }
            }

            // unload far tiles
            List<Vector2Int> drop = null;
            foreach (var kv in chunks)
                if (Mathf.Abs(kv.Key.x - pcx) > viewRadius + 1 || Mathf.Abs(kv.Key.y - pcz) > viewRadius + 1)
                    (drop ??= new List<Vector2Int>()).Add(kv.Key);
            if (drop != null)
            {
                foreach (var k in drop) { DestroyChunk(chunks[k]); chunks.Remove(k); }
                Terrain.SetConnectivityDirty();
            }
        }

        void DestroyChunk(Chunk c)
        {
            if (c.landmark != null) ActiveLandmarks.Remove(c.landmark);
            foreach (var r in c.relics) if (r != null) ActiveRelics.Remove(r);
            if (c.go != null) Destroy(c.go);
            if (c.data != null) Destroy(c.data);
        }

        // ------------------------------------------------------------------ main thread: build the Terrain

        void Apply(ChunkData d)
        {
            float range = WorldGen.MaxHeight - WorldGen.MinHeight;
            var td = new TerrainData { name = "Chunk " + d.cx + "," + d.cz };
            td.heightmapResolution = HRes;
            td.alphamapResolution = ARes;
            td.baseMapResolution = 512;
            td.SetDetailResolution(DRes, 16);
#if UNITY_2022_2_OR_NEWER
            td.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
#endif
            td.size = new Vector3(Size, range, Size);
            td.SetHeights(0, 0, d.heights);
            td.terrainLayers = lib.layers;
            td.SetAlphamaps(0, 0, d.alpha);
            td.detailPrototypes = lib.details;
            for (int i = 0; i < d.details.Length; i++) td.SetDetailLayer(0, 0, i, d.details[i]);
            td.wavingGrassAmount = 0.35f;
            td.wavingGrassSpeed = 0.45f;
            td.wavingGrassStrength = 0.4f;
            td.wavingGrassTint = new Color(0.9f, 0.95f, 0.8f);
            td.treePrototypes = lib.trees;
            td.SetTreeInstances(d.trees, true);

            var go = Terrain.CreateTerrainGameObject(td);
            go.name = td.name;
            go.transform.SetParent(world.WorldRoot, false);
            go.transform.position = world.ToLocal(d.cx * (double)Size, WorldGen.MinHeight, d.cz * (double)Size);
            var t = go.GetComponent<Terrain>();
            if (lib.terrainMaterial != null) t.materialTemplate = lib.terrainMaterial;
            t.heightmapPixelError = 4f;
            t.basemapDistance = 350f;
            t.treeDistance = treeDistance;
            t.treeBillboardDistance = treeDistance;
            t.treeMaximumFullLODCount = 5000;
            t.detailObjectDistance = grassDistance;
            t.detailObjectDensity = 1f;
            t.drawInstanced = true;
            t.allowAutoConnect = true;
            t.groupingID = 4242;
            t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

            var c = new Chunk { go = go, terrain = t, data = td };
            chunks[new Vector2Int(d.cx, d.cz)] = c;

            if (d.landmark != null)
            {
                var lm = Landmarks.Build(d.landmark, go.transform, lib, world);
                c.landmark = lm;
                ActiveLandmarks.Add(lm);
            }
            for (int i = 0; i < d.relics.Count; i++)
            {
                string id = "r" + d.cx + "," + d.cz + "#" + i;
                if (world.HasRelic(id)) continue;
                var r = Landmarks.BuildRelic(id, d.relics[i], go.transform, lib, world);
                c.relics.Add(r);
                ActiveRelics.Add(r);
            }
            Terrain.SetConnectivityDirty();
        }

        public void ForgetRelic(Relic r) { ActiveRelics.Remove(r); }

        // ------------------------------------------------------------------ worker thread: pure data

        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }

        public static ChunkData Build(int cx, int cz)
        {
            var d = new ChunkData { cx = cx, cz = cz };
            double x0 = cx * (double)Size, z0 = cz * (double)Size;
            float range = WorldGen.MaxHeight - WorldGen.MinHeight;
            var lm = WorldGen.PlanLandmark(cx, cz);
            d.landmark = lm;

            // heights + per-vertex biome/temperature
            var hm = new float[HRes * HRes];
            var bio = new byte[HRes * HRes];
            var tmp = new float[HRes * HRes];
            var heights = new float[HRes, HRes];
            for (int z = 0; z < HRes; z++)
                for (int x = 0; x < HRes; x++)
                {
                    double wx = x0 + x, wz = z0 + z;
                    var s = WorldGen.At(wx, wz);
                    float h = WorldGen.HeightFrom(s, wx, wz);
                    if (lm != null)
                    {
                        float dist = (float)Math.Sqrt((wx - lm.x) * (wx - lm.x) + (wz - lm.z) * (wz - lm.z));
                        if (dist < lm.radius * 1.6f) h = Mathf.Lerp(h, lm.height, Smooth(lm.radius * 1.6f, lm.radius * 0.8f, dist));
                    }
                    int i = z * HRes + x;
                    hm[i] = h; bio[i] = (byte)s.b; tmp[i] = s.t;
                    heights[z, x] = (h - WorldGen.MinHeight) / range;
                }
            d.heights = heights;

            float Slope(int x, int z)
            {
                int xl = Math.Max(0, x - 1), xr = Math.Min(HRes - 1, x + 1), zd = Math.Max(0, z - 1), zu = Math.Min(HRes - 1, z + 1);
                float dx = (hm[z * HRes + xr] - hm[z * HRes + xl]) / (xr - xl);
                float dz = (hm[zu * HRes + x] - hm[zd * HRes + x]) / (zu - zd);
                return Mathf.Sqrt(dx * dx + dz * dz);
            }

            // splat weights
            var w = new float[ARes, ARes, Layers];
            var tmpW = new float[Layers];
            for (int z = 0; z < ARes; z++)
                for (int x = 0; x < ARes; x++)
                {
                    int i = z * HRes + x;
                    var b = (Biome)bio[i];
                    float h = hm[i], t = tmp[i], slope = Slope(x, z);
                    Array.Clear(tmpW, 0, Layers);
                    float patch = WorldGen.H((int)(x0 + x) >> 3, (int)(z0 + z) >> 3, 41);
                    switch (b)
                    {
                        case Biome.Deep: case Biome.Ocean: tmpW[Library.LSand] = 0.6f; tmpW[Library.LMud] = 0.4f; break;
                        case Biome.Shallow: case Biome.Beach: tmpW[Library.LSand] = 1f; break;
                        case Biome.River: tmpW[Library.LMud] = 0.6f; tmpW[Library.LSand] = 0.4f; break;
                        case Biome.Meadow: tmpW[Library.LGrass] = 1f; tmpW[Library.LDry] = t > 0.05f ? 0.35f : 0.1f * patch; break;
                        case Biome.Forest: tmpW[Library.LForest] = 0.75f; tmpW[Library.LGrass] = 0.25f + 0.3f * patch; break;
                        case Biome.Taiga: tmpW[Library.LForest] = 0.6f; tmpW[Library.LSnow] = t < -0.3f ? 0.7f : 0.25f; break;
                        case Biome.Tundra: tmpW[Library.LSnow] = 1f; tmpW[Library.LRock] = 0.1f * patch; break;
                        case Biome.Desert: tmpW[Library.LDesert] = 1f; break;
                        case Biome.Savanna: tmpW[Library.LDry] = 1f; tmpW[Library.LGrass] = 0.2f * patch; break;
                        case Biome.Marsh: tmpW[Library.LMud] = 0.55f; tmpW[Library.LGrass] = 0.45f; break;
                        case Biome.Highlands: tmpW[Library.LRock] = 0.6f; if (t < -0.25f) tmpW[Library.LSnow] = 0.5f; else tmpW[Library.LGrass] = 0.35f + 0.2f * patch; break;
                        case Biome.Summit: tmpW[Library.LSnow] = 1f; break;
                        default: tmpW[Library.LForest] = 0.55f; tmpW[Library.LGrass] = 0.45f; break; // jungle
                    }
                    // shorelines
                    if (h < 2.4f && h > -1.5f && b != Biome.Desert && b != Biome.Tundra)
                    {
                        float k = Smooth(2.4f, 1.0f, h);
                        for (int l = 0; l < Layers; l++) tmpW[l] *= 1f - k;
                        tmpW[b == Biome.River || b == Biome.Marsh ? Library.LMud : Library.LSand] += k;
                    }
                    // snow line
                    float snow = Smooth(250f, 300f, h + patch * 40f);
                    if (snow > 0) { for (int l = 0; l < Layers; l++) tmpW[l] *= 1f - snow; tmpW[Library.LSnow] += snow; }
                    // cliffs
                    float rock = Smooth(0.6f, 1.05f, slope);
                    if (rock > 0) { for (int l = 0; l < Layers; l++) tmpW[l] *= 1f - rock; tmpW[Library.LRock] += rock; }
                    float sum = 0; for (int l = 0; l < Layers; l++) sum += tmpW[l];
                    if (sum <= 0) { tmpW[Library.LGrass] = 1; sum = 1; }
                    for (int l = 0; l < Layers; l++) w[z, x, l] = tmpW[l] / sum;
                }
            // soften biome borders with one box blur pass
            var alpha = new float[ARes, ARes, Layers];
            for (int z = 0; z < ARes; z++)
                for (int x = 0; x < ARes; x++)
                {
                    int n = 0;
                    for (int dz = -1; dz <= 1; dz++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int xx = x + dx, zz = z + dz;
                            if (xx < 0 || zz < 0 || xx >= ARes || zz >= ARes) continue;
                            n++;
                            for (int l = 0; l < Layers; l++) alpha[z, x, l] += w[zz, xx, l];
                        }
                    for (int l = 0; l < Layers; l++) alpha[z, x, l] /= n;
                }
            d.alpha = alpha;

            // grass and flowers (2 m cells)
            d.details = new int[4][,];
            for (int k = 0; k < 4; k++) d.details[k] = new int[DRes, DRes];
            for (int z = 0; z < DRes; z++)
                for (int x = 0; x < DRes; x++)
                {
                    int hx = x * 2 + 1, hz = z * 2 + 1, i = hz * HRes + hx;
                    float h = hm[i];
                    if (h < 0.8f || Slope(hx, hz) > 0.7f) continue;
                    if (lm != null)
                    {
                        double ddx = x0 + hx - lm.x, ddz = z0 + hz - lm.z;
                        if (ddx * ddx + ddz * ddz < lm.radius * lm.radius * 0.35) continue;
                    }
                    int gx = (int)(x0 / 2) + x, gz = (int)(z0 / 2) + z;
                    float r = WorldGen.H(gx, gz, 61);
                    float clump = WorldGen.H(gx >> 3, gz >> 3, 62);
                    var b = (Biome)bio[i];
                    if (h > 270f) continue;
                    switch (b)
                    {
                        case Biome.Meadow:
                            d.details[Library.DGrass][z, x] = 7 + (int)(clump * 6);
                            if (r < 0.05f) d.details[clump < 0.5f ? Library.DFlowerA : Library.DFlowerB][z, x] = 2;
                            break;
                        case Biome.Forest: d.details[Library.DGrass][z, x] = (int)(clump * 6); break;
                        case Biome.Jungle: d.details[Library.DGrass][z, x] = 3 + (int)(clump * 4); break;
                        case Biome.Savanna:
                            d.details[Library.DDry][z, x] = 6 + (int)(clump * 6);
                            if (r < 0.015f) d.details[Library.DFlowerA][z, x] = 1;
                            break;
                        case Biome.Marsh: d.details[Library.DGrass][z, x] = 5 + (int)(clump * 5); break;
                        case Biome.Taiga: d.details[Library.DGrass][z, x] = (int)(clump * 3); break;
                        case Biome.Highlands: if (tmp[i] > -0.25f) d.details[Library.DGrass][z, x] = (int)(clump * 4); break;
                    }
                }

            // trees, bushes and rocks on a 4 m grid
            var trees = new List<TreeInstance>();
            const int cellsPer = Size / 4;
            for (int j = 0; j < cellsPer; j++)
                for (int i2 = 0; i2 < cellsPer; i2++)
                {
                    int gx = cx * cellsPer + i2, gz = cz * cellsPer + j;
                    float jx = WorldGen.H(gx, gz, 13) * 3f + 0.5f, jz = WorldGen.H(gx, gz, 14) * 3f + 0.5f;
                    int hx = Mathf.Clamp((int)(i2 * 4 + jx), 0, HRes - 1), hz = Mathf.Clamp((int)(j * 4 + jz), 0, HRes - 1);
                    int idx = hz * HRes + hx;
                    float h = hm[idx];
                    if (h < 0.6f) continue;
                    if (lm != null)
                    {
                        double ddx = x0 + hx - lm.x, ddz = z0 + hz - lm.z;
                        if (ddx * ddx + ddz * ddz < (lm.radius + 4) * (lm.radius + 4)) continue;
                    }
                    var b = (Biome)bio[idx];
                    float r = WorldGen.H(gx, gz, 11), r2 = WorldGen.H(gx, gz, 12), t = tmp[idx];
                    int proto = PickTree(b, r, r2, t, out bool isRock);
                    if (proto < 0) continue;
                    if (Slope(hx, hz) > (isRock ? 1.2f : 0.75f)) continue;
                    float scale = 0.8f + WorldGen.H(gx, gz, 15) * 0.5f;
                    float tint = 0.85f + WorldGen.H(gx, gz, 16) * 0.15f;
                    trees.Add(new TreeInstance
                    {
                        prototypeIndex = proto,
                        position = new Vector3(hx / (float)(HRes - 1), (h - WorldGen.MinHeight) / range, hz / (float)(HRes - 1)),
                        widthScale = scale * (0.9f + WorldGen.H(gx, gz, 17) * 0.2f),
                        heightScale = scale,
                        rotation = WorldGen.H(gx, gz, 18) * Mathf.PI * 2f,
                        color = new Color(tint, tint, tint, 1f),
                        lightmapColor = Color.white
                    });
                }
            d.trees = trees.ToArray();

            // relics
            var rx = new double[2]; var rz = new double[2];
            int nr = WorldGen.PlanRelics(cx, cz, rx, rz);
            for (int k = 0; k < nr; k++)
            {
                int hx = Mathf.Clamp((int)(rx[k] - x0), 1, HRes - 2), hz = Mathf.Clamp((int)(rz[k] - z0), 1, HRes - 2);
                float h = hm[hz * HRes + hx];
                if (h < 1f || Slope(hx, hz) > 0.6f) continue;
                d.relics.Add(new Vector3d(x0 + hx, h, z0 + hz));
            }
            return d;
        }

        // prototype groups are fixed by Library's build order
        static readonly int[] Oak = { 0, 1, 2 }, Autumn = { 3, 4 }, Pine = { 5, 6, 7 }, PineSnow = { 8, 9 }, Palm = { 10, 11 },
            Acacia = { 12, 13 }, Jungle = { 14, 15 }, Dead = { 16 }, Cactus = { 17, 18 }, Bush = { 19, 20 }, Rock = { 21, 22 },
            Boulder = { 23, 24 }, RockSnow = { 25 };

        static int Pick(int[] g, float r) => g[Math.Min(g.Length - 1, (int)(r * g.Length))];

        static int PickTree(Biome b, float r, float r2, float t, out bool isRock)
        {
            isRock = false;
            float r3 = (r2 * 7.31f) % 1f;
            switch (b)
            {
                case Biome.Meadow:
                    if (r < 0.02f) return r2 < 0.8f ? Pick(Oak, r3) : Pick(Bush, r3);
                    if (r < 0.028f) return Pick(Bush, r3);
                    if (r < 0.033f) { isRock = true; return Pick(Rock, r3); }
                    return -1;
                case Biome.Forest:
                    if (r < 0.22f) return r2 < 0.1f ? Autumn[0] : r2 < 0.17f ? Autumn[1] : r2 < 0.34f ? Pick(Pine, r3) : Pick(Oak, r3);
                    if (r < 0.26f) return Pick(Bush, r3);
                    if (r < 0.27f) { isRock = true; return Pick(Rock, r3); }
                    return -1;
                case Biome.Taiga:
                    if (r < 0.22f) return t < -0.3f ? Pick(PineSnow, r3) : Pick(Pine, r3);
                    if (r < 0.24f) { isRock = true; return Pick(Rock, r3); }
                    return -1;
                case Biome.Tundra:
                    if (r < 0.018f) return Pick(PineSnow, r3);
                    if (r < 0.03f) { isRock = true; return RockSnow[0]; }
                    return -1;
                case Biome.Desert:
                    if (r < 0.011f) return Pick(Cactus, r3);
                    if (r < 0.017f) { isRock = true; return Pick(Rock, r3); }
                    if (r < 0.019f) { isRock = true; return Pick(Boulder, r3); }
                    if (r < 0.021f) return Dead[0];
                    return -1;
                case Biome.Savanna:
                    if (r < 0.014f) return Pick(Acacia, r3);
                    if (r < 0.019f) { isRock = true; return Pick(Rock, r3); }
                    if (r < 0.023f) return Pick(Bush, r3);
                    return -1;
                case Biome.Jungle:
                    if (r < 0.2f) return r2 < 0.6f ? Pick(Jungle, r3) : r2 < 0.8f ? Pick(Palm, r3) : Pick(Oak, r3);
                    if (r < 0.28f) return Pick(Bush, r3);
                    return -1;
                case Biome.Marsh:
                    if (r < 0.04f) return Dead[0];
                    if (r < 0.065f) return Oak[2];
                    if (r < 0.1f) return Pick(Bush, r3);
                    return -1;
                case Biome.Beach:
                    if (r < 0.018f && t > -0.05f) return Pick(Palm, r3);
                    if (r < 0.024f) { isRock = true; return Pick(Rock, r3); }
                    return -1;
                case Biome.Highlands:
                    if (r < 0.04f) { isRock = true; return Pick(Boulder, r3); }
                    if (r < 0.065f && t > -0.3f) return Pick(Pine, r3);
                    if (r < 0.09f) { isRock = true; return Pick(Rock, r3); }
                    return -1;
                case Biome.Summit:
                    if (r < 0.02f) { isRock = true; return RockSnow[0]; }
                    return -1;
            }
            return -1;
        }
    }
}
