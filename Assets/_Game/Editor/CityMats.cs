using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Yanlama.EditorTools
{
    /// Mahalle malzemeleri. UV metre cinsinden; m = dokunun kapladığı metre.
    public static class CityMats
    {
        static Material L(string n, string hex, float sm, string tex, float m, float nrm = 1, float metal = 0, bool two = false) => Mats.LitPub(n, hex, metal, sm, 0, tex, 1f / m, nrm, two);
        static Material Raw(string n, string tex, float sm, float metal = 0, float tile = 1)
        {
            var m = Mats.LitPub(n, "FFFFFF", metal, sm);
            m.SetTexture("_BaseColorMap", Mats.T(tex));
            m.SetTextureScale("_BaseColorMap", Vector2.one * tile);
            return m;
        }

        static Material Cut(Material m, float c, bool two = false)
        {
            m.SetFloat("_AlphaCutoffEnable", 1);
            m.SetFloat("_AlphaCutoff", c);
            if (two)
            {
                m.SetFloat("_DoubleSidedEnable", 1);
                m.SetFloat("_DoubleSidedNormalMode", 1);
            }

            HDMaterial.ValidateMaterial(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Leaf(Material m, float cut)
        {
            m.SetFloat("_MaterialID", 5);
            m.SetFloat("_TransmissionEnable", 1);
            var dp = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/FoliageDiffusionProfile.asset");
            HDMaterial.SetDiffusionProfile(m, dp as DiffusionProfileSettings);
            m.SetFloat("_Thickness", .35f);
            return Cut(m, cut, true);
        }

        static Material Glow(Material m, string map, string hex)
        {
            m.SetTexture("_EmissiveColorMap", Mats.T(map));
            m.SetFloat("_EmissiveExposureWeight", 1);
            m.SetColor("_EmissiveColor", Color.black);
            HDMaterial.ValidateMaterial(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Make(string n)
        {
            switch (n)
            {
                case "asfalt":
                    return L(n, "FFFFFF", .42f, "asphalt_02", 3.2f, 1.1f);
                case "asfalt2":
                    return L(n, "D8D8DA", .40f, "asphalt_02", 4.6f, 1.1f);
                // Yanlama alanının üç ayrı dökümü: ikindi güneşi sıcak olduğu için ton hafif soğuk ki asfalt gri kalsın
                case "alan_a":
                    return L(n, "9CA5B1", .36f, "asphalt_02", 4.6f, 1.2f);
                case "alan_b":
                    return L(n, "868F9C", .34f, "asphalt_02", 6.1f, 1.2f);
                case "alan_c":
                    return L(n, "77828F", .34f, "asphalt_06", 5.2f, 1.4f);
                case "derz":
                    return Mats.LitPub(n, "17181A", 0, .42f);
                case "cizgi_eski":
                    return Saydam(n, "cizgi_eski_d", .35f);
                case "iz_eski":
                    return Saydam(n, "iz_eski_d", .3f);
                case "yama_eski":
                {
                    var m = Cut(L2(n, "yama_d", "asphalt_06", .40f), .4f);
                    m.SetColor("_BaseColor", new Color(1.5f, 1.5f, 1.5f));
                    return m;
                }

                case "lastikk":
                    return Mats.LitPub(n, "161718", 0, .38f);
                case "alan_beyaz":
                    return Mats.LitPub(n, "C9C7BF", 0, .4f);
                case "alan_kirmizi":
                    return Mats.LitPub(n, "9A2420", 0, .4f);
                case "duba":
                    return Mats.LitPub(n, "D9491A", 0, .45f);
                case "copyesil":
                    return L(n, "3E5B45", .42f, "metal_plate", 1.4f, .5f, .2f);
                case "konteyner_m":
                    return L(n, "35597A", .42f, "painted_metal_shutter", 2.4f, .25f, .1f);
                case "konteyner_mk":
                    return Mats.LitPub(n, "263F57", .2f, .45f);
                case "konteyner_k":
                    return L(n, "8C4632", .38f, "painted_metal_shutter", 2.4f, .25f, .1f);
                case "konteyner_kk":
                    return Mats.LitPub(n, "5E3024", .2f, .4f);
                case "parke":
                    return L(n, "FFFFFF", .42f, "interlocking_concrete_pavers", 2.2f, 1.1f);
                case "parke2":
                    return L(n, "FFFFFF", .42f, "concrete_pavers_02", 2.4f);
                case "curb":
                    return L(n, "F0EEEA", .38f, "granular_concrete", 1.6f);
                case "beton":
                    return L(n, "F2F0EC", .38f, "concrete_floor_worn_001", 4f);
                case "toprak":
                    return L(n, "FFFFFF", .30f, "brown_mud_leaves_01", 3.5f, 1.2f);
                case "cim":
                    return L(n, "FFFFFF", .32f, "sparse_grass", 2.6f, 1.3f);
                case "cizgi":
                    return Cut(Raw(n, "cizgi_d", .42f, 0, .5f), .36f);
                case "yama":
                    return Cut(L2(n, "yama_d", "asphalt_06", .40f), .4f);
                case "leke":
                    return Saydam(n, "leke_d", .5f);
                case "g_temas":
                {
                    var m = Mats.New(n, "HDRP/Unlit");
                    m.SetFloat("_SurfaceType", 1);
                    m.SetFloat("_BlendMode", 0);
                    m.SetFloat("_ZWrite", 0);
                    HDMaterial.ValidateMaterial(m);
                    return m;
                }

                case "g_leke":
                    return Saydam(n, "leke_d", .62f);
                case "kasis":
                    return Raw(n, "kasis_d", .35f);
                case "betondirek":
                    return L(n, "F0EDE6", .35f, "granular_concrete", 1.2f);
                case "lambadirek":
                    return L(n, "6F7478", .5f, null, 1, 1, .85f);
                case "lambacam":
                    return Glow(Mats.LitPub(n, "E9E6DA", 0, .6f), "x", "FFD9A0");
                case "demir":
                    return Mats.LitPub(n, "1C1D1F", .6f, .45f);
                case "canak":
                    return Mats.LitPub(n, "C9CACA", .1f, .5f);
                case "kablo":
                    return Mats.LitPub(n, "0E0E0F", 0, .3f);
                case "alu2":
                    return Mats.LitPub(n, "9A9DA1", .9f, .55f);
                case "levha":
                    return Cut(Raw(n, "levha_d", .6f), .5f);
                case "mermer":
                    return L(n, "D9D5CC", .55f, "marble_tiles", 2f, .3f);
                case "w_krem":
                    return L(n, "FBEBC8", .28f, "white_stucco", 2.6f);
                case "w_beyaz":
                    return L(n, "FFFDF6", .28f, "plastered_wall_04", 3f);
                case "w_sari":
                    return L(n, "FFFFFF", .28f, "yellow_plaster_02", 3f);
                case "w_gri":
                    return L(n, "E8E6E2", .28f, "grey_plaster_02", 3f);
                case "w_somon":
                    return L(n, "F0B595", .28f, "worn_plaster_wall", 3.2f);
                case "w_yesil":
                    return L(n, "BFD0A8", .28f, "painted_plaster_wall", 3.2f);
                case "w_mavi":
                    return L(n, "AFC8DA", .28f, "plastered_wall_02", 3.2f);
                case "w_btb":
                    return L(n, "FFFFFF", .5f, "rectangular_facade_tiles", 1.8f);
                case "w_tugla":
                    return L(n, "FFFFFF", .3f, "red_brick", 2f);
                case "w_bej":
                    return L(n, "FFFFFF", .28f, "beige_wall_001", 2.6f);
                case "trimw":
                    return L(n, "D8D5CD", .3f, "white_stucco", 2f, .6f);
                case "trimg":
                    return L(n, "BDBAB4", .3f, "grey_plaster_02", 2f, .6f);
                case "pvc":
                    return Mats.LitPub(n, "E4E4E0", 0, .62f);
                case "pvcb":
                    return Mats.LitPub(n, "4A2F20", 0, .55f);
                case "wglass":
                {
                    var m = Raw(n, "wglass_d", .95f);
                    m.SetFloat("_CoatMask", 1);
                    return Glow(m, "wglass_e", "");
                }

                case "vitrin":
                {
                    var m = Raw(n, "vitrin_d", .94f);
                    m.SetFloat("_CoatMask", 1);
                    return Glow(m, "vitrin_e", "");
                }

                case "tabela":
                {
                    var m = Raw(n, "tabela_d", .55f);
                    return Glow(m, "tabela_d", "");
                }

                case "panjur":
                    return L(n, "D6D2C6", .45f, "painted_metal_shutter", 1.2f);
                case "camkoyu":
                    return Mats.LitPub(n, "0E1416", .1f, .95f, 1);
                case "bez1":
                    return L(n, "D8D4CC", .15f, "poly_wool_herringbone", .8f, .5f, 0, true);
                case "bez2":
                    return L(n, "9C3A3A", .15f, "poly_wool_herringbone", .8f, .5f, 0, true);
                case "bez3":
                    return L(n, "4B6C94", .15f, "poly_wool_herringbone", .8f, .5f, 0, true);
                case "bez4":
                    return L(n, "C9A24B", .15f, "poly_wool_herringbone", .8f, .5f, 0, true);
                case "saksi":
                    return Mats.LitPub(n, "9A4F33", 0, .3f);
                case "gunes":
                    return Mats.LitPub(n, "0C1526", .3f, .93f, 1);
                case "demirkapi":
                    return L(n, "5B3A2A", .5f, "metal_plate", 1.6f, .6f, .4f);
                case "boru":
                    return Mats.LitPub(n, "A9A9A6", 0, .45f);
                case "kepenk":
                    return L(n, "C6C8C8", .45f, "worn_shutter", 2.2f);
                case "tente1":
                case "tente2":
                case "tente3":
                {
                    var m = Raw(n, n + "_d", .25f, 0, 1.6f);
                    m.SetFloat("_DoubleSidedEnable", 1);
                    HDMaterial.ValidateMaterial(m);
                    return m;
                }

                case "kiremit":
                    return L(n, "FFFFFF", .35f, "clay_roof_tiles_02", 2.4f, 1.2f);
                case "cati":
                    return L(n, "FFFFFF", .3f, "bitumen", 3f);
                case "korkuluk":
                    return Cut(Raw(n, "korkuluk_d", .45f, .5f), .45f, true);
                case "kabuk":
                    return L(n, "FFFFFF", .25f, "bark_brown_02", 1f, 1.4f);
                case "yaprak":
                {
                    var m = Raw(n, "yaprak_d", .38f);
                    m.SetTexture("_NormalMap", Mats.T("yaprak_n"));
                    m.SetFloat("_NormalScale", 1.1f);
                    return Leaf(m, .42f);
                }

                case "g_zemin":
                {
                    var m = L(n, "8A898A", .95f, "concrete_floor_worn_001", 3.6f, .35f);
                    m.SetFloat("_SmoothnessRemapMin", .68f); // cilalı beton: araba yansısın
                    return m;
                }

                case "g_duvar":
                    return L(n, "D6D3CC", .3f, "painted_plaster_wall", 3.4f);
                case "g_tugla":
                    return L(n, "C9C4BC", .3f, "red_brick", 2.2f);
                case "g_tavan":
                    return L(n, "8C8E90", .4f, "corrugated_iron", 2.4f, 1, .4f);
                case "g_kepenk":
                    return L(n, "D0D2D2", .5f, "worn_shutter", 2.4f);
                case "g_celik":
                    return Mats.LitPub(n, "2A2C30", .5f, .45f);
                case "g_bant":
                    return Mats.LitPub(n, "2F3338", 0, .5f);
                case "g_turuncu":
                    return Mats.LitPub(n, "E8521A", 0, .5f);
                case "g_beyaz":
                    return Mats.LitPub(n, "DADADA", 0, .5f);
                case "g_ahsap":
                    return L(n, "C9B08E", .35f, "fine_grained_wood", 1.2f);
                case "g_isik":
                    return Mats.Emis(Mats.LitPub(n, "FFFFFF", 0, .5f), "FFF6E8", 2600);
                case "g_neon":
                {
                    var m = Mats.LitPub(n, "0A0A0B", 0, .4f);
                    m.SetTexture("_EmissiveColorMap", Mats.T("neonyazi_d"));
                    m.SetColor("_EmissiveColor", Color.white * 900);
                    m.SetFloat("_EmissiveExposureWeight", 1);
                    HDMaterial.ValidateMaterial(m);
                    return m;
                }
            }

            return null;
        }

        /// Zemine yapışan saydam leke, silik boya ya da iz
        static Material Saydam(string n, string tex, float sm)
        {
            var m = Raw(n, tex, sm);
            m.SetFloat("_SurfaceType", 1);
            m.SetFloat("_BlendMode", 0);
            // Yoksa görünmesi gereken yer dışında da parlar, lekenin karesi belli olur
            m.SetFloat("_EnableBlendModePreserveSpecularLighting", 0);
            m.SetFloat("_ZWrite", 0);
            HDMaterial.ValidateMaterial(m);
            return m;
        }

        static Material L2(string n, string alb, string nt, float sm)
        {
            var m = Raw(n, alb, sm);
            m.SetTexture("_NormalMap", Mats.T(nt + "_n"));
            HDMaterial.ValidateMaterial(m);
            return m;
        }
    }
}
