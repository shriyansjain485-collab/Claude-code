using System.Collections.Generic;
using UnityEngine;

namespace Wanderfield
{
    /// <summary>
    /// Creates every shared asset once at startup: terrain layers, grass, tree prototypes and
    /// building materials. Optional inspector overrides let you drop in your own art.
    /// </summary>
    public sealed class Library
    {
        // terrain layer indices
        public const int LGrass = 0, LForest = 1, LSand = 2, LRock = 3, LSnow = 4, LDry = 5, LDesert = 6, LMud = 7;
        // detail indices
        public const int DGrass = 0, DDry = 1, DFlowerA = 2, DFlowerB = 3;

        public TerrainLayer[] layers;
        public DetailPrototype[] details;
        public TreePrototype[] trees;
        public Material terrainMaterial;

        // tree prototype index groups
        public int[] oak, oakAutumn, conifer, coniferSnow, palm, acacia, jungle, dead, cactus, bush, rock, boulder, rockSnow;

        public Material stone, mossyStone, sandstone, planks, thatch, canvas, plaster, redPaint, whitePaint, darkWood, rockMat, rockSnowMat;
        public Material water, crystal, windowGlow, lamp, fireMat, dropMat, snowMat, ember;
        public Mesh crystalMesh, obeliskMesh, hullMesh, tentMesh, roofMesh;
        public Mesh[] rockMeshes;
        public Texture2D softDot;

        Transform prefabRoot;
        readonly List<TreePrototype> treeList = new List<TreePrototype>();

        public Library(Transform parent, int textureSize, TerrainLayer[] layerOverrides, GameObject[] treeOverrides)
        {
            // A parking spot far below the world for prefab templates the terrain instancer reads from.
            prefabRoot = new GameObject("Wanderfield Prefab Templates").transform;
            prefabRoot.SetParent(parent, false);
            prefabRoot.position = new Vector3(0, -20000, 0);

            BuildTerrainLayers(textureSize, layerOverrides);
            BuildDetails();
            BuildMaterials();
            BuildTrees(treeOverrides);
            terrainMaterial = Mats.TerrainMaterial();
        }

        void BuildTerrainLayers(int size, TerrainLayer[] overrides)
        {
            var kinds = new[]
            {
                ProceduralTextures.Ground.Grass, ProceduralTextures.Ground.ForestFloor, ProceduralTextures.Ground.Sand,
                ProceduralTextures.Ground.Rock, ProceduralTextures.Ground.Snow, ProceduralTextures.Ground.DryGrass,
                ProceduralTextures.Ground.DesertSand, ProceduralTextures.Ground.Mud
            };
            float[] tiles = { 7f, 6f, 5f, 9f, 8f, 7f, 9f, 5f };
            float[] smooth = { 0.08f, 0.06f, 0.12f, 0.18f, 0.45f, 0.06f, 0.1f, 0.5f };
            layers = new TerrainLayer[kinds.Length];
            for (int i = 0; i < kinds.Length; i++)
            {
                if (overrides != null && i < overrides.Length && overrides[i] != null) { layers[i] = overrides[i]; continue; }
                ProceduralTextures.TerrainLayer(kinds[i], size, out var alb, out var nrm);
                layers[i] = new TerrainLayer
                {
                    name = kinds[i].ToString(),
                    diffuseTexture = alb,
                    normalMapTexture = nrm,
                    normalScale = 1f,
                    tileSize = new Vector2(tiles[i], tiles[i]),
                    smoothness = smooth[i],
                    metallic = 0f
                };
            }
        }

        void BuildDetails()
        {
            DetailPrototype Grass(Texture2D tex, Color healthy, Color dry, float minH, float maxH, float minW, float maxW)
            {
                return new DetailPrototype
                {
                    prototypeTexture = tex,
                    usePrototypeMesh = false,
                    renderMode = DetailRenderMode.Grass,
                    healthyColor = healthy,
                    dryColor = dry,
                    minHeight = minH, maxHeight = maxH,
                    minWidth = minW, maxWidth = maxW,
                    noiseSpread = 0.35f
                };
            }
            var g = ProceduralTextures.GrassBlades(128, 5, Color.white, false);
            var fa = ProceduralTextures.GrassBlades(128, 6, new Color(0.98f, 0.86f, 0.3f), true);
            var fb = ProceduralTextures.GrassBlades(128, 7, new Color(0.66f, 0.44f, 0.9f), true);
            details = new[]
            {
                Grass(g, new Color(0.47f, 0.66f, 0.30f), new Color(0.62f, 0.66f, 0.32f), 0.45f, 0.95f, 0.6f, 1.1f),
                Grass(g, new Color(0.80f, 0.70f, 0.42f), new Color(0.70f, 0.58f, 0.34f), 0.5f, 1.1f, 0.6f, 1.1f),
                Grass(fa, new Color(0.9f, 0.95f, 0.85f), new Color(0.95f, 0.9f, 0.8f), 0.4f, 0.7f, 0.5f, 0.8f),
                Grass(fb, new Color(0.9f, 0.95f, 0.85f), new Color(0.95f, 0.9f, 0.8f), 0.4f, 0.7f, 0.5f, 0.8f)
            };
        }

        void BuildMaterials()
        {
            const int S = 256;
            Material B(ProceduralTextures.Build k, Color tint, float smooth = 0.12f)
            {
                ProceduralTextures.Building(k, S, out var a, out var n);
                return Mats.Lit(k.ToString(), a, tint, smooth, n);
            }
            stone = B(ProceduralTextures.Build.StoneBrick, Color.white);
            mossyStone = B(ProceduralTextures.Build.MossyStone, Color.white);
            sandstone = B(ProceduralTextures.Build.Sandstone, Color.white);
            planks = B(ProceduralTextures.Build.Planks, Color.white, 0.2f);
            darkWood = B(ProceduralTextures.Build.Planks, new Color(0.55f, 0.48f, 0.42f), 0.15f);
            thatch = B(ProceduralTextures.Build.Thatch, Color.white, 0.05f);
            canvas = B(ProceduralTextures.Build.Canvas, Color.white, 0.05f);
            plaster = B(ProceduralTextures.Build.Plaster, Color.white, 0.1f);
            redPaint = B(ProceduralTextures.Build.RedPaint, Color.white, 0.35f);
            whitePaint = B(ProceduralTextures.Build.WhitePaint, Color.white, 0.35f);

            ProceduralTextures.TerrainLayer(ProceduralTextures.Ground.Rock, S, out var ra, out var rn);
            rockMat = Mats.Lit("Rock", ra, Color.white, 0.2f, rn, 1.2f);
            rockSnowMat = Mats.Lit("RockSnow", ra, new Color(1.25f, 1.3f, 1.4f), 0.35f, rn, 0.8f);

            water = Mats.Water(ProceduralTextures.WaterNormal(256));
            crystal = Mats.Emissive("Crystal", new Color(0.3f, 0.95f, 0.9f), new Color(0.4f, 2.6f, 2.4f));
            windowGlow = Mats.Emissive("Window", new Color(0.9f, 0.7f, 0.35f), new Color(2.4f, 1.4f, 0.5f));
            lamp = Mats.Emissive("Lamp", new Color(1f, 0.9f, 0.6f), new Color(5f, 4f, 2.2f));
            ember = Mats.Emissive("Ember", new Color(0.4f, 0.1f, 0.05f), new Color(2.5f, 0.6f, 0.1f));

            softDot = ProceduralTextures.SoftDot(64);
            fireMat = Mats.Particle("Fire", softDot, true);
            dropMat = Mats.Particle("Rain", softDot, false);
            snowMat = Mats.Particle("Snow", softDot, false);

            crystalMesh = ProceduralMeshes.Crystal();
            obeliskMesh = ProceduralMeshes.Obelisk();
            hullMesh = ProceduralMeshes.Hull();
            tentMesh = ProceduralMeshes.TentMesh();
            roofMesh = ProceduralMeshes.RoofMesh(5.2f, 4.2f, 2.2f);
            rockMeshes = new[]
            {
                ProceduralMeshes.Rock(11, new Vector3(0.9f, 0.6f, 1f)),
                ProceduralMeshes.Rock(12, new Vector3(1.1f, 0.8f, 0.9f)),
                ProceduralMeshes.Rock(13, new Vector3(0.7f, 1.0f, 0.8f))
            };
        }

        int AddTree(string name, Mesh mesh, Material[] mats, float radius, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(prefabRoot, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            var cap = go.AddComponent<CapsuleCollider>();
            cap.radius = radius;
            cap.height = height;
            cap.center = new Vector3(0, height * 0.5f, 0);
            treeList.Add(new TreePrototype { prefab = go, bendFactor = 0f });
            return treeList.Count - 1;
        }

        int AddOverride(GameObject prefab)
        {
            treeList.Add(new TreePrototype { prefab = prefab, bendFactor = 0f });
            return treeList.Count - 1;
        }

        void BuildTrees(GameObject[] overrides)
        {
            ProceduralTextures.Bark(256, out var barkA, out var barkN);
            ProceduralTextures.Bark(256, out var paleA, out var paleN, true);
            var bark = Mats.Lit("Bark", barkA, Color.white, 0.1f, barkN, 1.3f);
            var paleBark = Mats.Lit("BarkPale", paleA, Color.white, 0.1f, paleN, 1.3f);
            var palmBark = Mats.Lit("PalmBark", paleA, new Color(0.85f, 0.72f, 0.55f), 0.1f, paleN, 1.5f);

            Material Leaf(string n, Color dark, Color light, int seed) =>
                Mats.Lit(n, ProceduralTextures.Leaves(256, dark, light, seed, n), Color.white, 0.25f, null, 1f, true);

            var leafGreen = Leaf("LeafGreen", new Color(0.13f, 0.30f, 0.10f), new Color(0.38f, 0.58f, 0.20f), 21);
            var leafDeep = Leaf("LeafDeep", new Color(0.09f, 0.24f, 0.10f), new Color(0.25f, 0.46f, 0.18f), 22);
            var leafAutumn = Leaf("LeafAutumn", new Color(0.45f, 0.13f, 0.05f), new Color(0.92f, 0.48f, 0.12f), 23);
            var leafGold = Leaf("LeafGold", new Color(0.45f, 0.32f, 0.06f), new Color(0.92f, 0.76f, 0.22f), 24);
            var leafJungle = Leaf("LeafJungle", new Color(0.05f, 0.24f, 0.10f), new Color(0.22f, 0.52f, 0.20f), 25);
            var leafAcacia = Leaf("LeafAcacia", new Color(0.22f, 0.30f, 0.10f), new Color(0.52f, 0.60f, 0.24f), 26);
            var needles = Mats.Lit("Needles", ProceduralTextures.Needles(256, new Color(0.07f, 0.20f, 0.13f), new Color(0.20f, 0.38f, 0.22f), false, "Needles"), Color.white, 0.15f, null, 1f, true);
            var needlesSnow = Mats.Lit("NeedlesSnow", ProceduralTextures.Needles(256, new Color(0.09f, 0.22f, 0.16f), new Color(0.22f, 0.40f, 0.26f), true, "NeedlesSnow"), Color.white, 0.3f, null, 1f, true);
            var frond = Mats.Lit("Frond", ProceduralTextures.Frond(256), Color.white, 0.3f, null, 1f, true);
            ProceduralTextures.Building(ProceduralTextures.Build.Cactus, 128, out var ca, out var cn);
            var cactusMat = Mats.Lit("Cactus", ca, Color.white, 0.25f, cn);

            int[] Group(GameObject[] ov, int start, int count, System.Func<int, int> make)
            {
                var ids = new int[count];
                for (int i = 0; i < count; i++)
                {
                    int k = start + i;
                    ids[i] = ov != null && k < ov.Length && ov[k] != null ? AddOverride(ov[k]) : make(i);
                }
                return ids;
            }

            oak = Group(overrides, 0, 3, i => AddTree("Oak" + i, ProceduralMeshes.Broadleaf(100 + i), new[] { bark, i == 2 ? leafDeep : leafGreen }, 0.4f, 6f));
            oakAutumn = Group(overrides, 3, 2, i => AddTree("OakAutumn" + i, ProceduralMeshes.Broadleaf(110 + i, 0.95f), new[] { bark, i == 0 ? leafAutumn : leafGold }, 0.4f, 6f));
            conifer = Group(overrides, 5, 3, i => AddTree("Pine" + i, ProceduralMeshes.Conifer(200 + i), new[] { bark, needles }, 0.4f, 10f));
            coniferSnow = Group(overrides, 8, 2, i => AddTree("PineSnow" + i, ProceduralMeshes.Conifer(210 + i, 0.85f), new[] { bark, needlesSnow }, 0.35f, 9f));
            palm = Group(overrides, 10, 2, i => AddTree("Palm" + i, ProceduralMeshes.Palm(300 + i), new[] { palmBark, frond }, 0.3f, 7f));
            acacia = Group(overrides, 12, 2, i => AddTree("Acacia" + i, ProceduralMeshes.Acacia(400 + i), new[] { bark, leafAcacia }, 0.32f, 4f));
            jungle = Group(overrides, 14, 2, i => AddTree("Jungle" + i, ProceduralMeshes.JungleTree(500 + i), new[] { bark, leafJungle }, 0.7f, 12f));
            dead = Group(overrides, 16, 1, i => AddTree("Dead" + i, ProceduralMeshes.DeadTree(600 + i), new[] { paleBark }, 0.32f, 5f));
            cactus = Group(overrides, 17, 2, i => AddTree("Cactus" + i, ProceduralMeshes.Cactus(700 + i), new[] { cactusMat }, 0.35f, 3f));
            bush = Group(overrides, 19, 2, i => AddTree("Bush" + i, ProceduralMeshes.Bush(800 + i), new[] { i == 0 ? leafGreen : leafDeep }, 0.6f, 1.2f));
            rock = Group(overrides, 21, 2, i => AddTree("Rock" + i, ProceduralMeshes.Rock(900 + i, new Vector3(0.8f, 0.55f, 0.9f)), new[] { rockMat }, 0.75f, 1f));
            boulder = Group(overrides, 23, 2, i => AddTree("Boulder" + i, ProceduralMeshes.Rock(910 + i, new Vector3(2.4f, 1.7f, 2.1f), 0.32f), new[] { rockMat }, 2f, 3f));
            rockSnow = Group(overrides, 25, 1, i => AddTree("RockSnow" + i, ProceduralMeshes.Rock(920 + i, new Vector3(1.4f, 1f, 1.3f)), new[] { rockSnowMat }, 1.2f, 1.8f));
            trees = treeList.ToArray();
        }

        public static readonly string[] TreeSlotNames =
        {
            "0-2 Oak", "3-4 Autumn oak", "5-7 Pine", "8-9 Snowy pine", "10-11 Palm", "12-13 Acacia", "14-15 Jungle tree",
            "16 Dead tree", "17-18 Cactus", "19-20 Bush", "21-22 Rock", "23-24 Boulder", "25 Snowy rock"
        };
    }
}
