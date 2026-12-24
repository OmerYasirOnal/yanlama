using System;
using System.Collections.Generic;
using UnityEngine;

namespace Yanlama
{
    /// Satın alınan parçalar. Her biri 0-3 kademe.
    public static class Up
    {
        public const int Engine = 0, Turbo = 1, Exhaust = 2, Gearbox = 3, Diff = 4, Susp = 5, Brakes = 6, Tyres = 7, Weight = 8, Steer = 9, N = 10;
        public class Def
        {
            public string title, info;
            public string[] lv;

            /// "Orta turbo: en çok 1,3 bar" yerine "Orta turbo"; kısa ad tek başına anlaşılmıyorsa parça adı başa gelir
            public string KisaAd(int kademe)
            {
                string ad = lv[kademe].Split(':')[0];
                return title is "Motor" or "Lastik" ? $"{title}, {ad.ToLower(new System.Globalization.CultureInfo("tr-TR"))}" : ad;
            }
        }

        public static readonly Def[] Defs =
        {
            new() {title = "Motor", info = "Tork ve devir sınırı artar.", lv = new[]{"Fabrika", "Sokak: eksantrik, emme", "Spor: dövme piston", "Yarış: tam yapım motor"}},
            new() {title = "Turbo", info = "Basınç gücü katlar. Büyük salyangoz geç dolar, sert vurur.", lv = new[]{"Fabrika", "Küçük turbo: en çok 0,8 bar", "Orta turbo: en çok 1,3 bar", "Büyük turbo: en çok 1,9 bar"}},
            new() {title = "Egzoz", info = "Ses açılır, turbo erken dolar, geri tepme alevi gelir.", lv = new[]{"Fabrika", "Spor susturucu", "Düz boru", "Titanyum hat"}},
            new() {title = "Şanzıman", info = "Vites geçişi hızlanır, dişli oranları ayarlanır.", lv = new[]{"Fabrika", "Kısa kollu", "Sıkı oranlı", "Dog box, sıralı"}},
            new() {title = "Diferansiyel", info = "Kilitli diferansiyel iki arka tekeri birlikte döndürür: yanlamanın anahtarı.", lv = new[]{"Fabrika", "1,5 yollu kilit", "2 yollu kilit", "Ayarlı yarış kiliti"}},
            new() {title = "Süspansiyon", info = "Yükseklik, sertlik, kamber ayarı açılır.", lv = new[]{"Fabrika", "Spor yay", "Ayarlı coilover", "Yarış coilover"}},
            new() {title = "Fren", info = "Daha kısa duruş, ısınmaya dayanıklı disk.", lv = new[]{"Fabrika", "Delikli disk", "Dört pistonlu", "Altı pistonlu"}},
            new() {title = "Lastik", info = "Tutunma ve genişlik artar.", lv = new[]{"Sokak", "Spor", "Yarı slik", "Slik"}},
            new() {title = "Hafifletme", info = "Koltuk, halı, cam: her kilo hız demek.", lv = new[]{"Fabrika", "Arka koltuk söküldü", "Polikarbon cam", "Karbon parçalar"}},
            new() {title = "Direksiyon", info = "Açı kiti: teker daha çok döner, derin açıda bile toparlarsın.", lv = new[]{"Fabrika", "Hızlı kutu", "Açı kiti", "Tam açı kiti"}}
        };
    }

    /// Kaydırıcıyla değişen ayarlar.
    public static class Tn
    {
        public const int HF = 0, HR = 1, SF = 2, SR = 3, Bump = 4, Reb = 5, AF = 6, AR = 7, CF = 8, CR = 9, Toe = 10, PF = 11, PR = 12, Boost = 13, Final = 14, Close = 15, LockA = 16, LockD = 17, Bias = 18, BForce = 19, Lock = 20, N = 21;
        public class Def
        {
            public string title, unit, info, group;
            public float min, max, def, scale = 1;
            public int dec, up = -1, lv;
        }

        public static readonly Def[] Defs =
        {
            new() {group = "Süspansiyon", title = "Ön yükseklik", unit = "cm", min = -.075f, max = .035f, def = 0, scale = 100, dec = 1, up = Up.Susp, lv = 1, info = "Alçak araba az yatar ama kasiste karnını vurur."},
            new() {group = "Süspansiyon", title = "Arka yükseklik", unit = "cm", min = -.075f, max = .035f, def = 0, scale = 100, dec = 1, up = Up.Susp, lv = 1, info = "Arka yüksekse ağırlık öne biner, kıç kolay kayar."},
            new() {group = "Süspansiyon", title = "Ön yay sertliği", unit = "%", min = .6f, max = 3.2f, def = 1, scale = 100, up = Up.Susp, lv = 1, info = "Sert ön: daha geç dönüş, daha az yatma."},
            new() {group = "Süspansiyon", title = "Arka yay sertliği", unit = "%", min = .6f, max = 3.2f, def = 1, scale = 100, up = Up.Susp, lv = 1, info = "Sert arka: kıç daha çabuk kopar."},
            new() {group = "Süspansiyon", title = "Amortisör basma", unit = "%", min = .4f, max = 2.5f, def = 1, scale = 100, up = Up.Susp, lv = 2, info = "Kasise vururken direnç."},
            new() {group = "Süspansiyon", title = "Amortisör açma", unit = "%", min = .4f, max = 2.5f, def = 1, scale = 100, up = Up.Susp, lv = 2, info = "Düşükse araba kasisten sonra sallanmaya devam eder."},
            new() {group = "Süspansiyon", title = "Ön viraj demiri", unit = "%", min = 0, max = 3, def = 1, scale = 100, up = Up.Susp, lv = 2, info = "Sert ön demir önden kaymayı artırır."},
            new() {group = "Süspansiyon", title = "Arka viraj demiri", unit = "%", min = 0, max = 3, def = 1, scale = 100, up = Up.Susp, lv = 2, info = "Sert arka demir arkadan kaymayı artırır."},
            new() {group = "Teker açıları", title = "Ön kamber", unit = "°", min = -8, max = 1, def = -.8f, dec = 1, up = Up.Susp, lv = 2, info = "Eksi açı virajda dış lastiği yere tam bastırır."},
            new() {group = "Teker açıları", title = "Arka kamber", unit = "°", min = -8, max = 1, def = -.6f, dec = 1, up = Up.Susp, lv = 2, info = "Çok eksi: güzel durur, çekiş azalır."},
            new() {group = "Teker açıları", title = "Ön toe", unit = "°", min = -1.5f, max = 1.5f, def = 0, dec = 2, up = Up.Susp, lv = 2, info = "Eksi (dışa açık): dönüşe daha çabuk girer."},
            new() {group = "Lastik", title = "Ön basınç", unit = "bar", min = 1.4f, max = 3.2f, def = 2.2f, dec = 2, info = "2,2 bar civarı en iyi tutunma."},
            new() {group = "Lastik", title = "Arka basınç", unit = "bar", min = 1.4f, max = 3.6f, def = 2.2f, dec = 2, info = "Yüksek basınç arka tutunmayı azaltır, yanlamayı kolaylaştırır."},
            new() {group = "Turbo ve aktarma", title = "Turbo basıncı", unit = "bar", min = .2f, max = 1, def = .8f, scale = 1, dec = 2, up = Up.Turbo, lv = -1, info = "Yüksek basınç daha çok güç; sınıra yakın motor ısınır."},
            new() {group = "Turbo ve aktarma", title = "Son dişli oranı", unit = "", min = 2.6f, max = 5.6f, def = 4, dec = 2, up = Up.Gearbox, lv = 2, info = "Yüksek oran: sert kalkış, düşük son hız."},
            new() {group = "Turbo ve aktarma", title = "Vites sıklığı", unit = "%", min = 0, max = 1, def = 0, scale = 100, up = Up.Gearbox, lv = 2, info = "Oranlar birbirine yaklaşır, devir düşmez."},
            new() {group = "Turbo ve aktarma", title = "Gazda kilit", unit = "%", min = 0, max = 1, def = .3f, scale = 100, up = Up.Diff, lv = 1, info = "Yüksek: gaza basınca iki teker birden yakar."},
            new() {group = "Turbo ve aktarma", title = "Gaz kesince kilit", unit = "%", min = 0, max = 1, def = .1f, scale = 100, up = Up.Diff, lv = 2, info = "Yüksek: gaz kesince araba dengede kalır."},
            new() {group = "Fren ve direksiyon", title = "Fren dengesi (ön)", unit = "%", min = .4f, max = .8f, def = .64f, scale = 100, up = Up.Brakes, lv = 1, info = "Arkaya kaydırırsan frende kıç açılır."},
            new() {group = "Fren ve direksiyon", title = "Fren gücü", unit = "%", min = .5f, max = 1.5f, def = 1, scale = 100, up = Up.Brakes, lv = 1, info = "Fazlası tekeri kilitler."},
            new() {group = "Fren ve direksiyon", title = "Direksiyon açısı", unit = "%", min = .6f, max = 1, def = 1, scale = 100, info = "En büyük teker açısı."}
        };
    }

    [Serializable]
    public class CarSave
    {
        public string id;
        public bool owned;
        public int[] up = new int[Up.N];
        public float[] tune;
        public float odo;
        public int bestDrift;
        public Color paint = new(.66f, .06f, .08f);
        public int finish;
        public int rim;
        public float rimR;
        public Color rimCol = new(.77f, .78f, .80f);
        public float tint = .25f;
        public int neon;
        public bool lip, skirt, diffuser, flares, vents, strip;
        public int rear;

        /// oyuncunun seçtiği hedef parça (Up sırası), -1: oyun önersin
        public int hedef = -1;
        public int seat, wheel;
        public bool cage, gauge;
        public float[] dmg = new float[4];
        public System.Collections.Generic.List<Hit> hits = new(); // dmg: motor, ön düzen, soğutma, kaporta
        public static CarSave New(CarSpec s)
        {
            var c = new CarSave{id = s.id, owned = s.id == "atmaca", rimR = s.rimR, tune = new float[Tn.N]};
            for (int i = 0; i < Tn.N; i++)
                c.tune[i] = Tn.Defs[i].def;
            c.tune[Tn.Final] = s.finalD;
            c.tune[Tn.LockA] = s.baseLock;
            c.tune[Tn.LockD] = s.baseLock * .5f;
            c.paint = s.id == "poyraz" ? new Color(.86f, .87f, .89f) : s.id == "lodos" ? new Color(.05f, .06f, .09f) : new Color(.78f, .76f, .70f);
            return c;
        }

        public bool Unlocked(int t)
        {
            var d = Tn.Defs[t];
            if (d.up < 0)
                return true;
            if (t == Tn.Boost)
                return HasTurbo;
            return up[d.up] >= d.lv;
        }

        /// Parçanın gerçek kademesi. Fabrikadan turbolu arabada küçük turbo zaten takılı sayılır, liste orta turbodan başlar.
        public int Kademe(int u) => u == Up.Turbo && CarSpec.Get(id).turbo ? Mathf.Max(1, up[u]) : up[u];
        public bool HasTurbo => CarSpec.Get(id).turbo || up[Up.Turbo] > 0;
        public float MaxBoost => Mathf.Max(CarSpec.Get(id).natBoost * 1.25f, new[]{0, .8f, 1.3f, 1.9f}[up[Up.Turbo]]);
    }
}
