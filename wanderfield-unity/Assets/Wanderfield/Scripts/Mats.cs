using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wanderfield
{
    /// <summary>
    /// Builds materials for whichever render pipeline the project uses (URP or built-in),
    /// so the game needs no material assets and no package-specific code.
    /// </summary>
    public static class Mats
    {
        public static bool URP => GraphicsSettings.currentRenderPipeline != null;

        static Shader Find(params string[] names)
        {
            foreach (var n in names)
            {
                var s = Shader.Find(n);
                if (s != null) return s;
            }
            Debug.LogWarning("[Wanderfield] None of these shaders were found: " + string.Join(", ", names));
            return Shader.Find("Hidden/InternalErrorShader");
        }

        public static Shader LitShader => URP ? Find("Universal Render Pipeline/Lit", "Standard") : Find("Standard");

        public static Material Lit(string name, Texture2D albedo, Color tint, float smoothness = 0.15f, Texture2D normal = null,
                                   float normalScale = 1f, bool cutout = false, float metallic = 0f)
        {
            var m = new Material(LitShader) { name = name };
            if (albedo != null)
            {
                m.SetTexture("_BaseMap", albedo);
                m.SetTexture("_MainTex", albedo);
            }
            m.SetColor("_BaseColor", tint);
            m.SetColor("_Color", tint);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Glossiness", smoothness);
            m.SetFloat("_Metallic", metallic);
            if (normal != null)
            {
                m.SetTexture("_BumpMap", normal);
                m.SetFloat("_BumpScale", normalScale);
                m.EnableKeyword("_NORMALMAP");
            }
            if (cutout)
            {
                m.SetFloat("_Cutoff", 0.42f);
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Mode", 1f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.SetOverrideTag("RenderType", "TransparentCutout");
                m.renderQueue = (int)RenderQueue.AlphaTest;
            }
            m.enableInstancing = true;
            return m;
        }

        public static Material Emissive(string name, Color baseColor, Color emission)
        {
            var m = Lit(name, null, baseColor, 0.85f);
            m.SetColor("_EmissionColor", emission);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            return m;
        }

        public static Material Water(Texture2D normal)
        {
            var m = Lit("Water", null, new Color(0.08f, 0.26f, 0.36f, 0.82f), 0.93f, normal, 0.55f);
            if (URP)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            else
            {
                m.SetFloat("_Mode", 3f);
                m.SetFloat("_SrcBlend", (float)BlendMode.One);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        public static Material Particle(string name, Texture2D tex, bool additive)
        {
            Material m;
            if (URP)
            {
                m = new Material(Find("Universal Render Pipeline/Particles/Unlit", "Universal Render Pipeline/Unlit")) { name = name };
                m.SetTexture("_BaseMap", tex);
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", additive ? 2f : 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
            }
            else
            {
                m = new Material(Find(additive ? "Legacy Shaders/Particles/Additive" : "Legacy Shaders/Particles/Alpha Blended", "Particles/Standard Unlit")) { name = name };
                m.SetTexture("_MainTex", tex);
                m.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
            }
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        public static Material TerrainMaterial()
        {
            if (!URP) return null; // built-in pipeline uses its default terrain material
            var m = new Material(Find("Universal Render Pipeline/Terrain/Lit", "Nature/Terrain/Standard")) { name = "Terrain" };
            m.EnableKeyword("_NORMALMAP");
            m.enableInstancing = true;
            return m;
        }

        public static Material Sky()
        {
            var s = Shader.Find("Wanderfield/Sky");
            if (s == null) s = Shader.Find("Skybox/Procedural");
            return new Material(s) { name = "Sky" };
        }

        // ------------------------------------------------------------------ URP post-processing via reflection

        static Type FindType(string fullName)
        {
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = a.GetType(fullName, false);
                if (t != null) return t;
            }
            return null;
        }

        static void SetMember(object target, string name, object value)
        {
            if (target == null) return;
            var t = target.GetType();
            var p = t.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (p != null && p.CanWrite) { p.SetValue(target, value); return; }
            var f = t.GetField(name, BindingFlags.Public | BindingFlags.Instance);
            if (f != null) f.SetValue(target, value);
        }

        static object GetMember(object target, string name)
        {
            var t = target.GetType();
            var f = t.GetField(name, BindingFlags.Public | BindingFlags.Instance);
            if (f != null) return f.GetValue(target);
            var p = t.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            return p != null ? p.GetValue(target) : null;
        }

        static void Param(object component, string field, object value)
        {
            if (component == null) return;
            var param = GetMember(component, field);
            if (param == null) return;
            MethodInfo ov = null;
            foreach (var m in param.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance))
                if (m.Name == "Override" && m.GetParameters().Length == 1) { ov = m; break; }
            if (ov == null) return;
            var pt = ov.GetParameters()[0].ParameterType;
            object v = value;
            if (pt.IsEnum && value is string s) v = Enum.Parse(pt, s);
            else if (!pt.IsInstanceOfType(value)) v = Convert.ChangeType(value, pt);
            ov.Invoke(param, new[] { v });
        }

        /// <summary>Adds a global URP Volume with bloom, ACES tonemapping and a light grade. Does nothing on the built-in pipeline.</summary>
        public static void SetupPostProcessing(Camera cam)
        {
            if (!URP) return;
            try
            {
                var volT = FindType("UnityEngine.Rendering.Volume");
                var profT = FindType("UnityEngine.Rendering.VolumeProfile");
                if (volT == null || profT == null) return;

                var camDataT = FindType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData");
                if (camDataT != null)
                {
                    var data = cam.GetComponent(camDataT) ?? cam.gameObject.AddComponent(camDataT);
                    SetMember(data, "renderPostProcessing", true);
                    var aaT = FindType("UnityEngine.Rendering.Universal.AntialiasingMode");
                    if (aaT != null) SetMember(data, "antialiasing", Enum.Parse(aaT, "SubpixelMorphologicalAntiAliasing"));
                }

                var go = new GameObject("Wanderfield Post FX");
                var vol = go.AddComponent(volT);
                SetMember(vol, "isGlobal", true);
                SetMember(vol, "priority", 10f);
                var profile = ScriptableObject.CreateInstance(profT);
                SetMember(vol, "sharedProfile", profile);
                var add = profT.GetMethod("Add", new[] { typeof(Type), typeof(bool) });
                if (add == null) return;

                object Add(string typeName)
                {
                    var t = FindType(typeName);
                    return t == null ? null : add.Invoke(profile, new object[] { t, true });
                }

                var bloom = Add("UnityEngine.Rendering.Universal.Bloom");
                Param(bloom, "threshold", 1.05f);
                Param(bloom, "intensity", 0.55f);
                Param(bloom, "scatter", 0.65f);

                var tone = Add("UnityEngine.Rendering.Universal.Tonemapping");
                Param(tone, "mode", "ACES");

                var grade = Add("UnityEngine.Rendering.Universal.ColorAdjustments");
                Param(grade, "postExposure", 0.25f);
                Param(grade, "contrast", 8f);
                Param(grade, "saturation", 12f);

                var vig = Add("UnityEngine.Rendering.Universal.Vignette");
                Param(vig, "intensity", 0.22f);
                Param(vig, "smoothness", 0.4f);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Wanderfield] Post-processing setup skipped: " + e.Message);
            }
        }

        /// <summary>Turns off scene Volumes we did not create, so the template's own grading does not stack on ours.</summary>
        public static void DisableOtherVolumes()
        {
            var volT = FindType("UnityEngine.Rendering.Volume");
            if (volT == null) return;
            foreach (var o in UnityEngine.Object.FindObjectsByType(volT, FindObjectsSortMode.None))
                if (o is Behaviour b && b.gameObject.name != "Wanderfield Post FX") b.enabled = false;
        }
    }
}
