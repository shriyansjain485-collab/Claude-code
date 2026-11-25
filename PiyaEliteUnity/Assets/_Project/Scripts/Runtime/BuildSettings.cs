using PiyaElite.Core.Build;
using UnityEngine;

namespace PiyaElite.Runtime
{
    /// <summary>Editable build dimensions (feet). The Editor builder reads this asset; defaults match index.html.</summary>
    [CreateAssetMenu(menuName = "Piya Elite/Build Settings", fileName = "BuildSettings")]
    public sealed class BuildSettings : ScriptableObject
    {
        [Header("From index.html (feet)")]
        public float ceilingFt = 9.3f;
        public float floorToFloorFt = 9.84f;
        public float eyeFt = 5.3f;
        public float tourEyeFt = 5.0f;
        public float plinthFt = 2f;
        public int towerFloors = 13;
        public int defaultFloorEven = 6;
        public int defaultFloorOdd = 7;
        [Tooltip("Fixed random seed: everything is identical on every build.")]
        public uint seed = 0x5eed1a;

        [Header("Openings (feet)")]
        public float windowSillFt = 2.55f;
        public float windowHeadFt = 7.2f;
        public float slideHeadFt = 8.4f;
        public float doorHeightFt = 7f;
        public float mainDoorHeightFt = 7.6f;
        public float doorOpenDeg = 78f;
        public float railHeightFt = 3.4f;

        [Header("Finishes and details (feet)")]
        public float skirtingFt = 0.38f;
        public float bathTileHeightFt = 7f;
        public float bathTileBorderFt = 0.25f;
        public float corniceFt = 0.35f;
        public float falseCeilingDropFt = 0.75f;
        public float switchHeightFt = 4f;
        public float socketHeightFt = 1f;
        public float acHeightFt = 7.6f;

        [Header("Site")]
        public float nearTreeRadiusFt = 330f;
        public int ringTreeCount = 900;
        public int forestTreeCount = 45;

        [Header("Lightmapping")]
        [Tooltip("Texels per unit for interior static meshes (Phase 2 bake settings override per tier).")]
        public float interiorLightmapScale = 1f;

        public BuildConfig ToConfig() => new BuildConfig
        {
            CeilingFt = ceilingFt, FloorToFloorFt = floorToFloorFt, EyeFt = eyeFt, TourEyeFt = tourEyeFt, PlinthFt = plinthFt,
            TowerFloors = towerFloors, DefaultFloorEven = defaultFloorEven, DefaultFloorOdd = defaultFloorOdd, Seed = seed,
            WindowSillFt = windowSillFt, WindowHeadFt = windowHeadFt, SlideHeadFt = slideHeadFt, DoorHeightFt = doorHeightFt,
            MainDoorHeightFt = mainDoorHeightFt, DoorOpenDeg = doorOpenDeg, RailHeightFt = railHeightFt,
            SkirtingFt = skirtingFt, BathTileHeightFt = bathTileHeightFt, BathTileBorderFt = bathTileBorderFt, CorniceFt = corniceFt,
            FalseCeilingDropFt = falseCeilingDropFt, SwitchHeightFt = switchHeightFt, SocketHeightFt = socketHeightFt, AcHeightFt = acHeightFt,
            NearTreeRadiusFt = nearTreeRadiusFt, RingTreeCount = ringTreeCount, ForestTreeCount = forestTreeCount
        };
    }
}
