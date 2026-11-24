using UnityEngine;

namespace Wanderfield
{
    public sealed class Landmark : MonoBehaviour
    {
        public LandmarkPlan plan;
    }

    public sealed class Relic : MonoBehaviour
    {
        public string id;
        public Vector3d worldPos;
        Vector3 basePos;
        float phase;

        void Start() { basePos = transform.localPosition; phase = Random.value * 10f; }

        void Update()
        {
            transform.localPosition = basePos + Vector3.up * (Mathf.Sin(Time.time * 1.6f + phase) * 0.18f);
            transform.Rotate(0, 50f * Time.deltaTime, 0, Space.World);
        }
    }

    public sealed class Spinner : MonoBehaviour
    {
        public Vector3 speed = new Vector3(0, 40, 0);
        void Update() { transform.Rotate(speed * Time.deltaTime, Space.Self); }
    }

    /// <summary>Flickering firelight.</summary>
    public sealed class Flicker : MonoBehaviour
    {
        Light l; float baseI; float seed;
        void Start() { l = GetComponent<Light>(); baseI = l.intensity; seed = Random.value * 100f; }
        void Update()
        {
            float n = Mathf.PerlinNoise(seed, Time.time * 6f);
            l.intensity = baseI * (0.75f + n * 0.5f);
        }
    }

    /// <summary>A light that only switches on after dusk.</summary>
    public sealed class NightLight : MonoBehaviour
    {
        Light l; float baseI;
        void Start() { l = GetComponent<Light>(); baseI = l.intensity; }
        void Update()
        {
            float night = DayNight.Instance != null ? DayNight.Instance.Darkness : 0f;
            l.enabled = night > 0.15f;
            l.intensity = baseI * Mathf.Clamp01((night - 0.1f) * 2f);
        }
    }

    /// <summary>Builds landmark structures from primitives and procedural meshes.</summary>
    public static class Landmarks
    {
        static GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        static GameObject Box(Transform p, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default) => Prim(PrimitiveType.Cube, p, pos, scale, m, euler);

        /// <summary>Unity's cylinder primitive is 2 m tall at scale 1, so scale.y = height / 2.</summary>
        static GameObject Cyl(Transform p, Vector3 pos, float radius, float height, Material m, Vector3 euler = default) =>
            Prim(PrimitiveType.Cylinder, p, pos, new Vector3(radius * 2f, height * 0.5f, radius * 2f), m, euler);

        static GameObject MeshObj(Transform p, Mesh mesh, Material m, Vector3 pos, Vector3 euler, Vector3 scale, bool collider = true)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        static Light PointLight(Transform p, Vector3 pos, Color c, float range, float intensity, bool night, bool flicker = false)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            if (flicker) go.AddComponent<Flicker>();
            if (night) go.AddComponent<NightLight>();
            return l;
        }

        static void Fire(Transform p, Vector3 pos, Library lib)
        {
            var root = new GameObject("Campfire").transform;
            root.SetParent(p, false);
            root.localPosition = pos;
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2;
                MeshObj(root, lib.rockMeshes[i % 3], lib.rockMat, new Vector3(Mathf.Cos(a) * 0.75f, 0.05f, Mathf.Sin(a) * 0.75f), new Vector3(0, i * 40, 0), Vector3.one * 0.28f, false);
            }
            Cyl(root, new Vector3(0, 0.15f, 0), 0.09f, 1.1f, lib.darkWood, new Vector3(0, 0, 80));
            Cyl(root, new Vector3(0, 0.18f, 0), 0.09f, 1.1f, lib.darkWood, new Vector3(80, 0, 0));
            var ember = Cyl(root, new Vector3(0, 0.05f, 0), 0.4f, 0.06f, lib.ember);
            Object.Destroy(ember.GetComponent<Collider>());

            var ps = new GameObject("Flames").AddComponent<ParticleSystem>();
            ps.transform.SetParent(root, false);
            ps.transform.localPosition = new Vector3(0, 0.15f, 0);
            ps.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.15f, 0.9f), new Color(1f, 0.8f, 0.3f, 0.9f));
            main.maxParticles = 80;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var em = ps.emission; em.rateOverTime = 45f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12f; sh.radius = 0.25f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.85f, 0.4f), 0f), new GradientColorKey(new Color(1f, 0.35f, 0.08f), 0.6f), new GradientColorKey(new Color(0.3f, 0.1f, 0.05f), 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.2f));
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = lib.fireMat;
            ps.Play();

            PointLight(root, new Vector3(0, 1.1f, 0), new Color(1f, 0.58f, 0.25f), 16f, 2.6f, false, true);
        }

        public static Landmark Build(LandmarkPlan plan, Transform terrain, Library lib, WanderfieldWorld world)
        {
            var root = new GameObject(plan.title).transform;
            root.SetParent(terrain, false);
            root.position = world.ToLocal(plan.x, plan.height, plan.z);
            var rng = new Rng(Hash.Str(plan.id) ^ (uint)WorldGen.Seed);
            root.rotation = Quaternion.Euler(0, rng.Range(0, 360), 0);

            switch (plan.type)
            {
                case "shrine":
                    Box(root, new Vector3(0, 0.1f, 0), new Vector3(7f, 0.8f, 7f), lib.stone);
                    Box(root, new Vector3(0, 0.6f, 0), new Vector3(5.6f, 0.4f, 5.6f), lib.stone);
                    for (int i = 0; i < 4; i++)
                    {
                        float sx = i % 2 == 0 ? -2f : 2f, sz = i < 2 ? -2f : 2f;
                        Cyl(root, new Vector3(sx, 3f, sz), 0.32f, 4.4f, lib.mossyStone);
                    }
                    Box(root, new Vector3(0, 5.4f, 0), new Vector3(6f, 0.5f, 6f), lib.stone);
                    Box(root, new Vector3(0, 5.85f, 0), new Vector3(4.2f, 0.4f, 4.2f), lib.stone);
                    var cr = MeshObj(root, lib.crystalMesh, lib.crystal, new Vector3(0, 2.6f, 0), Vector3.zero, Vector3.one * 1.4f, false);
                    cr.AddComponent<Spinner>().speed = new Vector3(0, 25, 0);
                    PointLight(root, new Vector3(0, 2.6f, 0), new Color(0.4f, 0.95f, 1f), 16f, 2.2f, false);
                    break;

                case "ruins":
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i / 9f * Mathf.PI * 2, rad = 6f + rng.Range(-0.8f, 0.8f);
                        if (rng.Next() < 0.25f) continue;
                        float h = rng.Range(1f, 5f);
                        Box(root, new Vector3(Mathf.Cos(a) * rad, h * 0.5f - 0.3f, Mathf.Sin(a) * rad), new Vector3(3.6f, h, 0.9f), lib.mossyStone, new Vector3(rng.Range(-3, 3), -a * Mathf.Rad2Deg + 90, 0));
                    }
                    Box(root, new Vector3(-1.4f, 2f, 0), new Vector3(0.9f, 4.6f, 0.9f), lib.mossyStone);
                    Box(root, new Vector3(1.4f, 2f, 0), new Vector3(0.9f, 4.6f, 0.9f), lib.mossyStone);
                    Box(root, new Vector3(0, 4.5f, 0), new Vector3(3.9f, 0.7f, 1f), lib.mossyStone);
                    for (int i = 0; i < 6; i++)
                        Box(root, new Vector3(rng.Range(-5, 5), 0.25f, rng.Range(-5, 5)), new Vector3(1f, 0.6f, 0.8f) * rng.Range(0.6f, 1.2f), lib.mossyStone, new Vector3(rng.Range(-20, 20), rng.Range(0, 360), rng.Range(-20, 20)));
                    break;

                case "camp":
                    MeshObj(root, lib.tentMesh, lib.canvas, new Vector3(-2.5f, 0, 0), new Vector3(0, 90, 0), Vector3.one);
                    Fire(root, new Vector3(2f, 0, 1f), lib);
                    Cyl(root, new Vector3(2f, 0.25f, 3.2f), 0.25f, 2.2f, lib.darkWood, new Vector3(0, 0, 90));
                    Cyl(root, new Vector3(4.2f, 0.25f, 0.8f), 0.25f, 2.2f, lib.darkWood, new Vector3(90, 0, 0));
                    Box(root, new Vector3(-1f, 0.35f, 2.4f), new Vector3(0.8f, 0.7f, 0.6f), lib.planks, new Vector3(0, 20, 0));
                    break;

                case "village":
                    {
                        Cyl(root, new Vector3(0, 0.4f, 0), 1.3f, 1f, lib.stone);
                        Cyl(root, new Vector3(0, 0.92f, 0), 1.0f, 0.06f, lib.water);
                        Box(root, new Vector3(-1.1f, 1.6f, 0), new Vector3(0.18f, 2.4f, 0.18f), lib.darkWood);
                        Box(root, new Vector3(1.1f, 1.6f, 0), new Vector3(0.18f, 2.4f, 0.18f), lib.darkWood);
                        MeshObj(root, ProceduralMeshes.RoofMesh(2.4f, 1.6f, 0.8f), lib.thatch, new Vector3(0, 2.8f, 0), Vector3.zero, Vector3.one, false);
                        int n = 4 + rng.Int(3);
                        float off = rng.Range(0, 360);
                        for (int i = 0; i < n; i++)
                        {
                            float a = (off + i * 360f / n + rng.Range(-12, 12)) * Mathf.Deg2Rad, rad = rng.Range(15f, 21f);
                            var house = new GameObject("House").transform;
                            house.SetParent(root, false);
                            house.localPosition = new Vector3(Mathf.Cos(a) * rad, 0, Mathf.Sin(a) * rad);
                            house.localRotation = Quaternion.LookRotation(-house.localPosition.normalized); // door (+Z) faces the well
                            var walls = rng.Next() < 0.5f ? lib.plaster : lib.planks;
                            Box(house, new Vector3(0, 0.2f, 0), new Vector3(5.6f, 0.6f, 4.6f), lib.stone);
                            Box(house, new Vector3(0, 1.9f, 0), new Vector3(5.2f, 3f, 4.2f), walls);
                            MeshObj(house, lib.roofMesh, lib.thatch, new Vector3(0, 3.4f, 0), Vector3.zero, Vector3.one);
                            Box(house, new Vector3(0.4f, 1.35f, 2.12f), new Vector3(1f, 1.9f, 0.1f), lib.darkWood);
                            Box(house, new Vector3(-1.5f, 2.1f, 2.12f), new Vector3(0.8f, 0.7f, 0.08f), lib.windowGlow);
                            Box(house, new Vector3(1.5f, 2.1f, -2.12f), new Vector3(0.8f, 0.7f, 0.08f), lib.windowGlow);
                            Box(house, new Vector3(1.8f, 4.4f, -0.8f), new Vector3(0.6f, 1.6f, 0.6f), lib.stone);
                            PointLight(house, new Vector3(0.4f, 2.6f, 3f), new Color(1f, 0.7f, 0.4f), 9f, 1.4f, true);
                        }
                        break;
                    }

                case "obelisk":
                    {
                        var ob = MeshObj(root, lib.obeliskMesh, lib.sandstone, Vector3.zero, Vector3.zero, Vector3.one, false);
                        var bc = ob.AddComponent<BoxCollider>();
                        bc.center = new Vector3(0, 5.5f, 0); bc.size = new Vector3(2f, 12f, 2f);
                        for (int i = 0; i < 4; i++)
                        {
                            float a = (i * 90 + 45) * Mathf.Deg2Rad;
                            Box(root, new Vector3(Mathf.Cos(a) * 4.5f, 0.4f, Mathf.Sin(a) * 4.5f), new Vector3(1.2f, 1.4f, 1.2f), lib.sandstone, new Vector3(0, i * 90 + 45, rng.Range(-6, 6)));
                        }
                        break;
                    }

                case "cairn":
                    {
                        float y = 0;
                        for (int i = 0; i < 6; i++)
                        {
                            float s = Mathf.Lerp(1.5f, 0.45f, i / 5f);
                            MeshObj(root, lib.rockMeshes[i % 3], lib.rockMat, new Vector3(rng.Range(-0.15f, 0.15f), y + s * 0.45f, rng.Range(-0.15f, 0.15f)), new Vector3(0, rng.Range(0, 360), 0), new Vector3(s, s * 0.75f, s));
                            y += s * 0.72f;
                        }
                        break;
                    }

                case "lighthouse":
                    {
                        Cyl(root, new Vector3(0, 0.4f, 0), 3.2f, 1.2f, lib.stone);
                        float y = 1f;
                        for (int i = 0; i < 6; i++)
                        {
                            float r0 = Mathf.Lerp(2.4f, 1.8f, i / 5f);
                            Cyl(root, new Vector3(0, y + 1.25f, 0), r0, 2.5f, i % 2 == 0 ? lib.whitePaint : lib.redPaint);
                            y += 2.5f;
                        }
                        Cyl(root, new Vector3(0, y + 0.1f, 0), 2.5f, 0.2f, lib.darkWood);
                        Cyl(root, new Vector3(0, y + 1f, 0), 1.2f, 1.6f, lib.lamp);
                        Cyl(root, new Vector3(0, y + 2f, 0), 1.5f, 0.5f, lib.redPaint);
                        PointLight(root, new Vector3(0, y + 1f, 0), new Color(1f, 0.85f, 0.55f), 45f, 2.5f, true);
                        var pivot = new GameObject("Beam").transform;
                        pivot.SetParent(root, false);
                        pivot.localPosition = new Vector3(0, y + 1f, 0);
                        pivot.gameObject.AddComponent<Spinner>().speed = new Vector3(0, 30, 0);
                        var beam = new GameObject("Spot").AddComponent<Light>();
                        beam.transform.SetParent(pivot, false);
                        beam.transform.localRotation = Quaternion.Euler(6, 0, 0);
                        beam.type = LightType.Spot; beam.spotAngle = 18f; beam.range = 220f; beam.intensity = 6f;
                        beam.color = new Color(1f, 0.9f, 0.7f);
                        beam.gameObject.AddComponent<NightLight>();
                        break;
                    }

                case "wreck":
                    MeshObj(root, lib.hullMesh, lib.planks, new Vector3(0, -0.5f, 0), new Vector3(-4, 0, 16), Vector3.one);
                    Cyl(root, new Vector3(0.4f, 3.2f, 1f), 0.18f, 7f, lib.darkWood, new Vector3(14, 0, -24));
                    for (int i = 0; i < 4; i++)
                        Box(root, new Vector3(rng.Range(-5, 5), 0.3f, rng.Range(-7, 7)), Vector3.one * rng.Range(0.6f, 1f), lib.planks, new Vector3(rng.Range(-15, 15), rng.Range(0, 360), rng.Range(-15, 15)));
                    break;

                case "stones":
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i / 9f * Mathf.PI * 2;
                        float h = rng.Range(3.2f, 4.8f);
                        Box(root, new Vector3(Mathf.Cos(a) * 9f, h * 0.5f - 0.4f, Mathf.Sin(a) * 9f), new Vector3(1.4f, h, 0.8f), lib.mossyStone,
                            new Vector3(rng.Range(-4, 4), -a * Mathf.Rad2Deg + 90, rng.Range(-4, 4)));
                    }
                    Box(root, new Vector3(0, 0.4f, 0), new Vector3(2.4f, 0.9f, 1.4f), lib.stone);
                    break;

                case "tower":
                    {
                        Cyl(root, new Vector3(0, 6.5f, 0), 2.8f, 14f, lib.mossyStone);
                        for (int i = 0; i < 10; i++)
                        {
                            if (i == 3 || i == 4) continue; // a collapsed section
                            float a = i / 10f * Mathf.PI * 2;
                            Box(root, new Vector3(Mathf.Cos(a) * 2.55f, 14f, Mathf.Sin(a) * 2.55f), new Vector3(1f, 1.2f, 0.6f), lib.mossyStone, new Vector3(0, -a * Mathf.Rad2Deg + 90, 0));
                        }
                        Box(root, new Vector3(0, 1.2f, -2.75f), new Vector3(1.2f, 2.3f, 0.2f), lib.darkWood);
                        Box(root, new Vector3(0, 8f, -2.78f), new Vector3(0.35f, 1.2f, 0.1f), lib.darkWood);
                        Box(root, new Vector3(2.78f, 10f, 0), new Vector3(0.1f, 1.2f, 0.35f), lib.darkWood);
                        break;
                    }
            }

            var lm = root.gameObject.AddComponent<Landmark>();
            lm.plan = plan;
            return lm;
        }

        public static Relic BuildRelic(string id, Vector3d pos, Transform terrain, Library lib, WanderfieldWorld world)
        {
            var go = new GameObject("Relic");
            go.transform.SetParent(terrain, false);
            go.transform.position = world.ToLocal(pos.x, pos.y + 1.1f, pos.z);
            go.AddComponent<MeshFilter>().sharedMesh = lib.crystalMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = lib.crystal;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.4f, 1f, 0.95f);
            l.range = 7f;
            l.intensity = 1.6f;
            l.shadows = LightShadows.None;
            var r = go.AddComponent<Relic>();
            r.id = id;
            r.worldPos = pos;
            return r;
        }
    }
}
