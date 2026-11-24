using UnityEngine;
using UnityEngine.Rendering;

namespace Wanderfield
{
    /// <summary>Moves the sun and moon, colours the sky, fog and ambient light, and handles underwater tint.</summary>
    public sealed class DayNight : MonoBehaviour
    {
        public static DayNight Instance { get; private set; }

        public float dayLengthMinutes = 12f;
        public float time01 = 0.32f;
        public int day = 1;
        public float fogEnd = 650f;

        public Light Sun { get; private set; }
        public float Darkness { get; private set; }
        public bool TimeLapse { get; set; }

        Material sky;
        Camera cam;
        Weather weather;
        bool customSky;
        float envTimer;

        static float S(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }

        public void Init(Camera camera, Weather w)
        {
            Instance = this;
            cam = camera;
            weather = w;
            var go = new GameObject("Sun");
            go.transform.SetParent(transform, false);
            Sun = go.AddComponent<Light>();
            Sun.type = LightType.Directional;
            Sun.shadows = LightShadows.Soft;
            Sun.shadowStrength = 0.85f;
            Sun.shadowBias = 0.05f;
            Sun.shadowNormalBias = 0.4f;

            sky = Mats.Sky();
            customSky = sky.shader != null && sky.shader.name == "Wanderfield/Sky";
            RenderSettings.skybox = sky;
            RenderSettings.sun = Sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            QualitySettings.shadowDistance = Mathf.Max(QualitySettings.shadowDistance, 160f);
        }

        public string Clock
        {
            get
            {
                float h = time01 * 24f;
                int hh = (int)h, mm = (int)((h - hh) * 60f);
                return hh.ToString("00") + ":" + mm.ToString("00");
            }
        }

        void Update()
        {
            if (Sun == null) return;
            float speed = TimeLapse ? 40f : 1f;
            time01 += Time.deltaTime * speed / (dayLengthMinutes * 60f);
            if (time01 >= 1f) { time01 -= 1f; day++; }

            float a = (time01 - 0.25f) * Mathf.PI * 2f;
            Vector3 sunDir = Quaternion.Euler(0, 25f, 0) * new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0.32f).normalized;
            Vector3 moonDir = -sunDir;
            float elev = sunDir.y;
            float cloud = weather != null ? weather.Cloud : 0.3f;
            float rain = weather != null ? weather.Precip : 0f;

            float dayF = S(-0.16f, 0.3f, elev);
            float dusk = Mathf.Clamp01(1f - Mathf.Abs(elev) * 3.2f) * S(-0.35f, -0.05f, elev);
            Darkness = 1f - dayF;

            // key light: the sun by day, the moon by night
            bool moonUp = elev < -0.03f;
            Vector3 lightFrom = moonUp ? moonDir : sunDir;
            Sun.transform.rotation = Quaternion.LookRotation(-lightFrom);
            Color sunCol = Color.Lerp(new Color(1f, 0.45f, 0.2f), new Color(1f, 0.96f, 0.9f), S(0.0f, 0.45f, elev));
            if (moonUp)
            {
                Sun.color = new Color(0.55f, 0.65f, 1f);
                Sun.intensity = 0.16f * S(0f, 0.25f, moonDir.y) * (1f - cloud * 0.6f);
            }
            else
            {
                Sun.color = sunCol;
                Sun.intensity = 1.35f * S(-0.03f, 0.22f, elev) * (1f - cloud * 0.45f);
            }
            Sun.shadowStrength = Mathf.Lerp(0.85f, 0.35f, cloud);

            // sky colours
            Color zenith = Color.Lerp(new Color(0.008f, 0.012f, 0.035f), new Color(0.2f, 0.42f, 0.82f), dayF);
            Color horizon = Color.Lerp(new Color(0.025f, 0.04f, 0.08f), new Color(0.68f, 0.8f, 0.93f), dayF);
            horizon = Color.Lerp(horizon, new Color(0.98f, 0.52f, 0.28f), dusk * 0.75f);
            zenith = Color.Lerp(zenith, new Color(0.16f, 0.18f, 0.38f), dusk * 0.5f);
            float grey = Mathf.Lerp(0.04f, 0.6f, dayF);
            zenith = Color.Lerp(zenith, new Color(grey, grey * 1.02f, grey * 1.08f), cloud * 0.65f);
            horizon = Color.Lerp(horizon, new Color(grey * 1.05f, grey * 1.07f, grey * 1.1f), cloud * 0.6f);
            Color ground = horizon * 0.45f;

            if (customSky)
            {
                sky.SetColor("_ZenithColor", zenith);
                sky.SetColor("_HorizonColor", horizon);
                sky.SetColor("_GroundColor", ground);
                sky.SetColor("_SunColor", sunCol * Mathf.Lerp(0.2f, 1f, S(-0.1f, 0.2f, elev)));
                sky.SetVector("_SunDir", sunDir);
                sky.SetVector("_MoonDir", moonDir);
                sky.SetFloat("_StarAlpha", S(0.05f, -0.2f, elev) * (1f - cloud * 0.9f));
                sky.SetFloat("_CloudCover", Mathf.Lerp(0.38f, 0.92f, cloud));
                Color cloudLit = Color.Lerp(new Color(0.05f, 0.06f, 0.09f), new Color(1f, 0.98f, 0.95f), dayF);
                cloudLit = Color.Lerp(cloudLit, new Color(1f, 0.62f, 0.42f), dusk * 0.6f);
                sky.SetColor("_CloudColor", Color.Lerp(cloudLit, cloudLit * 0.55f, rain));
                sky.SetColor("_CloudShade", Color.Lerp(cloudLit * 0.55f, cloudLit * 0.35f, rain));
                sky.SetFloat("_Exposure", 1f);
            }
            else
            {
                sky.SetFloat("_Exposure", Mathf.Lerp(0.12f, 1.25f, dayF));
                sky.SetColor("_SkyTint", Color.Lerp(new Color(0.5f, 0.5f, 0.5f), new Color(0.35f, 0.35f, 0.35f), cloud));
            }

            // ambient + fog
            float amb = Mathf.Lerp(0.18f, 1f, dayF);
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.05f, 0.07f, 0.13f), zenith * 1.1f + new Color(0.08f, 0.08f, 0.08f), dayF) * amb + new Color(0.02f, 0.025f, 0.04f);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.04f, 0.05f, 0.09f), horizon * 0.85f, dayF) + new Color(0.015f, 0.02f, 0.03f);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.02f, 0.025f, 0.035f), new Color(0.22f, 0.2f, 0.16f), dayF);

            bool under = cam != null && cam.transform.position.y < WorldGen.SeaLevel - 0.05f;
            if (under)
            {
                RenderSettings.fogMode = FogMode.Exponential;
                RenderSettings.fogDensity = 0.09f;
                RenderSettings.fogColor = Color.Lerp(new Color(0.01f, 0.04f, 0.06f), new Color(0.06f, 0.24f, 0.3f), dayF);
            }
            else
            {
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogStartDistance = Mathf.Lerp(60f, 20f, rain);
                RenderSettings.fogEndDistance = Mathf.Lerp(fogEnd, fogEnd * 0.4f, rain);
                RenderSettings.fogColor = horizon;
            }
            if (cam != null) cam.backgroundColor = horizon;

            envTimer -= Time.deltaTime;
            if (envTimer <= 0f) { envTimer = 4f; DynamicGI.UpdateEnvironment(); }
        }
    }
}
