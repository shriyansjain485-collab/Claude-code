// Material keys used by the builders, with plain-colour fallbacks (ported from index.html).
// Unity's MaterialLibrary turns each key into a URP Lit material; Phase 2 adds PBR texture sets by the TextureSet name.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace PiyaElite.Core.Build
{
    public sealed class MatDef
    {
        public string Key;
        public uint Color = 0xcccccc;
        public double Rough = 0.8, Metal = 0;
        public uint Emissive = 0; public double EmissiveIntensity = 0;
        public double Opacity = 1;              // < 1 => transparent
        public bool DoubleSided, AlphaClip;
        public string TextureSet;               // e.g. "floor", "marble", "wood", "fabric", "plaster", "leaf"
        public double TileMetres = 1;           // real-world size of one texture repeat
        public MatDef Clone() => (MatDef)MemberwiseClone();
    }

    public static class MaterialCatalog
    {
        static readonly Dictionary<string, MatDef> defs = new Dictionary<string, MatDef>();

        static void D(string key, uint color, double rough = 0.8, double metal = 0, string tex = null, double tile = 1,
                      uint emissive = 0, double ei = 0, double opacity = 1, bool twoSided = false, bool clip = false)
        {
            defs[key] = new MatDef { Key = key, Color = color, Rough = rough, Metal = metal, TextureSet = tex, TileMetres = tile, Emissive = emissive, EmissiveIntensity = ei, Opacity = opacity, DoubleSided = twoSided, AlphaClip = clip };
        }

        static MaterialCatalog()
        {
            // shell
            D("wall", 0xeee6da, .92, 0, "plaster", 2);
            D("ceiling", 0xfbfaf8, 1, 0, "plaster", 2);
            D("falseCeiling", 0xfbfaf7, .95, 0, "plaster", 2);
            D("cornice", 0xf7f4ef, .9);
            D("skirting", 0x4a3628, .5, 0, "wood", 1.8);
            D("glass", 0xa9d4ea, .05, .1, null, 1, 0, 0, .28);
            D("frame", 0x3a3f45, .5, .4);
            D("alu", 0x3a3e43, .32, .75);
            D("ledge", 0xf0ede7, .2, 0, "marble", 1);
            D("graniteSill", 0x2b2b2e, .3);
            D("wallTile", 0xdfe3e2, .3, 0, "tile", .6);
            D("bathWallTile", 0xe6e4df, .2, 0, "tile", .6);
            D("tileBorder", 0xb79c74, .35);
            // floors (floorMat() in index.html)
            D("floorItalianGrey", 0xb8b5ae, .62, 0, "floor", 1.22);
            D("floorItalianBeige", 0xd8c8ae, .62, 0, "floor", 1.22);
            D("floorTile", 0xc9cdd0, .55, 0, "tile", .6);
            D("deck", 0x8a6a50, .75, 0, "deck", 1.2);
            D("slab", 0xd6d0c6, .9);
            // furniture
            D("bed", 0xe9e2d6, .9, 0, "fabric", .3); D("bedTop", 0xffffff, .95, 0, "fabric", .3);
            D("wardrobe", 0xcdb79a, .7, 0, "fluted", .6);
            D("sofaFabric", 0x8f877e, .95, 0, "fabric", .3); D("seat", 0x9c9288, .95, 0, "fabric", .3);
            D("unit", 0x6b4c36, .55, 0, "wood", 1.8); D("counter", 0x4a4f52, .4); D("counterTop", 0x2c2f33, .3);
            D("cushion", 0x9aa8b5, .95, 0, "fabric", .3);
            D("sofaBase", 0x8a837b, .95, 0, "fabric", .3); D("sofaCushion", 0xa39b91, .95, 0, "fabric", .3);
            D("sofaBack", 0x948c83, .95, 0, "fabric", .3); D("sofaArm", 0x8f877e, .95, 0, "fabric", .3);
            D("tvPanel", 0x5a3f2c, .7, 0, "wood", 1.8); D("tvStrip", 0xd8b47a, .5); D("tvBody", 0x111214, .5, .3);
            D("tvScreen", 0x07080a, .15, .3, null, 1, 0x0c1626, .5); D("tvConsole", 0x2e2a27, .5); D("tvLeg", 0xc9a46a, .5);
            D("wood", 0x7a5236, .55, 0, "wood", 1.8); D("woodLight", 0xb08a62, .6, 0, "wood", 1.8);
            D("fabric", 0xcfc4b3, .95, 0, "fabric", .3); D("wicker", 0x7d6a55, .9, 0, "fabric", .3); D("cushionWhite", 0xf1ece2, 1, 0, "fabric", .3);
            D("concrete", 0xb9b5ad, .95, 0, "stone", 1); D("terracotta", 0xb5643c, .85); D("soil", 0x3b2a1e, 1);
            D("leaf0", 0x3f7d3a, .85); D("leaf1", 0x4f9145, .85); D("leaf2", 0x2f6b34, .85); D("leaf3", 0x5d9e4b, .85);
            D("leafCard", 0x6f9a4e, .75, 0, "leaf", 1, 0, 0, 1, true, true);
            D("flower0", 0xe8457a, .7); D("flower1", 0xf4c430, .7); D("flower2", 0xffffff, .7); D("flower3", 0xe0533a, .7); D("flower4", 0xb06bd8, .7);
            D("metal", 0x2c2f33, .4, .6); D("glowWarm", 0xfff2d6, .6, 0, null, 1, 0xffd9a0, 3);
            D("marbleTable", 0xf4f2ee, .25, 0, "marble", 1);
            D("rugGrey", 0x8e9196, 1, 0, "fabric", .3); D("rugSand", 0xd6c4a2, 1, 0, "fabric", .3); D("rugJute", 0xb7996a, 1, 0, "fabric", .3);
            D("rugGreyBorder", 0x636569, 1); D("rugSandBorder", 0x968971, 1); D("rugJuteBorder", 0x806b4a, 1);
            D("bedFrame", 0x5b3e2b, .55, 0, "wood", 1.8); D("mattress", 0xf6f3ee, .95); D("pillow", 0xfbfaf7, 1, 0, "fabric", .3);
            D("bedSide", 0x6b4a33, .5, 0, "wood", 1.8); D("brass", 0xc9a25a, .25, .8);
            D("lampShade", 0xfff4e0, .9, 0, null, 1, 0xffd8a0, 1.3);
            D("curtain", 0xe6dccb, 1, 0, "fabric", .3, 0, 0, 1, true); D("sheer", 0xf8f5ef, 1, 0, null, 1, 0, 0, .5, true);
            D("rod", 0x2c2f33, .4, .6); D("pelmet", 0xf3efe8, .8);
            D("downlight", 0xffffff, .5, 0, null, 1, 0xfff3e2, 2.4);
            // bath + kitchen
            D("ceramic", 0xfdfdfb, .15); D("chrome", 0xdfe3e6, .12, 1); D("showerGlass", 0xcfe8ef, .02, .1, null, 1, 0, 0, .22, true);
            D("black", 0x1d1f22, .35, .5); D("vanityWood", 0x6e4a30, .5, 0, "wood", 1.8); D("mirror", 0xc9d6dc, .03, 1);
            D("led", 0xffffff, .5, 0, null, 1, 0xfff1d6, 2.6); D("stoneDark", 0x5c5f62, .5, 0, "stone", 1); D("quartz", 0xf2f0ec, .18, 0, "marble", 1);
            D("lacquer", 0x3d4246, .4); D("lacquerLight", 0xe9e4da, .35); D("steel", 0xb9bec2, .25, .9, "brushed", .5);
            D("kitchenScreen", 0x0c1830, .3, 0, null, 1, 0x2a6fd6, .8); D("splash", 0xdcd6cc, .15, 0, "tile", .6);
            D("upperCabinet", 0xc69a6c, .5, 0, "wood", 1.8);
            D("towel", 0xf4f1ea, 1, 0, "fabric", .3); D("plasticWhite", 0xeeeeea, .5); D("grille", 0x9a9c9e, .5, .4);
            D("switchPlate", 0xf4f2ee, .4); D("socket", 0xe8e6e2, .45);
            D("acIndoor", 0xf2f2f0, .45); D("acOutdoor", 0xd9d9d6, .5); D("acGrille", 0x3a3c3f, .6, .3);
            // puja
            D("teak", 0x7a4320, .45, 0, "wood", 1.8); D("gold", 0xd4a437, .25, .9); D("jaali", 0x6a4524, .6);
            D("whiteStone", 0xf7f5f0, .3); D("idolSkin", 0x3f6fb5, .45); D("pitambar", 0xf2b705, .4); D("lotus", 0xf08aa8, .5);
            D("marigold", 0xff8c1a, .7); D("flame", 0xffd27a, .5, 0, null, 1, 0xffa53a, 6); D("clay", 0xa8552e, .8); D("red", 0xb3122e, .6);
            D("halo", 0xffe08a, .5, 0, null, 1, 0xffb84a, .5, 1, true); D("bow", 0x7a4a1c, .5);
            // person
            D("skin", 0x8d5f45, .55); D("kurta", 0xb5ab9b, .95, 0, "fabric", .3); D("pant", 0x6b6255, .95, 0, "fabric", .3);
            D("hair", 0x17110d, .7); D("cup", 0xf4f2ee, .25); D("tea", 0x7a4a22, .3); D("shoe", 0x4a3a2e, .6); D("book", 0xb03a2e, .7);
            // doors, cove, chandeliers, art
            D("laminateLight", 0xb48a63, .45, 0, "wood", 1.8); D("laminateDark", 0x5e3e28, .35, 0, "wood", 1.8); D("doorFrame", 0x4a2f1e, .5, 0, "wood", 1.8);
            D("coveStrip", 0xfff2dc, .5, 0, null, 1, 0xffcf8a, 3.5);
            D("chandelierGold", 0xd4af6a, .25, .95); D("crystal", 0xffffff, .02, .1, null, 1, 0xfff0d8, .5, .75); D("bulb", 0xffffff, .3, 0, null, 1, 0xffe2b0, 5);
            D("artFrame", 0xc6a46a, .35, .7);
            D("art0", 0xc7a27a, .9); D("art1", 0xb9846a, .9); D("art2", 0x8c9aa3, .9); D("art3", 0xa3b08f, .9);
            // tower + arrival
            D("facade", 0xf2eee7, .85, 0, "plaster", 2); D("towerGlass", 0x9fb3bd, .05, .2, null, 1, 0xff9240, 0, .6);
            D("towerLed", 0xfff1d6, .5, 0, null, 1, 0xffc070, 0); D("railGlass", 0xa9d4ea, .05, .1, null, 1, 0, 0, .28);
            D("receptionGlass", 0xcfe0e6, .03, .1, null, 1, 0, 0, .16); D("core", 0x2c2e31, .6); D("fins", 0x34353a, .5, .3);
            D("woodClad", 0x9a6a44, .6, 0, "wood", 1.8); D("parapet", 0xf7f4ee, .6);
            D("brushedSteel", 0xd5dade, .28, .95, "brushed", .5); D("polishedSteel", 0xe2e6e9, .12, 1); D("liftMirror", 0xcfd8dc, .04, 1);
            D("lobbyFloor", 0xb8b5ae, .6, 0, "floor", 1.22); D("lobbyCeiling", 0xf8f6f1, .9); D("deskWood", 0x8a5e3c, .5, 0, "wood", 1.8);
            D("lobbyMarble", 0xf4f2ee, .22, 0, "marble", 1); D("loungeFabric", 0x8f8478, .95, 0, "fabric", .3); D("loungeCushion", 0xa69b8f, 1, 0, "fabric", .3);
            D("loungeRug", 0xb7a88f, 1, 0, "fabric", .3); D("planterDark", 0x3b3b3b, .5); D("signWall", 0x2b2724, .5);
            D("signFace", 0x2b2724, .5, 0, "sign", 1, 0xd4a44c, .4); D("liftDisplay", 0x050608, .3, 0, null, 1, 0xffb23e, 3);
            D("glowPanel", 0xfff4e2, .5, 0, null, 1, 0xffdcaa, 2.6); D("liftButton", 0x111111, .2);
            D("paving", 0x6d6c6a, .35, 0, "paving", 1.2); D("lampPost", 0x222222, .4); D("palmTrunk", 0x7a6450, .9);
            D("carBody", 0xc9ccd0, .25, .7); D("carGlass", 0x1d2228, .1, .5); D("tyre", 0x111111, .7);
            D("canopy", 0xe9e4dc, .5); D("kerb", 0xbcb7ae, .8, 0, "stone", 1); D("bollard", 0x3a3d40, .4, .5);
            // campus
            D("ground", 0x8fa07a, 1, 0, "grass", 4); D("lawn", 0x9db57e, 1, 0, "grass", 4); D("terraceLawn", 0x7fa35a, 1, 0, "grass", 4);
            D("gardenLawn", 0x8fbf5a, 1, 0, "grass", 4); D("gardenLawn2", 0x7aaa4c, 1, 0, "grass", 4);
            D("road", 0x6a6a68, .85, 0, "asphalt", 4); D("roadExternal", 0x4d4f52, .9, 0, "asphalt", 4);
            D("blockFacade", 0xece5d8, .85, 0, "plaster", 2); D("blockRoof", 0xd8d2c6, .95); D("blockWindow", 0x3a4148, .15, .2);
            D("blockWindowLitA", 0x3a4148, .15, .2, null, 1, 0xffc98a, 0); D("blockWindowLitB", 0x3a4148, .15, .2, null, 1, 0xffe2b8, 0);
            D("blockFrame", 0x2f3337, .4, .4); D("blockSlab", 0xe9e2d4, .8); D("blockRail", 0x2f3337, .4, .5);
            D("court", 0x2f7d55, .8, 0, "court", 1); D("courtLine", 0xf4f4f0, .7); D("pergola", 0x4a3628, .6, 0, "wood", 1.8);
            D("blockParapet", 0xf3eee6, .8);
            D("poolTile", 0xdfe7e6, .3, 0, "tile", .6); D("water", 0x0f7f9e, .02, .2, null, 1, 0x05384c, .2, .93);
            D("pondWater", 0x2f8fb8, .05, .2, null, 1, 0, 0, .92); D("poolLight", 0xffffff, .5, 0, null, 1, 0x9fe8ff, 2.5);
            D("trough", 0x14485a, .1, .3); D("deckWood", 0x9c7656, .7, 0, "deck", 1.2); D("stoneDeck", 0xe8e2d6, .5, 0, "stone", 1);
            D("poolDeck", 0xe2d8c4, .6, 0, "stone", 1); D("lounger", 0xf1ece2, .9, 0, "fabric", .3); D("umbrella", 0xece4d4, .9, 0, null, 1, 0, 0, 1, true);
            D("gazebo", 0xe9e3d8, .8); D("kidsBase", 0xe07a4f, .9); D("play0", 0xf2c14e, .5); D("play1", 0x4fa3d1, .5); D("play2", 0x7bc96f, .5); D("play3", 0xe85d75, .5); D("play4", 0xf28c38, .5);
            D("net", 0xffffff, .8, 0, null, 1, 0, 0, .5); D("pondRim", 0xd9cdb6, .7, 0, "stone", 1); D("utility", 0xbdb7ad, .9);
            D("greenBelt", 0x3e6a34, 1, 0, "grass", 4); D("jogTrack", 0xa9583e, .9); D("gardenPaving", 0xd8ccb4, .8, 0, "stone", 1);
            D("shrub", 0x3f6b35, 1, 0, "grass", 4); D("rubber", 0xb55a3c, .9); D("sculpture", 0xf4f2ee, .35); D("bench", 0x5b3e2b, .6, 0, "wood", 1.8);
            D("hill0", 0x9fae92, 1, 0, "grass", 30); D("hill1", 0xaebdbb, 1, 0, "grass", 30); D("hill2", 0xc3cfd5, 1, 0, "grass", 30);
            D("house", 0xd9d2c4, .9); D("houseRoof", 0xa8634a, .9);
            D("treeLeaf", 0xffffff, .8, 0, "leaf", 1, 0, 0, 1, true, true); D("treeCore", 0x263d1f, 1); D("trunk", 0x5e4a3a, .95);
            D("treeFar", 0x4f6b45, 1, 0, "grass", 4);
            D("default", 0xcccccc, .8);
        }

        public static IEnumerable<string> Keys => defs.Keys;

        /// <summary>Resolves a key. Dynamic keys: "paint/#rrggbb", "groove/#rrggbb", "tint/&lt;base&gt;/#rrggbb".</summary>
        public static MatDef Get(string key)
        {
            if (defs.TryGetValue(key, out var d)) return d;
            int slash = key.IndexOf('/');
            if (slash > 0)
            {
                string kind = key.Substring(0, slash);
                uint col = ParseHex(key.Substring(key.LastIndexOf('#') + 1));
                MatDef m;
                switch (kind)
                {
                    case "paint": m = new MatDef { Key = key, Color = col, Rough = .92, TextureSet = "plaster", TileMetres = 2 }; break;
                    case "groove": m = new MatDef { Key = key, Color = col, Rough = .85, TextureSet = "fluted", TileMetres = .6 }; break;
                    case "tint":
                        string baseKey = key.Substring(slash + 1, key.LastIndexOf('/') - slash - 1);
                        m = Get(baseKey).Clone(); m.Key = key; m.Color = col; break;
                    default: m = new MatDef { Key = key, Color = col }; break;
                }
                defs[key] = m;
                return m;
            }
            var fallback = defs["default"].Clone(); fallback.Key = key; defs[key] = fallback;
            return fallback;
        }

        public static string Paint(uint rgb) => "paint/#" + rgb.ToString("x6");
        public static string Groove(uint rgb) => "groove/#" + rgb.ToString("x6");
        public static string Tint(string baseKey, uint rgb) => "tint/" + baseKey + "/#" + rgb.ToString("x6");

        static uint ParseHex(string h) => uint.TryParse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var v) ? v : 0xcccccc;
    }
}
