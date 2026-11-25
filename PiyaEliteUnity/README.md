# Piya Elite · Block H — Unity 6 (URP)

Procedural rebuild of the Block H 3D walkthrough. Everything is generated from `Assets/_Project/Data/flats.json` and
`site.json` by **Piya Elite > Build Flat**.

* Full plan, package and asset lists, and the Editor steps for each phase: [PLAN.md](PLAN.md)
* Phase 1 quick start: create a Unity 6 LTS project from the *Universal 3D* template, copy `Assets/_Project` into it,
  open **Piya Elite > Build Flat**, click **Build Site & Tower**, then **Build Flat A**, then **Open Preview (A)**.

Code layout: `Scripts/Core` is engine-free C# (data, geometry, builders, orientation check) and is unit-tested;
`Scripts/Runtime` holds components shipped in builds; `Editor` turns Core output into meshes, prefabs and scenes.
