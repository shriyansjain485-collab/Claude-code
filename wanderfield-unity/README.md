# Wanderfield (Unity)

An endless 3D open world that generates itself as you walk. Every hill, river, forest,
village and ruin comes from a seed. The same seed always grows the same world, and there
is no edge to reach.

Nothing is hand-made: the terrain, textures, trees, buildings, sky, weather and sound are all
generated in code when you press Play. No art assets, prefabs or scene setup are needed.

## What's in it

- **Streaming terrain.** Unity Terrain tiles 256 m on a side load around you on background
  threads. Each tile gets heightmaps, eight painted ground layers (grass, forest floor, sand,
  rock, snow, dry grass, desert, mud), waving grass, wildflowers, trees, bushes and rocks.
- **15 biomes.** Deep sea, open sea, shallows, rivers, beaches, meadows, forests, taiga,
  tundra, deserts, savanna, marsh, highlands, snowy summits and jungle. Rivers carve real
  valleys, cliffs turn to rock, and high peaks hold snow.
- **Trees with real foliage.** Oaks (green and autumn), pines (plain and snow-covered), palms,
  acacias, jungle giants, dead trees, cacti and bushes. They are built from alpha-cut leaf and
  needle cards on procedural bark, with shadows and collisions.
- **Landmarks to discover.** Villages with lit windows, shrines with glowing crystals, ruins,
  camps with live campfires, lighthouses with sweeping beams, shipwrecks, standing stones,
  watchtowers, desert obelisks and cairns. Each one has its own generated name.
- **Relics.** Glowing crystals scattered across the land. Every 10 you collect makes your
  lantern burn brighter.
- **Sky and weather.** A custom sky shader draws the atmosphere, sun, moon, twinkling stars and
  drifting clouds. Days and nights cycle every 12 minutes. The weather moves between clear,
  overcast and rain, which turns to snow in cold places. Fog, ambient light and the water
  colour follow the time of day, and there is a tint underwater.
- **Exploring tools.** A compass, a minimap, a full world map where you click to set a
  waypoint, and a journal of every landmark you've found. Progress is saved for each seed.
- **Post-processing (URP).** Bloom, ACES tonemapping, colour grading and a vignette are added
  automatically.

## Setup

You need **Unity 6 (6000.x) or Unity 2022.3 LTS**.

### Recommended: URP, for the best graphics

1. In Unity Hub, create a new project from the **Universal 3D** template (called "3D (URP)" in
   2022.3).
2. Copy the `Assets/Wanderfield` folder from this repo into the new project's `Assets` folder.
3. Open any scene, such as the template's `SampleScene`, and press **Play**.

The game creates itself, so you don't need to add anything to the scene. It switches off the
template's own camera, sun and post-processing volume while it runs.

### Also works: built-in render pipeline

You can also copy `Assets/Wanderfield` into a project made from the plain **3D (Built-In
Render Pipeline)** template. Everything works except bloom and tonemapping, which need URP.

The first Play takes a few seconds while the textures are painted. After that, a loading
screen shows while the first tiles build.

## Controls

| Key | Action |
| --- | --- |
| W A S D / arrows | Walk |
| Shift | Run (uses stamina) |
| Space | Jump; swim up in water |
| Mouse | Look |
| F | Toggle the lantern (it lights automatically at night) |
| M | World map. Click it to set a waypoint |
| J | Journal of discovered landmarks |
| Hold T | Time-lapse, to watch a sunset or reach the night |
| + / − | Zoom the minimap |
| Esc | Menu: change the seed, view distance and mouse sensitivity, return to spawn |

A gamepad also works with the new Input System: left stick to move, right stick to look and
A to jump.

## Making it look even better

**Use your own art.** Select the `Wanderfield` object while the game is running, or add the
`WanderfieldWorld` component to a scene object yourself. It has two lists:

- **Terrain Layer Overrides** (8 slots): drop in Terrain Layers from any texture pack, such as
  free Asset Store or Poly Haven ground textures.
- **Tree Prefab Overrides** (26 slots): drop in tree prefabs from any nature pack. The tooltip
  says which slot is which species. Each prefab needs a Capsule Collider if you want to bump
  into it.

Any slot you leave empty uses the generated version.

**URP settings worth changing** (in your URP Asset):

- Raise *Shadows → Max Distance* to about 150. The template default is short, so distant trees
  lose their shadows.
- Use the *Forward+* rendering path so village lights and lanterns aren't limited per object.
- Turn on *SSAO* on the renderer to give foliage and buildings contact shadows.

**Inspector settings** on `WanderfieldWorld`:

- `viewRadius`: 2 by default, giving about 1.3 km of visible land. Use 3 or 4 on a strong GPU.
- `textureSize`: 1024 gives sharper ground textures but a slower start.
- `seed`: pins a world; leave it empty to continue the last one.

## Files

| File | What it does |
| --- | --- |
| `WanderfieldWorld.cs` | Entry point: builds everything, saving, floating origin, discoveries |
| `WorldGen.cs` | The world as a pure function of seed and position: biomes, heights, names, landmarks |
| `TerrainStreamer.cs` | Threaded generation and streaming of Terrain tiles |
| `Library.cs` | Creates terrain layers, grass, tree prototypes and materials at startup |
| `ProceduralTextures.cs` | Paints every texture and normal map in code |
| `ProceduralMeshes.cs` | Tree, rock, crystal, roof and hull meshes |
| `Landmarks.cs` | Builds villages, shrines, ruins and the rest; relics, campfires and lights |
| `DayNight.cs` | Sun, moon, sky colours, fog and ambient light |
| `Resources/WanderfieldSky.shader` | Sky with atmosphere, sun, moon, stars and clouds |
| `Weather.cs` | Rain and snow particles, wind and rain sound |
| `PlayerController.cs` | First-person movement, swimming, stamina and lantern |
| `Hud.cs` | Region panel, compass, minimap, toasts, menu, journal and map |
| `Mats.cs` | Materials for URP or built-in, plus URP post-processing |
| `In.cs` | Works with either the new Input System or the old Input Manager |
| `Noise.cs` | Seeded hashing, random numbers, simplex and tileable noise |

## Notes

- **Auto-start.** The game starts itself in whatever scene you play, which is handy for a
  dedicated project. To stop that, set `WanderfieldWorld.AutoStart = false` (for example from
  a script with `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]`)
  and add the component to the scenes where you want it.
- **Standalone builds.** The game is set up to run in the editor. For a player build, add
  *Universal Render Pipeline/Lit*, *Universal Render Pipeline/Particles/Unlit* and
  *Universal Render Pipeline/Terrain/Lit* (or *Standard* on the built-in pipeline) to
  *Project Settings → Graphics → Always Included Shaders*. These are only looked up by name, so
  Unity would otherwise strip them from the build.
- **Precision.** The world is endless. A floating origin re-centres everything every kilometre,
  so things stay sharp however far you walk.
- **Saves.** Progress is kept in PlayerPrefs, one entry per seed.
