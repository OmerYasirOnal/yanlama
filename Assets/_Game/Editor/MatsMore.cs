using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering.HighDefinition;

namespace Yanlama.EditorTools
{
    public static partial class MatsMore
    {
        static Material L(string n, string hex, float me, float sm, float coat = 0, string tex = null, float tile = 1, float nrm = 1, bool two = false, string tint = null) => Mats.LitPub(n, hex, me, sm, coat, tex, tile, nrm, two, tint);
        static Material Screen(string n, string tex, string emi, float nits)
        {
            var m = L(n, "FFFFFF", 0, .5f);
            m.SetTexture("_BaseColorMap", Mats.T(tex));
            m.SetTexture("_EmissiveColorMap", Mats.T(emi));
            m.SetColor("_EmissiveColor", Color.white * nits);
            m.SetFloat("_EmissiveExposureWeight", .6f);
            HDMaterial.ValidateMaterial(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Make(string n)
        {
            switch (n)
            {
                case "dash":
                    return L(n, "1B1B1D", 0, .38f, 0, "fabric_leather_01", 5, .8f, false, "x");
                case "dashlow":
                    return L(n, "242427", 0, .34f, 0, "fabric_leather_01", 5, .8f, false, "x");
                case "doorcard":
                    return L(n, "2A2A2D", 0, .36f, 0, "fabric_leather_01", 4, .8f, false, "x");
                case "trim2":
                    return L(n, "161618", 0, .35f);
                case "leather":
                    return L(n, "141415", 0, .48f, 0, "fabric_leather_02", 8, .7f, false, "x");
                case "seatside":
                    return L(n, "1D1D20", 0, .40f, 0, "fabric_leather_02", 4, .8f, false, "x");
                case "seatfab0":
                    return L(n, "6E6459", 0, .12f, 0, "poly_wool_herringbone", 9, 1.2f, false, "x");
                case "seatfab1":
                    return L(n, "33343A", 0, .14f, 0, "poly_wool_herringbone", 9, 1.2f, false, "x");
                case "seatfab2":
                    return L(n, "7B6A55", 0, .44f, 0, "brown_leather", 3, .8f, false, "x");
                case "seatsport":
                    return L(n, "8E1216", 0, .16f, 0, "poly_wool_herringbone", 9, 1.2f, false, "x");
                case "carpet":
                    return L(n, "2B2B2D", 0, .05f, 0, "dirty_carpet", 2, 1.4f, false, "x");
                case "headliner":
                    return L(n, "A9A69E", 0, .08f, 0, "scuba_suede", 5, .8f, true, "x");
                case "gauges0":
                case "gauges1":
                case "gauges2":
                    return Screen(n, n + "_d", n + "_d", 6);
                case "gauge_boost":
                    return Screen(n, "gauge_boost_d", "gauge_boost_d", 6);
                case "radio":
                    return Screen(n, "radio_d", "radio_e", 40);
                case "needle":
                {
                    var m = L(n, "FF4A12", 0, .4f);
                    m.SetColor("_EmissiveColor", new Color(1f, .22f, .04f) * 60);
                    HDMaterial.ValidateMaterial(m);
                    return m;
                }

                case "needlew":
                    return L(n, "E8E8E8", 0, .4f);
                case "mirror_in":
                    return L(n, "FFFFFF", 0, .9f);
                case "tyre":
                {
                    var m = L(n, "19191A", 0, .26f);
                    m.SetTexture("_NormalMap", Mats.T("tyre_n"));
                    m.SetFloat("_NormalScale", 1.1f);
                    HDMaterial.ValidateMaterial(m);
                    return m;
                }

                case "valvecover":
                    return L(n, "7E1013", .1f, .45f);
                case "rusty":
                    return L(n, "7A5B45", .8f, .35f, 0, "rust_coarse_01", 6, .6f, false, "x");
                case "hose_red":
                    return L(n, "B3161A", 0, .55f);
                case "reservoir":
                    return Mats.GlassPub(n, "E9E4CF", .72f, .6f);
                case "radcore":
                {
                    var m = L(n, "FFFFFF", .6f, .4f);
                    m.SetTexture("_BaseColorMap", Mats.T("radcore_d"));
                    m.SetTexture("_NormalMap", Mats.T("radcore_n"));
                    m.SetTextureScale("_BaseColorMap", Vector2.one * 6);
                    HDMaterial.ValidateMaterial(m);
                    return m;
                }

                case "cage":
                    return L(n, "D8D9DB", .1f, .6f, .5f);
                case "neonnut":
                    return L(n, "C81E5A", .9f, .8f, .6f);
            }

            return CityMats.Make(n);
        }
    }
}
