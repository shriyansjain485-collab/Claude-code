using System.Collections.Generic;
using System.IO;
using PiyaElite.Core.Build;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PiyaElite.EditorTools
{
    /// <summary>
    /// Turns MaterialCatalog keys into URP Lit material assets (Materials/Generated). Plain colours in Phase 1;
    /// Phase 2 adds PBR texture sets by MatDef.TextureSet. The leaf card texture is generated here so foliage renders correctly.
    /// </summary>
    public static class MaterialLibrary
    {
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static Texture2D leafTexture;

        public static void ClearCache() { cache.Clear(); leafTexture = null; }

        public static Material Get(string key)
        {
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            ProjectPaths.Ensure(ProjectPaths.GeneratedMaterials);
            string path = $"{ProjectPaths.GeneratedMaterials}/{Safe(key)}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = m == null;
            if (created) m = new Material(LitShader());
            Apply(m, MaterialCatalog.Get(key));
            if (created) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            cache[key] = m;
            return m;
        }

        public static Material[] Get(IList<string> keys)
        {
            var a = new Material[keys.Count];
            for (int i = 0; i < keys.Count; i++) a[i] = Get(keys[i]);
            return a;
        }

        static Shader LitShader()
        {
            var s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) Debug.LogWarning("Piya Elite: URP Lit shader not found. Is the project using the Universal Render Pipeline?");
            return s != null ? s : Shader.Find("Standard");
        }

        static string Safe(string key) => key.Replace('/', '_').Replace('#', '_');

        static Color Hex(uint rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);

        static void Apply(Material m, MatDef d)
        {
            var c = Hex(d.Color);
            c.a = (float)d.Opacity;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", Mathf.Clamp01(1f - (float)d.Rough));
            m.SetFloat("_Metallic", (float)d.Metal);
            m.enableInstancing = true;

            if (d.EmissiveIntensity > 0)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Hex(d.Emissive) * (float)d.EmissiveIntensity);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            // surface: opaque / alpha-clipped / transparent
            if (d.Opacity < 1)
            {
                m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.DisableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                m.SetFloat("_Surface", 0);
                m.SetOverrideTag("RenderType", d.AlphaClip ? "TransparentCutout" : "Opaque");
                m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.Zero);
                m.SetFloat("_ZWrite", 1);
                m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                if (d.AlphaClip)
                {
                    m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", .45f);
                    m.EnableKeyword("_ALPHATEST_ON");
                    m.renderQueue = (int)RenderQueue.AlphaTest;
                }
                else
                {
                    m.SetFloat("_AlphaClip", 0);
                    m.DisableKeyword("_ALPHATEST_ON");
                    m.renderQueue = -1;
                }
            }
            m.SetFloat("_Cull", d.DoubleSided ? (float)CullMode.Off : (float)CullMode.Back);
            m.doubleSidedGI = d.DoubleSided;

            if (d.TextureSet == "leaf")
            {
                m.SetTexture("_BaseMap", LeafTexture());
                m.SetTextureScale("_BaseMap", Vector2.one);
            }
        }

        /// <summary>Procedural leaf cluster with alpha (port of T.leaf in index.html): 14 tapered leaves with a midrib.</summary>
        public static Texture2D LeafTexture()
        {
            if (leafTexture != null) return leafTexture;
            string path = ProjectPaths.GeneratedTextures + "/leaf_cluster.png";
            leafTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (leafTexture != null) return leafTexture;

            ProjectPaths.Ensure(ProjectPaths.GeneratedTextures);
            const int S = 256;
            var px = new Color32[S * S];
            var rnd = new PiyaElite.Core.Math3.SeededRandom(4242);
            for (int k = 0; k < 14; k++)
            {
                double a = rnd.Range(0, 6.28), r = rnd.Range(30, 105), cx = 128 + System.Math.Cos(a) * r * .6, cy = 128 + System.Math.Sin(a) * r * .6;
                double L = rnd.Range(40, 70), Wd = L * rnd.Range(.32, .45), rot = a + 1.57, hue = rnd.Range(95, 120) / 360.0, l = rnd.Range(26, 40) / 100.0;
                double cs = System.Math.Cos(rot), sn = System.Math.Sin(rot);
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        double dx = x - cx, dy = y - cy, u = dx * cs + dy * sn, v = -dx * sn + dy * cs;   // v along the leaf
                        double t = (v + L) / (1.6 * L);                                                   // 0 at tip, 1 at base
                        if (t < 0 || t > 1) continue;
                        double half = Wd * System.Math.Sin(System.Math.PI * System.Math.Pow(t, .8)) * .55;
                        if (System.Math.Abs(u) > half) continue;
                        double shade = l + .06 - System.Math.Abs(u) / System.Math.Max(1, half) * .14;
                        if (System.Math.Abs(u) < .8) shade -= .06;                                          // midrib
                        var col = Color.HSVToRGB((float)hue, .5f, (float)System.Math.Min(1, shade * 1.9));
                        px[y * S + x] = new Color32((byte)(col.r * 255), (byte)(col.g * 255), (byte)(col.b * 255), 255);
                    }
            }
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true);
            tex.SetPixels32(px); tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.alphaIsTransparency = true; imp.mipmapEnabled = true; imp.wrapMode = TextureWrapMode.Repeat; imp.sRGBTexture = true;
            imp.SaveAndReimport();
            leafTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            return leafTexture;
        }
    }
}
