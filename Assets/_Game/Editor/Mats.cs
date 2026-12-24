using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Yanlama.EditorTools
{
    /// Ada göre HDRP malzemesi üretir; aynı ad her yerde aynı varlığı döndürür.
    public static class Mats
    {
        const string Dir = "Assets/_Game/Art/Materials", Tex = "Assets/_Game/Art/Textures/";
        static readonly Dictionary<string, Material> cache = new();
        public static Texture2D T(string n)
        {
            foreach (var e in new[]{".jpg", ".png"})
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + n + e);
                if (t)
                    return t;
            }

            return null;
        }

        static Color H(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h, out var c);
            return c;
        }

        public static Material New(string n, string shader = "HDRP/Lit")
        {
            var p = $"{Dir}/{n}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m)
            {
                m = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(m, p);
            }
            else
            {
                var f = new Material(Shader.Find(shader));
                m.shader = f.shader;
                m.CopyPropertiesFromMaterial(f);
                m.shaderKeywords = f.shaderKeywords;
                Object.DestroyImmediate(f);
            }

            m.enableInstancing = true;
            return m;
        }

        static Material Lit(string n, string hex, float metal, float smooth, float coat = 0, string tex = null, float tile = 1, float nrm = 1, bool two = false, string tint = null)
        {
            var m = New(n);
            m.SetColor("_BaseColor", H(hex));
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_CoatMask", coat);
            if (tex != null)
            {
                var d = T(tex + "_d");
                if (d && tint == null)
                    m.SetTexture("_BaseColorMap", d);
                var nn = T(tex + "_n");
                if (nn)
                {
                    m.SetTexture("_NormalMap", nn);
                    m.SetFloat("_NormalScale", nrm);
                }

                var mk = T(tex + "_m");
                if (mk)
                {
                    m.SetTexture("_MaskMap", mk);
                    m.SetFloat("_SmoothnessRemapMax", smooth);
                    m.SetFloat("_MetallicRemapMax", metal);
                }

                m.SetTextureScale("_BaseColorMap", Vector2.one * tile);
            }

            if (two)
            {
                m.SetFloat("_DoubleSidedEnable", 1);
                m.doubleSidedGI = true;
            }

            HDMaterial.ValidateMaterial(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Glass(string n, string hex, float a, float smooth = .97f, float metal = 0, bool pre = false)
        {
            var m = New(n);
            var c = H(hex);
            c.a = a;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_SurfaceType", 1);
            m.SetFloat("_BlendMode", 0);
            m.SetFloat("_EnableBlendModePreserveSpecularLighting", 1);
            m.SetFloat("_TransparentCullMode", 2);
            m.SetFloat("_ZWrite", 0);
            m.SetFloat("_ReceivesSSRTransparent", 0);
            if (pre)
                m.SetFloat("_TransparentDepthPrepassEnable", 1);
            HDMaterial.ValidateMaterial(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Emis(Material m, string hex, float nits, float weight = 1)
        {
            m.SetFloat("_UseEmissiveIntensity", 1);
            m.SetColor("_EmissiveColorLDR", H(hex));
            m.SetFloat("_EmissiveIntensity", nits);
            m.SetFloat("_EmissiveIntensityUnit", 0);
            m.SetColor("_EmissiveColor", H(hex).linear * nits);
            m.SetFloat("_EmissiveExposureWeight", weight);
            HDMaterial.ValidateMaterial(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static void Clear() => cache.Clear();
        public static Material Get(string n)
        {
            if (cache.TryGetValue(n, out var m) && m)
                return m;
            m = Make(n);
            if (!m)
            {
                Debug.LogWarning("Tanımsız malzeme: " + n);
                m = Lit(n, "FF00FF", 0, .5f);
            }

            cache[n] = m;
            return m;
        }

        static Material Make(string n)
        {
            switch (n)
            {
                case "paint":
                {
                    var m = Lit(n, "A80F14", .42f, .70f, 1, "flake", 60, .16f, false, "x");
                    return m;
                }

                case "kit":
                    return Lit(n, "0C0C0D", 0, .62f, .6f);
                case "black":
                    return Lit(n, "0B0B0C", 0, .35f);
                case "blackplastic":
                    return Lit(n, "151516", 0, .42f, 0, "fabric_leather_01", 6, .35f, false, "x");
                case "blackgloss":
                    return Lit(n, "070708", 0, .82f);
                case "void":
                    return Lit(n, "030303", 0, .1f);
                case "rubber":
                    return Lit(n, "0D0D0D", 0, .38f);
                case "under":
                    return Lit(n, "070707", 0, .18f, 0, null, 1, 1, true);
                case "underm":
                    return Lit(n, "3A3632", .7f, .35f, 0, "rust_coarse_01", 3, .5f, false, "x");
                case "chrome":
                    return Lit(n, "E6E6E8", 1, .93f);
                case "metal":
                    return Lit(n, "8A8B8E", 1, .72f);
                case "alu":
                    return Lit(n, "B9BBC0", 1, .66f);
                case "steel":
                    return Lit(n, "6B6C70", 1, .55f);
                case "disc":
                    return Lit(n, "77787C", 1, .70f);
                case "caliper":
                    return Lit(n, "A01015", .1f, .7f, .5f);
                case "castiron":
                    return Lit(n, "3B3A3A", .8f, .35f);
                case "rim":
                    return Lit(n, "C4C6CB", .95f, .78f, .5f);
                case "rimlip":
                    return Lit(n, "EDEDF0", 1, .92f);
                case "mirror":
                    return Lit(n, "F4F6F8", 1, .985f);
                case "reflector":
                    return Lit(n, "F2F2F4", 1, .90f, 0, null, 1, 1, true);
                case "lampback":
                    return Lit(n, "4A4B4E", .9f, .75f, 0, null, 1, 1, true);
                case "glass":
                    return Glass(n, "0B100E", .16f);
                case "lens":
                    return Glass(n, "DCE6EA", .06f, .96f);
                case "bulb_head":
                case "bulb_head_l":
                    return Emis(Lit(n, "F5F5F5", 0, .9f), "FFF1D6", 0);
                case "tail_red":
                    return Emis(Lit(n, "7A0508", 0, .88f, 1, "ribs", 1, .8f, false, "x"), "FF1A10", 0);
                case "tail_amber":
                    return Emis(Lit(n, "C24A06", 0, .88f, 1, "ribs", 1, .8f, false, "x"), "FF8A10", 0);
                case "tail_white":
                    return Emis(Lit(n, "C9CBCD", 0, .88f, 1, "ribs", 1, .8f, false, "x"), "FFFFFF", 0);
                case "neon":
                    return Emis(Lit(n, "202020", 0, .8f), "2D6BFF", 0);
                case "plate":
                {
                    var m = Lit(n, "FFFFFF", 0, .55f);
                    m.SetTexture("_BaseColorMap", T("plate_d"));
                    return m;
                }

                case "sunstrip":
                {
                    var m = Lit(n, "FFFFFF", 0, .75f);
                    m.SetTexture("_BaseColorMap", T("sunstrip_d"));
                    return m;
                }
            }

            return MatsMore.Make(n);
        }

        public static Material LitPub(string n, string hex, float metal, float smooth, float coat = 0, string tex = null, float tile = 1, float nrm = 1, bool two = false, string tint = null) => Lit(n, hex, metal, smooth, coat, tex, tile, nrm, two, tint);
        public static Material GlassPub(string n, string hex, float a, float smooth = .97f) => Glass(n, hex, a, smooth);
    }
}
