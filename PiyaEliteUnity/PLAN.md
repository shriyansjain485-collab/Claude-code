# Piya Elite · Phase III — Block H in Unity 6 (URP)

Premium architectural visualisation of Block H (Koinadhara, Khanapara, Guwahati; Pragjyotish Housing Pvt Ltd), rebuilt from the
three.js walkthrough. `index.html` is the reference for geometry, furniture, shots and modes; `flats.json` and `site.json` are the data.

## 1. Architecture

```
Assets/_Project/
  Data/         flats.json, site.json (SITE from index.html), BuildSettings.asset, Generated/FlatData_*.asset
  Scripts/Core/       plain C# (no UnityEngine): JSON, data model, RLE, maths, geometry, all builders, orientation check
  Scripts/Runtime/    MonoBehaviours / ScriptableObjects shipped in builds (markers, runtime data, later: modes, UI glue)
  Editor/             "Piya Elite" menu, pipelines that turn Core output into meshes, prefabs and scenes; Tests/
  Materials/Generated, Textures/Generated, Models/Generated (mesh assets), Prefabs/{Flats,Site,Trees}, Scenes/{Site, Flats/}
  Timelines/, UI/, HDRI/
```

* **Build space vs Unity space.** Builders are a line-by-line port of `build()` in index.html and work in its space: feet,
  right-handed, plan x → +X, plan y (down the drawing) → +Z. One function (`UnitySpace`) converts everything to Unity:
  metres (×0.3048), **Z flipped**, triangle winding reversed, rotations q → (−x, −y, z, w). Result: in Unity's Top view
  (X right, Z up the screen) every plan reads exactly like the drawing — not mirrored.
* **Orientation guard.** `OrientationCheck` compares Unity positions with facts read off the drawings (quadrant of Kitchen,
  Drawing Room, Bedroom 1 in each flat, side of the main balcony) plus a winding test over every triple of rooms, on both the
  label points and the generated floor meshes. A deliberately mirrored mapping is proven to fail it.
* **World frame.** Unity origin = Block H layout origin (`bldg.pos` in flats.json) at finished ground level. A flat on floor k
  sits at `pos + (0, k·9.84 ft + 2 ft plinth, 0)`. `siteXform()` is re-expressed in this frame, so the site is flat-independent.
* **Content split.** `Site.unity` (campus, tower with 46 instanced flat shells, trees, sun) is shared; each flat interior is its
  own prefab + scene, loaded additively (Addressables in Phase 6). The interior hides its tower shell (`ShellHider`).
* **Determinism.** mulberry32 with a fixed seed (same as the web version) per flat / campus / tower; hills use seeded simplex noise.

## 2. Phases

| Phase | Delivers | Test in the Editor |
|---|---|---|
| **1 Data + procedural build** (done) | Build Flat window; interiors of all 6 flats, tower, campus, trees; prefabs, scenes, runtime data; orientation check; EditMode tests | see §5 |
| **2 Looks** | Lighting rig from LightAnchors (baked interiors, mixed sun, APVs, box-projected probe per room), bake menu + per-tier settings; HDRI skies + Guwahati sun (26.14° N, 91.79° E) + time slider + night mode; PBR texture sets with colour fallback; glass, polished floors, lacquer, fabric, roller paint; SSR (Ultra), water + infinity edge; URP Volume (ACES, SSAO, high-threshold bloom, Warm/Neutral/Cinematic grades, vignette; DoF + grain in the film only); outdoor dressing (wind trees, grass, paving, kerbs, bollards, drop-off canopy, height fog, clouds, birds); sample-flat décor; optional furniture models; life (sway, diya, steam, people, arriving car) off on Medium | Bake current flat; Window > Rendering > Lighting shows lightmaps; time slider; compare Medium/High/Ultra |
| **3 Modes** | Present (Timeline + Cinemachine, buildShots() list, captions, letterbox, fades, end card), Tour (path + stops), Walk (walk-grid collisions; WASD/mouse, joystick + drag), Balcony (size + facing), Outside (dusk orbit, balcony marker), Model (dollhouse, labels), Plan (2D plan, dimensions, door swings, north arrow, carpet total, tap to walk, PNG export), floor selector, time of day, Furnished/Bare | Play each mode in Game view at phone / tablet / 1080p |
| **4 Compass** | `NORTH_DEG` (default 0 — set it from the site plan's north arrow), 8-point facing for entrance and balconies, mini-map arrow, compass strip, Model-view rose + Entrance marker, title-card text, printed table for all six flats | Menu > Print Facings; compare with drawings |
| **5 UI + sales** | UI Toolkit theme (plaster, ink panels, cobalt, Jost + Cormorant Garamond, light/dark, ≥44 px targets), cover screen, main bar + More menu, flat picker with availability, spec card (carpet first) from an INVENTORY ScriptableObject, Book-a-visit → WhatsApp, Share deep links (?flat=B), disclaimer + info panel (RERA_NO, developer, credits), analytics to ANALYTICS_URL (console if empty) | Device Simulator: phone, tablet; Game view 1080p/4K |
| **6 Output + performance** | Recorder presets 1080p/2160p 30 fps + vertical 1080×1920 with reframed shots; dev-only photo mode (4K, A4 300 dpi, 1080², 1080×1920, logo + RERA line); targets 60 fps Windows / 30 fps tablet + WebGL; WebGL < 60 MB (Brotli, ASTC/ETC2/DXT), Addressables per flat interior, loading screen, auto quality drop | Profiler, Build Report, WebGL build in Chrome |

Quality tiers: **Medium** = WebGL / phone (no SSAO/SSR, 1 k shadows, probes only for décor, life off), **High** = Android tablet,
**Ultra** = Windows sales gallery (SSR, 4 k shadows, all life, highest LODs).

## 3. Packages (Unity 6 LTS)

Create the project from the **Universal 3D** template (it sets up URP and its renderer assets), then in
*Window > Package Manager > + > Add package by name* add (leave the version empty to get the verified one):

| Package name | Why |
|---|---|
| `com.unity.inputsystem` | new Input System (then *Project Settings > Player > Active Input Handling = Input System Package (New)*) |
| `com.unity.cinemachine` (3.x) | film shots, orbits |
| `com.unity.timeline` | Present film |
| `com.unity.recorder` | YouTube / Reels renders |
| `com.unity.addressables` | per-flat interiors, WebGL size |
| `com.unity.test-framework` | EditMode tests (usually already installed) |
| `com.unity.ugui` | TextMeshPro ships inside it in Unity 6 (*Window > TextMeshPro > Import TMP Essential Resources*) |

UI Toolkit, the Progressive GPU Lightmapper, Adaptive Probe Volumes and URP post-processing are built in.

## 4. Assets to download (all checked on Poly Haven / ambientCG; CC0 unless noted)

**HDRI → `Assets/_Project/HDRI/`** (Phase 2; 4k .hdr for Windows, 2k for WebGL/tablet)

| Use | Poly Haven asset | Save as |
|---|---|---|
| Morning | `rustig_koppie_puresky` | `Morning_4k.hdr` |
| Golden hour (dusk) | `belfast_sunset_puresky` (warm, low sun) — alt. `qwantani_dusk_2_puresky` (pink dusk) | `GoldenHour_4k.hdr` |
| Night | `kloppenheim_02_puresky` (clear, stars) — alt. `qwantani_night_puresky` | `Night_4k.hdr` |
| Midday (optional) | `kloofendal_48d_partly_cloudy_puresky` | `Midday_4k.hdr` |

**PBR textures → `Assets/_Project/Textures/<Set>/`** (Phase 2; download the 1K-JPG and 2K-JPG zips; keep ambientCG's file names
`<Asset>_<res>-JPG_Color.jpg`, `_NormalGL.jpg`, `_Roughness.jpg`; Poly Haven `_diff`, `_nor_gl`, `_rough`)

| Set (MatDef.TextureSet) | Source · asset |
|---|---|
| floor (Italian tile; joints drawn by the tile shader) | ambientCG `Marble012` |
| marble (statuario) | ambientCG `Marble005` |
| botticino | ambientCG `Marble014` |
| wood (oak) | Poly Haven `oak_veneer_01` |
| teak | Poly Haven `teak_veneer` |
| fabric (linen; colour is neutralised so each item keeps its tint) | Poly Haven `rough_linen` |
| plaster | ambientCG `Plaster001` |
| brushed (steel; brass = same set, tinted) | ambientCG `Metal009` |
| stone / granite | ambientCG `Granite002A` |
| deck | ambientCG `WoodFloor051` |
| paving | ambientCG `PavingStones128` |

**Furniture / décor models → `Assets/_Project/Models/Furniture/`** (Phase 2, optional; procedural versions stay as fallback;
Poly Haven, CC0 — credit appreciated, not required): `sofa_02`, `modern_arm_chair_01`, `mid_century_lounge_chair`,
`wooden_table_02`, `coffee_table_round_01`, `side_table_01`, `potted_plant_02`, `potted_plant_04`, `ceramic_vase_01`,
`brass_vase_01`, `decorative_book_set_01`, `throw_pillows_01`, `tea_set_01`, `brass_diya_lantern`, `wooden_lantern_01`,
`modern_ceiling_lamp_01`, `Television_01`. Beds stay procedural (no CC0 bed on Poly Haven). People: Unity *Starter Assets*
or Mixamo characters (Adobe licence, free for projects — no credit needed). Car: Kenney *Car Kit* (CC0).

**Fonts → `Assets/_Project/UI/Fonts/`** (Phase 5, SIL OFL): Jost, Cormorant Garamond (Google Fonts).

## 5. Phase 1 — what to do in the Editor

1. Create a Unity 6 LTS project with the **Universal 3D** template. Install the packages in §3.
2. Copy this repository's `Assets/_Project` folder into the project's `Assets/`. Wait for compilation (no console errors).
3. **Piya Elite > Build Flat** opens the builder window.
4. Click **Build Site & Tower** (about 1–2 min first time). Creates `Prefabs/Site/{Campus,BlockH,Shell_*}.prefab`,
   `Prefabs/Trees/*.prefab`, `Scenes/Site.unity`.
5. Pick *Flat A*, floor *6*, click **Build Flat A** (lightmap UVs make this take 30–90 s). The log must end with
   **"Orientation check PASSED for Flat A: the plan is not mirrored."**
6. Click **Open Preview (A)**: Site.unity opens with Flat_A.unity added; the flat is selected and framed.
7. **What you should see:** the tower with 12 floors of shells around a dark core with fins and timber cladding, lit crown
   strips on the parapet, blocks A–G with floor-by-floor windows and balconies, the Block F rooftop infinity pool, the
   social garden (pool, oval lawn, palms, sculptures, pavilion), the forecourt with palms, lamps, sign wall, car and pond,
   avenue trees, rolling hills. In the Scene view set *Top* (click the gizmo's Y): select *Flat_A* — the main balcony with
   its row of planters is at the **top** of the plan, the kitchen bottom-left, the drawing room bottom-right, exactly like
   the drawing / the web mini-map. Hide `Rooms/*/Ceiling` objects to look inside: walls with room colours and accent
   walls, tiled bathrooms to 7 ft with a border, Italian-finish floors, kitchen with uppers and appliances, beds,
   sofas, TV walls, dining sets, puja unit with idol and diyas, curtains with pelmets, cove ceilings, chandeliers,
   switch boards, split ACs (outdoor units on the dry balcony), and the person on the balcony with tea.
8. **Window > General > Test Runner > EditMode > Run All** — all 8 tests green (the prefab test is skipped until a flat is built).
9. Optional quick bake check: open Flat_A.unity alone, *Window > Rendering > Lighting*, Lightmapper = Progressive GPU,
   *Generate Lighting*. (Proper bake settings and the one-click bake arrive in Phase 2.)

Colours are plain in Phase 1 (textures, HDRIs and the lighting rig come in Phase 2).

## 6. Decisions and open points

* **Pond vs forecourt:** the site plan's WATER POND label falls inside the forecourt that the web version drew south of the
  tower (and its −40 ft nudge did not clear it). The pond stays exactly at the plan position; palms, lamps and the car keep
  out of it. Please check against the landscape drawings — the forecourt can move if the plan shows the drop-off elsewhere.
* **North:** not used yet. Side letters N/S/E/W in flats.json mean *up/down/left/right on the drawing*. Phase 4 adds
  `NORTH_DEG`; it must come from the site plan's north arrow.
* **Floors:** B's note says "2nd–12th floors" without "even"; it follows its even parity (2, 4 … 12).
* **Room labels:** a few label points in C and D sit outside their own room (as drawn); labels and checks use them as data.
