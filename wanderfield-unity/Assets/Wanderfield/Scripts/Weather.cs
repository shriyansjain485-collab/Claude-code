using UnityEngine;

namespace Wanderfield
{
    /// <summary>Drifts between clear, overcast and rain. Rain turns to snow in cold places and stays away from deserts.</summary>
    public sealed class Weather : MonoBehaviour
    {
        public float Cloud { get; private set; } = 0.25f;
        public float Precip { get; private set; }
        public bool Snowing { get; private set; }
        public string Label { get; private set; } = "Clear";

        enum State { Clear, Cloudy, Rain }
        State state = State.Clear;
        float timer = 60f, rainTarget, cloudTarget = 0.25f;

        ParticleSystem rain, snow;
        AudioSource windSrc, rainSrc;
        Transform follow;

        public void Init(Transform player, Library lib)
        {
            follow = player;
            rain = MakeSystem("Rain", lib.dropMat, false);
            snow = MakeSystem("Snow", lib.snowMat, true);
            windSrc = MakeAudio("Wind", NoiseClip("wind", 6f, 0.985f, 0.6f), 0.25f);
            rainSrc = MakeAudio("Rain", NoiseClip("rain", 4f, 0.55f, 0.45f), 0f);
        }

        ParticleSystem MakeSystem(string name, Material mat, bool isSnow)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = isSnow ? 6f : 1.1f;
            main.startSpeed = isSnow ? 1.2f : 24f;
            main.startSize = isSnow ? new ParticleSystem.MinMaxCurve(0.05f, 0.11f) : new ParticleSystem.MinMaxCurve(0.025f, 0.035f);
            main.startColor = isSnow ? new Color(1f, 1f, 1f, 0.9f) : new Color(0.75f, 0.82f, 0.9f, 0.45f);
            main.maxParticles = isSnow ? 6000 : 9000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = isSnow ? 0.02f : 0.6f;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(70f, 70f, 1f);
            sh.rotation = new Vector3(90f, 0f, 0f); // emit straight down
            sh.position = new Vector3(0, 0, 0);
            if (isSnow)
            {
                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.6f;
                noise.frequency = 0.3f;
            }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            if (!isSnow)
            {
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.035f;
                r.lengthScale = 1f;
            }
            ps.Play();
            return ps;
        }

        AudioSource MakeAudio(string name, AudioClip clip, float vol)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.volume = vol;
            src.spatialBlend = 0f;
            src.Play();
            return src;
        }

        /// <summary>Filtered noise loop. smooth near 1 gives a low rumble (wind); lower gives hiss (rain).</summary>
        static AudioClip NoiseClip(string name, float seconds, float smooth, float gain)
        {
            int rate = 44100, n = (int)(rate * seconds);
            var data = new float[n];
            var rng = new Rng(Hash.Str(name));
            float y = 0;
            for (int i = 0; i < n; i++)
            {
                y = y * smooth + (rng.Next() * 2f - 1f) * (1f - smooth);
                float swell = 0.65f + 0.35f * Mathf.Sin(i / (float)n * Mathf.PI * 2f * 3f) * Mathf.Sin(i / (float)n * Mathf.PI * 2f * 0.5f + 1f);
                data[i] = y * swell;
            }
            float peak = 1e-5f;
            for (int i = 0; i < n; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            for (int i = 0; i < n; i++) data[i] *= gain / peak;
            int fade = rate / 4; // crossfade the ends so the loop is seamless
            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                data[i] = data[i] * t + data[n - fade + i] * (1f - t);
            }
            var clip = AudioClip.Create(name, n - fade, 1, rate, false);
            var trimmed = new float[n - fade];
            System.Array.Copy(data, trimmed, n - fade);
            clip.SetData(trimmed, 0);
            return clip;
        }

        public void ClearParticles()
        {
            if (rain != null) rain.Clear();
            if (snow != null) snow.Clear();
        }

        public void Tick(Biome biome, float temperature, float height)
        {
            float dt = Time.deltaTime;
            timer -= dt;
            if (timer <= 0f)
            {
                float r = Random.value;
                state = r < 0.45f ? State.Clear : r < 0.72f ? State.Cloudy : State.Rain;
                timer = Random.Range(70f, 180f);
                cloudTarget = state == State.Clear ? Random.Range(0.1f, 0.35f) : state == State.Cloudy ? Random.Range(0.6f, 0.85f) : 1f;
                rainTarget = state == State.Rain ? 1f : 0f;
            }
            Cloud = Mathf.MoveTowards(Cloud, cloudTarget, dt * 0.02f);
            bool dry = biome == Biome.Desert;
            Precip = Mathf.MoveTowards(Precip, dry ? 0f : rainTarget * Mathf.Clamp01((Cloud - 0.6f) * 3f), dt * 0.05f);
            Snowing = biome == Biome.Tundra || biome == Biome.Summit || temperature < -0.32f || height > 260f;

            if (follow != null) transform.position = follow.position + Vector3.up * 22f;
            var er = rain.emission; er.rateOverTime = Snowing ? 0f : Precip * 7000f;
            var es = snow.emission; es.rateOverTime = Snowing ? Precip * 900f : 0f;

            float windAmt = 0.18f + Mathf.Clamp01(height / 300f) * 0.35f + Cloud * 0.15f;
            windSrc.volume = Mathf.MoveTowards(windSrc.volume, windAmt, dt * 0.2f);
            rainSrc.volume = Mathf.MoveTowards(rainSrc.volume, Snowing ? 0f : Precip * 0.55f, dt * 0.2f);

            if (Precip > 0.3f) Label = Snowing ? "Snowfall" : "Rain";
            else if (dry && rainTarget > 0) Label = "Dry wind";
            else if (Cloud > 0.55f) Label = "Overcast";
            else Label = DayNight.Instance != null && DayNight.Instance.Darkness > 0.6f ? "Clear night" : "Clear";
        }
    }
}
