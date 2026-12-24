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

        /// İç mekân renkleri. Modelde adın sonundaki sayı arabayı gösterir: 0 Atmaca (sıcak kahve ve krem), 1 Poyraz (koyu gri), 2 Lodos (siyaha yakın kahve, ceviz).
        static Material Inside(string n)
        {
            int s = n[^1] - '0';
            if (s is < 0 or > 2)
                return null;
            string C(string a, string b, string c) => s == 0 ? a : s == 1 ? b : c;
            return n[..^1] switch
            {
                "dash" => L(n, C("5B4331", "413E3B", "3A3431"), 0, .34f, 0, "brown_leather", 3, .55f, false, "x"),
                "dashlow" => L(n, C("70543C", "4C4845", "453D38"), 0, .32f, 0, "brown_leather", 3, .55f, false, "x"),
                "doorcard" => L(n, C("7D6147", "484441", "443C37"), 0, .32f, 0, "brown_leather", 3, .55f, false, "x"),
                "seatside" => L(n, C("6A4E38", "3A3735", "4A3E36"), 0, .36f, 0, "brown_leather", 3, .6f, false, "x"),
                "leather" => L(n, C("3A2A20", "1B1B1D", "241F1D"), 0, .46f, 0, "brown_leather", 3, .5f, false, "x"),
                "trim2" => L(n, C("3B2D22", "1C1C1F", "26211E"), 0, .35f),
                "carpet" => L(n, C("4B3A2C", "343130", "332D2A"), 0, .05f, 0, "dirty_carpet", 2, 1.4f, false, "x"),
                "headliner" => L(n, C("C6B798", "8F8A84", "A59C8F"), 0, .08f, 0, "scuba_suede", 5, .8f, true, "x"),
                "visor" => L(n, C("BBA986", "817C76", "978D80"), 0, .16f, 0, "scuba_suede", 5, .8f, true, "x"),
                _ => null
            };
        }

        public static Material Make(string n)
        {
            var ic = Inside(n);
            if (ic)
                return ic;
            switch (n)
            {
                case "wood":
                    return L(n, "5A3218", 0, .62f, .8f, "fine_grained_wood", 6, .4f, false, "x");
                case "seatfab0":
                    return L(n, "B59C78", 0, .12f, 0, "poly_wool_herringbone", 9, 1.2f, false, "x");
                case "seatfab1":
                    return L(n, "55504C", 0, .14f, 0, "poly_wool_herringbone", 9, 1.2f, false, "x");
                case "seatfab2":
                    return L(n, "7B6A55", 0, .44f, 0, "brown_leather", 3, .8f, false, "x");
                case "seatsport":
                    return L(n, "8E1216", 0, .16f, 0, "poly_wool_herringbone", 9, 1.2f, false, "x");
                case "gauges0":
                case "gauges1":
                case "gauges2":
                    return Screen(n, n + "_d", n + "_e", 6);
                case "gauge_boost":
                    return Screen(n, "gauge_boost_d", "gauge_boost_e", 6);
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
