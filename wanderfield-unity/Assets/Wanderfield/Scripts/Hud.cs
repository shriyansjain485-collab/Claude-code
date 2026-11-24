using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Wanderfield
{
    /// <summary>
    /// The whole interface in IMGUI so it needs no Canvas, fonts or packages:
    /// region panel, compass, minimap, toasts, stamina, plus the menu, journal and world map.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        public enum ToastKind { Region, Discovery, Relic }
        enum Mode { Play, Menu, Journal, Map }

        WanderfieldWorld w;
        Mode mode = Mode.Play;
        float scale = 1f;

        struct ToastItem { public string kind, text; public ToastKind type; public float t; }
        readonly List<ToastItem> toasts = new List<ToastItem>();

        GUIStyle panel, title, small, mono, toastKind, toastText, button, big, field, center;
        Texture2D panelTex, white, arrowTex;
        static readonly Color Amber = new Color(0.95f, 0.71f, 0.27f);
        static readonly Color Cyan = new Color(0.44f, 0.89f, 0.84f);
        static readonly Color Ink = new Color(0.05f, 0.08f, 0.11f, 0.8f);
        static readonly Color Muted = new Color(0.62f, 0.7f, 0.67f);

        // minimap + world map textures, drawn off the main thread
        const int MiniRes = 128, MapRes = 384;
        Texture2D miniTex, mapTex;
        double miniX = double.NaN, miniZ, mapX, mapZ;
        float miniSpan = 900f, mapMetresPerPx = 16f;
        Task<Color32[]> miniJob, mapJob;
        double miniJobX, miniJobZ, mapJobX, mapJobZ;
        float mapJobScale;
        bool mapDirty = true;
        Vector2 journalScroll;
        string seedField = "";
        bool confirmForget;

        public void Init(WanderfieldWorld world)
        {
            w = world;
            miniTex = new Texture2D(MiniRes, MiniRes, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            mapTex = new Texture2D(MapRes, MapRes, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            white = ProceduralTextures.Solid(Color.white);
            panelTex = ProceduralTextures.Solid(Ink);
            arrowTex = MakeArrow();
        }

        static Texture2D MakeArrow()
        {
            const int s = 32;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    // triangle pointing up (texture y up)
                    float u = (x + 0.5f) / s - 0.5f, v = (y + 0.5f) / s;
                    bool inside = v > 0.12f && v < 0.92f && Mathf.Abs(u) < (0.92f - v) * 0.5f && !(v < 0.32f && Mathf.Abs(u) < (0.32f - v) * 1.1f);
                    t.SetPixel(x, y, inside ? Color.white : new Color(1, 1, 1, 0));
                }
            t.Apply();
            return t;
        }

        public void Toast(string kind, string text, ToastKind type)
        {
            toasts.Add(new ToastItem { kind = kind, text = text, type = type, t = Time.unscaledTime });
            if (toasts.Count > 3) toasts.RemoveAt(0);
        }

        // ------------------------------------------------------------------ per-frame logic

        void Update()
        {
            if (w == null || w.Player == null) return;

            if (In.Down(K.Escape)) mode = mode == Mode.Play ? Mode.Menu : Mode.Play;
            if (mode != Mode.Menu || GUIUtility.keyboardControl == 0)
            {
                if (In.Down(K.M)) { mode = mode == Mode.Map ? Mode.Play : Mode.Map; mapDirty = true; }
                if (In.Down(K.J)) mode = mode == Mode.Journal ? Mode.Play : Mode.Journal;
            }
            if (mode == Mode.Menu && seedField.Length == 0) seedField = WorldGen.SeedName;
            if (mode != Mode.Menu) { seedField = ""; confirmForget = false; }

            bool ui = mode != Mode.Play || w.Loading;
            w.Player.InputBlocked = ui;
            Cursor.lockState = ui ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = ui;

            if (mode == Mode.Play && In.Down(K.Plus)) miniSpan = Mathf.Max(300f, miniSpan / 1.5f);
            if (mode == Mode.Play && In.Down(K.Minus)) miniSpan = Mathf.Min(3000f, miniSpan * 1.5f);

            UpdateMinimap();
            if (mode == Mode.Map) UpdateMap();
            toasts.RemoveAll(t => Time.unscaledTime - t.t > 4f);
        }

        static Color32[] Render(double cx, double cz, float metresPerPx, int res)
        {
            var px = new Color32[res * res];
            Parallel.For(0, res, y =>
            {
                for (int x = 0; x < res; x++)
                    px[y * res + x] = WorldGen.MapColor(cx + (x - res / 2 + 0.5) * metresPerPx, cz + (y - res / 2 + 0.5) * metresPerPx);
            });
            return px;
        }

        void UpdateMinimap()
        {
            if (miniJob != null && miniJob.IsCompleted)
            {
                if (miniJob.Status == TaskStatus.RanToCompletion) { miniTex.SetPixels32(miniJob.Result); miniTex.Apply(false); miniX = miniJobX; miniZ = miniJobZ; }
                miniJob = null;
            }
            if (miniJob != null) return;
            double px = w.PlayerX, pz = w.PlayerZ;
            float mpp = miniSpan / MiniRes;
            if (!double.IsNaN(miniX) && Math.Abs(px - miniX) < miniSpan * 0.06 && Math.Abs(pz - miniZ) < miniSpan * 0.06 && Math.Abs(mpp - lastMiniScale) < 1e-3f) return;
            lastMiniScale = mpp;
            miniJobX = px; miniJobZ = pz;
            miniJob = Task.Run(() => Render(px, pz, mpp, MiniRes));
        }
        float lastMiniScale;

        void UpdateMap()
        {
            if (mapJob != null && mapJob.IsCompleted)
            {
                if (mapJob.Status == TaskStatus.RanToCompletion) { mapTex.SetPixels32(mapJob.Result); mapTex.Apply(false); mapX = mapJobX; mapZ = mapJobZ; mapMetresPerPxShown = mapJobScale; }
                mapJob = null;
            }
            if (mapJob != null || !mapDirty) return;
            mapDirty = false;
            double px = w.PlayerX, pz = w.PlayerZ;
            float mpp = mapMetresPerPx;
            mapJobX = px; mapJobZ = pz; mapJobScale = mpp;
            mapJob = Task.Run(() => Render(px, pz, mpp, MapRes));
        }
        float mapMetresPerPxShown = 16f;

        // ------------------------------------------------------------------ drawing

        void Styles()
        {
            if (panel != null) return;
            panel = new GUIStyle { normal = { background = panelTex }, padding = new RectOffset(16, 16, 12, 12), border = new RectOffset(1, 1, 1, 1) };
            title = new GUIStyle { fontSize = 26, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.92f, 0.95f, 0.91f) }, wordWrap = true };
            small = new GUIStyle { fontSize = 15, normal = { textColor = Muted }, wordWrap = true };
            mono = new GUIStyle(small) { fontSize = 14 };
            toastKind = new GUIStyle { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Amber } };
            toastText = new GUIStyle { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            big = new GUIStyle { fontSize = 44, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            center = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
            button = new GUIStyle(GUI.skin.button) { fontSize = 16, padding = new RectOffset(14, 14, 8, 8) };
            field = new GUIStyle(GUI.skin.textField) { fontSize = 18, padding = new RectOffset(10, 10, 8, 8) };
        }

        void Rect(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = old; }

        void OnGUI()
        {
            if (w == null || w.Player == null) return;
            Styles();
            scale = Mathf.Clamp(Screen.height / 1080f, 0.7f, 2.5f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            float W = Screen.width / scale, H = Screen.height / scale;

            if (w.Loading) { DrawLoading(W, H); return; }

            DrawRegion();
            DrawCompass(W);
            DrawMinimap(W);
            DrawToasts(W);
            DrawFooter(W, H);
            if (mode == Mode.Play) Rect(new Rect(W / 2 - 2, H / 2 - 2, 4, 4), new Color(1, 1, 1, 0.7f));
            if (mode == Mode.Menu) DrawMenu(W, H);
            if (mode == Mode.Journal) DrawJournal(W, H);
            if (mode == Mode.Map) DrawMap(W, H);
        }

        void DrawLoading(float W, float H)
        {
            Rect(new Rect(0, 0, W, H), new Color(0.04f, 0.06f, 0.09f, 1f));
            GUI.Label(new Rect(80, H / 2 - 90, W - 160, 60), "Wanderfield", big);
            GUI.Label(new Rect(82, H / 2 - 20, W - 160, 30), "Growing the land around you…", small);
            GUI.Label(new Rect(82, H / 2 + 12, W - 160, 30), "World seed  " + WorldGen.SeedName + "   ·   " + w.Streamer.LoadedCount + " tiles ready", mono);
        }

        static string Coord(double x, double z)
        {
            string ew = x >= 0 ? Math.Round(x) + " E" : Math.Round(-x) + " W";
            string ns = z >= 0 ? Math.Round(z) + " N" : Math.Round(-z) + " S";
            return ew + ", " + ns;
        }

        void DrawRegion()
        {
            var r = new Rect(24, 24, 380, 104);
            GUI.Box(r, GUIContent.none, panel);
            GUI.Label(new Rect(40, 34, 350, 34), w.RegionLabel, title);
            GUI.Label(new Rect(40, 70, 350, 22), WorldGen.BiomeNames[(int)w.CurrentBiome] + (w.Player.Swimming ? " · swimming" : "") + "   " + Coord(w.PlayerX, w.PlayerZ) + " m", mono);
            GUI.Label(new Rect(40, 94, 350, 22), "Day " + w.Sky.day + "  " + w.Sky.Clock + "   " + w.WeatherSystem.Label + (w.Sky.TimeLapse ? "   (time-lapse)" : ""), mono);
        }

        float Bearing(double dx, double dz) => (float)(Math.Atan2(dx, dz) * Mathf.Rad2Deg);

        void DrawCompass(float W)
        {
            float cw = Mathf.Min(640f, W - 900f);
            if (cw < 280f) cw = Mathf.Min(420f, W - 80f);
            var r = new Rect(W / 2 - cw / 2, 24, cw, 34);
            GUI.Box(r, GUIContent.none, panel);
            float yaw = w.Player.Yaw;
            string[] names = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            for (int i = 0; i < 8; i++)
            {
                float rel = Mathf.DeltaAngle(yaw, i * 45f);
                if (Mathf.Abs(rel) > 80f) continue;
                float x = r.center.x + rel / 90f * cw / 2f;
                var st = new GUIStyle(center) { fontSize = i % 2 == 0 ? 17 : 13, fontStyle = i % 2 == 0 ? FontStyle.Bold : FontStyle.Normal };
                st.normal.textColor = i == 0 ? new Color(0.95f, 0.5f, 0.4f) : new Color(0.9f, 0.93f, 0.9f);
                GUI.Label(new Rect(x - 20, r.y + 4, 40, 26), names[i], st);
            }
            double px = w.PlayerX, pz = w.PlayerZ;
            void Mark(double x, double z, Color c, float size)
            {
                float rel = Mathf.DeltaAngle(yaw, Bearing(x - px, z - pz));
                if (Mathf.Abs(rel) > 85f) return;
                float sx = r.center.x + rel / 90f * cw / 2f;
                Rect(new Rect(sx - size / 2, r.yMax - size - 2, size, size), c);
            }
            foreach (var f in w.Found)
            {
                double dx = f.x - px, dz = f.z - pz;
                if (dx * dx + dz * dz < 1500 * 1500) Mark(f.x, f.z, Amber, 7);
            }
            foreach (var lm in w.Streamer.ActiveLandmarks)
                if (!w.Found.Exists(f => f.id == lm.plan.id)) Mark(lm.plan.x, lm.plan.z, new Color(1, 1, 1, 0.75f), 5);
            if (w.CurrentWaypoint != null)
            {
                Mark(w.CurrentWaypoint.x, w.CurrentWaypoint.z, Cyan, 10);
                double dx = w.CurrentWaypoint.x - px, dz = w.CurrentWaypoint.z - pz;
                double d = Math.Sqrt(dx * dx + dz * dz);
                var cs = new GUIStyle(center) { normal = { textColor = Cyan } };
                GUI.Label(new Rect(r.x, r.yMax + 4, cw, 22), w.CurrentWaypoint.label + " · " + (d >= 1000 ? (d / 1000).ToString("0.0") + " km" : Math.Round(d) + " m"), cs);
            }
        }

        void DrawMinimap(float W)
        {
            const float size = 210f;
            var outer = new Rect(W - size - 24 - 12, 24, size + 12, size + 12);
            GUI.Box(outer, GUIContent.none, panel);
            var r = new Rect(outer.x + 6, outer.y + 6, size, size);
            if (!double.IsNaN(miniX))
            {
                // offset the cached image by how far the player has moved since it was drawn
                float mpp = miniSpan / MiniRes;
                float ox = (float)((w.PlayerX - miniX) / mpp) / MiniRes, oz = (float)((w.PlayerZ - miniZ) / mpp) / MiniRes;
                GUI.DrawTextureWithTexCoords(r, miniTex, new Rect(ox, oz, 1, 1));
            }
            double px = w.PlayerX, pz = w.PlayerZ;
            Vector2 ToMini(double x, double z) => new Vector2(r.center.x + (float)((x - px) / miniSpan) * size, r.center.y - (float)((z - pz) / miniSpan) * size);
            foreach (var f in w.Found)
            {
                var p = ToMini(f.x, f.z);
                if (r.Contains(p)) Rect(new Rect(p.x - 4, p.y - 4, 8, 8), Amber);
            }
            foreach (var lm in w.Streamer.ActiveLandmarks)
            {
                if (w.Found.Exists(f => f.id == lm.plan.id)) continue;
                var p = ToMini(lm.plan.x, lm.plan.z);
                if (r.Contains(p)) Rect(new Rect(p.x - 3, p.y - 3, 6, 6), new Color(1, 1, 1, 0.8f));
            }
            if (w.CurrentWaypoint != null)
            {
                var p = ToMini(w.CurrentWaypoint.x, w.CurrentWaypoint.z);
                p.x = Mathf.Clamp(p.x, r.x + 5, r.xMax - 5); p.y = Mathf.Clamp(p.y, r.y + 5, r.yMax - 5);
                Rect(new Rect(p.x - 5, p.y - 5, 10, 10), Cyan);
            }
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(w.Player.Yaw, r.center * scale);
            var old = GUI.color; GUI.color = new Color(0.9f, 0.4f, 0.28f);
            GUI.DrawTexture(new Rect(r.center.x - 10, r.center.y - 10, 20, 20), arrowTex);
            GUI.color = old;
            GUI.matrix = m;
            GUI.Label(new Rect(r.x, r.y + 2, size, 18), "N", new GUIStyle(center) { fontStyle = FontStyle.Bold, normal = { textColor = Color.white } });
            var tr = new Rect(outer.x, outer.yMax + 8, size + 12, 30);
            GUI.Box(tr, GUIContent.none, panel);
            GUI.Label(new Rect(tr.x + 12, tr.y + 5, size, 22), w.Relics.Count + " relics   ·   " + w.Found.Count + " landmarks", mono);
        }

        void DrawToasts(float W)
        {
            float y = 110;
            foreach (var t in toasts)
            {
                float age = Time.unscaledTime - t.t;
                float a = Mathf.Clamp01(age * 4f) * Mathf.Clamp01((4f - age) * 2f);
                var old = GUI.color; GUI.color = new Color(1, 1, 1, a);
                var r = new Rect(W / 2 - 260, y, 520, 66);
                GUI.Box(r, GUIContent.none, panel);
                toastKind.normal.textColor = t.type == ToastKind.Relic ? Cyan : Amber;
                GUI.Label(new Rect(r.x, r.y + 8, r.width, 18), t.kind.ToUpperInvariant(), toastKind);
                GUI.Label(new Rect(r.x, r.y + 26, r.width, 34), t.text, toastText);
                GUI.color = old;
                y += 74;
            }
        }

        void DrawFooter(float W, float H)
        {
            var r = new Rect(24, H - 58, 250, 34);
            GUI.Box(r, GUIContent.none, panel);
            GUI.Label(new Rect(36, H - 51, 80, 20), "Stamina", mono);
            Rect(new Rect(110, H - 45, 150, 8), new Color(1, 1, 1, 0.12f));
            Rect(new Rect(110, H - 45, 150 * w.Player.Stamina, 8), w.Player.Exhausted ? new Color(0.89f, 0.45f, 0.36f) : Amber);
            GUI.Label(new Rect(W - 760, H - 50, 736, 22), "WASD move · Shift run · Space jump · F lantern · M map · J journal · hold T time-lapse · Esc menu",
                new GUIStyle(mono) { alignment = TextAnchor.MiddleRight });
        }

        Rect Sheet(float W, float H, float width, float height, string heading)
        {
            Rect(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.45f));
            var r = new Rect(W / 2 - width / 2, H / 2 - height / 2, width, height);
            GUI.Box(r, GUIContent.none, new GUIStyle(panel) { normal = { background = ProceduralSolid } });
            GUI.Label(new Rect(r.x + 28, r.y + 22, width - 160, 40), heading, new GUIStyle(title) { fontSize = 30 });
            if (GUI.Button(new Rect(r.xMax - 120, r.y + 22, 96, 36), "Close", button)) mode = Mode.Play;
            return r;
        }

        Texture2D solidSheet;
        Texture2D ProceduralSolid => solidSheet != null ? solidSheet : (solidSheet = ProceduralTextures.Solid(new Color(0.07f, 0.1f, 0.14f, 0.97f)));

        void DrawMenu(float W, float H)
        {
            var r = Sheet(W, H, 560, 520, "Wanderfield");
            float x = r.x + 28, y = r.y + 76, cw = r.width - 56;
            GUI.Label(new Rect(x, y, cw, 44), "An endless world grown from a seed. The same seed always grows the same land.", small); y += 54;
            GUI.Label(new Rect(x, y, cw, 20), "WORLD SEED", mono); y += 24;
            GUI.SetNextControlName("seed");
            seedField = WanderfieldWorld.Clean(GUI.TextField(new Rect(x, y, cw, 40), seedField, 32, field)); y += 52;
            if (GUI.Button(new Rect(x, y, 240, 40), "Travel to this world", button) && seedField.Length > 0) { w.LoadWorld(seedField); mode = Mode.Play; }
            if (GUI.Button(new Rect(x + 252, y, 160, 40), "Random seed", button)) seedField = WanderfieldWorld.RandomSeed();
            y += 62;
            GUI.Label(new Rect(x, y, cw, 20), "VIEW DISTANCE  " + (w.viewRadius * 2 + 1) * TerrainStreamer.Size + " m", mono); y += 22;
            int vr = Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(x, y, cw, 20), w.viewRadius, 1, 4));
            if (vr != w.viewRadius) w.ApplyViewRadius(vr);
            y += 30;
            GUI.Label(new Rect(x, y, cw, 20), "MOUSE SENSITIVITY  " + w.Player.mouseSensitivity.ToString("0.0"), mono); y += 22;
            w.Player.mouseSensitivity = GUI.HorizontalSlider(new Rect(x, y, cw, 20), w.Player.mouseSensitivity, 0.3f, 6f);
            y += 36;
            if (GUI.Button(new Rect(x, y, 180, 40), "Return to spawn", button)) { w.ReturnToSpawn(); mode = Mode.Play; }
            if (GUI.Button(new Rect(x + 192, y, 200, 40), confirmForget ? "Erase progress" : "Forget this world", button))
            {
                if (confirmForget) { w.ForgetWorld(); mode = Mode.Play; confirmForget = false; }
                else confirmForget = true;
            }
            y += 50;
            if (confirmForget) GUI.Label(new Rect(x, y, cw, 22), "Press again to erase your journal, relics and position for this seed.", small);
            if (GUI.Button(new Rect(r.xMax - 300, r.yMax - 62, 130, 40), "Resume", button)) mode = Mode.Play;
            if (GUI.Button(new Rect(r.xMax - 158, r.yMax - 62, 130, 40), "Quit", button)) { w.SaveNow(); Application.Quit(); }
        }

        void DrawJournal(float W, float H)
        {
            var r = Sheet(W, H, 620, Mathf.Min(680, H - 80), "Journal");
            float x = r.x + 28, y = r.y + 76, cw = r.width - 56;
            string stats = "Day " + w.Sky.day + "   ·   " + (w.Player.DistanceWalked / 1000f).ToString("0.0") + " km walked   ·   " + w.Relics.Count + " relics   ·   " + w.Found.Count + " landmarks";
            GUI.Label(new Rect(x, y, cw, 22), stats, mono); y += 36;
            if (w.Found.Count == 0)
            {
                GUI.Label(new Rect(x, y, cw, 60), "Nothing logged yet. Walk up to a village, shrine, ruin or tower and it will be written here with where you found it.", small);
                return;
            }
            var view = new Rect(x, y, cw, r.yMax - y - 20);
            var content = new Rect(0, 0, cw - 20, w.Found.Count * 62);
            journalScroll = GUI.BeginScrollView(view, journalScroll, content);
            double px = w.PlayerX, pz = w.PlayerZ;
            for (int i = w.Found.Count - 1, row = 0; i >= 0; i--, row++)
            {
                var f = w.Found[i];
                float ry = row * 62;
                Rect(new Rect(0, ry, content.width, 1), new Color(1, 1, 1, 0.12f));
                GUI.Label(new Rect(0, ry + 8, content.width - 150, 26), f.title, new GUIStyle(title) { fontSize = 19 });
                double d = Math.Sqrt((f.x - px) * (f.x - px) + (f.z - pz) * (f.z - pz));
                GUI.Label(new Rect(0, ry + 34, content.width - 150, 22), WorldGen.LandmarkLabel(f.type) + " · " + Coord(f.x, f.z) + " · " + (d >= 1000 ? (d / 1000).ToString("0.0") + " km" : Math.Round(d) + " m") + " away · day " + f.day, mono);
                if (GUI.Button(new Rect(content.width - 130, ry + 12, 120, 36), "Waypoint", button))
                {
                    w.CurrentWaypoint = new Waypoint { x = f.x, z = f.z, label = f.title };
                    mode = Mode.Play;
                }
            }
            GUI.EndScrollView();
        }

        void DrawMap(float W, float H)
        {
            Rect(new Rect(0, 0, W, H), new Color(0.03f, 0.06f, 0.1f, 0.96f));
            float size = Mathf.Min(W - 80, H - 150);
            var r = new Rect(W / 2 - size / 2, 100, size, size);
            GUI.Label(new Rect(40, 30, 300, 40), "Map", new GUIStyle(title) { fontSize = 30 });
            GUI.Label(new Rect(140, 40, 700, 24), "Click to set a waypoint · " + Mathf.RoundToInt(mapMetresPerPx * MapRes / 1000f) + " km across", small);
            if (GUI.Button(new Rect(W - 360, 30, 50, 38), "−", button)) { mapMetresPerPx = Mathf.Min(128f, mapMetresPerPx * 2f); mapDirty = true; }
            if (GUI.Button(new Rect(W - 302, 30, 50, 38), "+", button)) { mapMetresPerPx = Mathf.Max(2f, mapMetresPerPx / 2f); mapDirty = true; }
            if (GUI.Button(new Rect(W - 244, 30, 90, 38), "Redraw", button)) mapDirty = true;
            if (GUI.Button(new Rect(W - 146, 30, 110, 38), "Close", button)) mode = Mode.Play;

            GUI.DrawTexture(r, mapTex);
            if (mapJob != null) GUI.Label(new Rect(r.x, r.yMax + 8, r.width, 22), "Drawing map…", center);

            float mpp = mapMetresPerPxShown;
            double span = mpp * MapRes;
            Vector2 ToMap(double x, double z) => new Vector2(r.center.x + (float)((x - mapX) / span) * r.width, r.center.y - (float)((z - mapZ) / span) * r.height);
            var label = new GUIStyle(mono) { normal = { textColor = Color.white }, alignment = TextAnchor.UpperCenter };
            foreach (var f in w.Found)
            {
                var p = ToMap(f.x, f.z);
                if (!r.Contains(p)) continue;
                Rect(new Rect(p.x - 5, p.y - 5, 10, 10), Amber);
                if (mpp <= 16f) GUI.Label(new Rect(p.x - 120, p.y + 7, 240, 20), f.title, label);
            }
            var sp = ToMap(w.SpawnX, w.SpawnZ);
            if (r.Contains(sp)) Rect(new Rect(sp.x - 3, sp.y - 3, 6, 6), Color.white);
            if (w.CurrentWaypoint != null)
            {
                var p = ToMap(w.CurrentWaypoint.x, w.CurrentWaypoint.z);
                if (r.Contains(p)) Rect(new Rect(p.x - 6, p.y - 6, 12, 12), Cyan);
            }
            var me = ToMap(w.PlayerX, w.PlayerZ);
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(w.Player.Yaw, me * scale);
            var old = GUI.color; GUI.color = new Color(0.95f, 0.4f, 0.28f);
            GUI.DrawTexture(new Rect(me.x - 12, me.y - 12, 24, 24), arrowTex);
            GUI.color = old; GUI.matrix = m;

            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition))
            {
                double wx = mapX + (e.mousePosition.x - r.center.x) / r.width * span;
                double wz = mapZ - (e.mousePosition.y - r.center.y) / r.height * span;
                string labelText = "Marked point";
                foreach (var f in w.Found)
                    if (Vector2.Distance(ToMap(f.x, f.z), e.mousePosition) < 12) { wx = f.x; wz = f.z; labelText = f.title; break; }
                w.CurrentWaypoint = new Waypoint { x = wx, z = wz, label = labelText };
                e.Use();
            }
        }
    }
}
