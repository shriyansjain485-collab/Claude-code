// All build dimensions in one place (feet unless noted). Mirrored by the BuildSettings ScriptableObject in Unity.
namespace PiyaElite.Core.Build
{
    public sealed class BuildConfig
    {
        // --- from index.html
        public double CeilingFt = 9.3;          // CEIL: clear ceiling height
        public double FloorToFloorFt = 9.84;    // FH
        public double EyeFt = 5.3;              // EYE
        public double TourEyeFt = 5.0;          // tour camera height
        public double PlinthFt = 2.0;           // ground floor sits 2 ft above grade (GY = -(FLOOR*FH + 2))
        public int TowerFloors = 13;            // NF: floors 1..12 are flats, 13 = roof
        public int DefaultFloorEven = 6;        // FLOOR when parity is even
        public int DefaultFloorOdd = 7;         // FLOOR when parity is odd
        public uint Seed = 0x5eed1a;            // fixed random seed (same as the web version)

        // --- openings
        public double WindowSillFt = 2.55;
        public double WindowHeadFt = 7.2;
        public double SlideHeadFt = 8.4;
        public double DoorHeightFt = 7.0;
        public double MainDoorHeightFt = 7.6;
        public double DoorOpenDeg = 78;
        public double RailHeightFt = 3.4;

        // --- finishes and details
        public double SkirtingFt = 0.38;
        public double FloorFinishDepthFt = 0.3;
        public double SlabThicknessFt = 0.54;
        public double BathTileHeightFt = 7.0;
        public double BathTileBorderFt = 0.25;
        public double CorniceFt = 0.35;
        public double FalseCeilingDropFt = 0.75;
        public double SwitchHeightFt = 4.0;
        public double SocketHeightFt = 1.0;
        public double AcHeightFt = 7.6;

        // --- site
        public double SiteScaleFeetPerUnit = 3.281;   // site.json units are metres on the drawing
        public double NearTreeRadiusFt = 330;         // closer trees get the detailed LOD model
        public int RingTreeCount = 900;
        public int ForestTreeCount = 45;

        public int FloorFor(string parity) => parity == "odd" ? DefaultFloorOdd : DefaultFloorEven;
    }
}
