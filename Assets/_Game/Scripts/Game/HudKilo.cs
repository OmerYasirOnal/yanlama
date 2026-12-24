using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Yanlama
{
    /// Garajda kilo ve denge: araba kartı, parça satırları ve kilo dökümü. Bütün sayılar Agirlik.cs'ten okunur.
    public partial class Hud
    {
        const int EnCokSatir = 8;

        /// Arabanın bir andaki hâli: sürüş değerleri ve boş ağırlığı (sürücüsüz).
        class Hal
        {
            public Live l;
            public float kg, on;
            public float BgTon => l.Peak().hp / kg * 1000;
            public string Denge => $"%{on * 100:F0} / %{100 - Mathf.Round(on * 100):F0}";
        }

        VisualElement dokum;
        Button dokumB;
        bool dokumAcik;

        static Hal HalOf(CarSpec s, CarSave c)
        {
            var t = Agirlik.Topla(s, c, false);
            return new Hal{l = Live.From(s, c), kg = t.kg, on = t.on};
        }

        Hal Simdi() => HalOf(CarSpec.Get(G.Car.id), G.Car);

        /// Değişiklik yapılsa arabanın alacağı hâl; araba olduğu gibi kalır.
        Hal Olsa(Action degis)
        {
            string eski = JsonUtility.ToJson(G.Car);
            degis();
            var h = Simdi();
            JsonUtility.FromJsonOverwrite(eski, G.Car);
            return h;
        }

        /// "+24 kg, önde". Yer, eklenen ya da eksilen kilonun hangi dingile bindiğinden çıkar.
        static string KiloFarki(Hal a, Hal b)
        {
            float d = b.kg - a.kg;
            if (Mathf.Abs(d) < .25f)
                return "";
            float on = (b.kg * b.on - a.kg * a.on) / d;
            return $"{Kg(d)}, {(on > .62f ? "önde" : on < .38f ? "arkada" : "ortada")}";
        }

        static string Kg(float d) => (d > 0 ? "+" : "-") + Mathf.Abs(d).ToString(Mathf.Abs(d) < 1 ? "0.#" : "0", TR) + " kg";

        /// Düğme yazısının yanında küçük ve soluk kilo.
        string KiloEki(Action degis)
        {
            float d = Olsa(degis).kg - Simdi().kg;
            return Mathf.Abs(d) < .25f ? "" : $"  <size=17><alpha=#A8>{Kg(d)}<alpha=#FF></size>";
        }

        void DokumUi(VisualElement kart)
        {
            dokum = E("", kart);
            dokum.style.marginTop = 10;
            dokumB = B("", () =>
            {
                dokumAcik = !dokumAcik;
                DokumTazele();
            }, kart);
            dokumB.style.fontSize = 19;
            dokumB.style.marginLeft = 0;
            dokumB.style.marginTop = 10;
            dokumB.style.alignSelf = Align.FlexStart;
        }

        /// Kartın alt yarısı: güç eğrisi ya da kilo dökümü.
        void DokumTazele()
        {
            dokumB.text = dokumAcik ? "Güç eğrisi" : "Kilo dökümü";
            Show(graph, !dokumAcik);
            Show(egriYazi, !dokumAcik);
            Show(dokum, dokumAcik);
            if (!dokumAcik)
                return;
            dokum.Clear();
            var l = Agirlik.Dokum(CarSpec.Get(G.Car.id), G.Car);
            var surucu = l[^1];
            l.RemoveAt(l.Count - 1);
            DokumSatiri(l[0].ad, $"{l[0].kg:F0} kg", "sb");
            l.RemoveAt(0);
            l.Sort((a, b) => Mathf.Abs(b.kg).CompareTo(Mathf.Abs(a.kg)));
            float kalan = 0;
            for (int i = 0; i < l.Count; i++)
                if (i < EnCokSatir - 1 || l.Count == EnCokSatir)
                    DokumSatiri(l[i].ad, Kg(l[i].kg));
                else
                    kalan += l[i].kg;
            if (l.Count > EnCokSatir)
                DokumSatiri($"{l.Count - EnCokSatir + 1} küçük parça", Kg(kalan));
            if (l.Count == 0)
                L("Takılı parça yok.", "soluk", dokum);
            L($"Sürücü ayrıca {surucu.kg:F0} kg.", "soluk", dokum).style.fontSize = 17;
        }

        void DokumSatiri(string ad, string kg, string sinif = "soluk")
        {
            var r = E("satir ara", dokum);
            r.style.height = 25;
            L(ad, sinif, r).style.fontSize = 19;
            L(kg, "sb", r).style.fontSize = 20;
        }
    }
}
