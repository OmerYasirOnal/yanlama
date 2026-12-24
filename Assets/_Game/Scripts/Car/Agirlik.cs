using System.Collections.Generic;
using UnityEngine;

namespace Yanlama
{
    /// Arabanın kilosu tek yerde toplanır: fabrika + takılı her parça + sürücü.
    /// Toplam kilo, ön-arka denge, ağırlık merkezi ve dönme direnci buradan çıkar.
    public static class Agirlik
    {
        /// z: 0 ön dingil, 1 arka dingil. y: yerden yükseklik, metre.
        public struct Satir
        {
            public string ad;
            public float kg, z, y;

            public Satir(string ad, float kg, float z, float y)
            {
                this.ad = ad;
                this.kg = kg;
                this.z = z;
                this.y = y;
            }
        }

        public const float SurucuKg = 75;
        const float SurucuZ = .52f, SurucuY = .55f;

        // ---- parçalar ----

        /// Bir gelişim kademesinin fabrikaya göre toplam farkı. Lastiğin kilosu tekerde sayılır.
        static Satir Parca(CarSpec s, int parca, int kademe)
        {
            float K(float bir, float iki, float uc) => kademe switch
            {
                1 => bir,
                2 => iki,
                3 => uc,
                _ => 0
            };

            return parca switch
            {
                Up.Engine => new("Motor", K(-1, -6, -12), .08f, .50f),
                // fabrikadan turbolu arabada küçük turbo zaten takılıdır
                Up.Turbo => new("Turbo", s.turbo ? K(0, 7, 12) : K(18, 24, 32), -.05f, .50f),
                Up.Exhaust => new("Egzoz", K(-3, -9, -14), .70f, .25f),
                Up.Gearbox => new("Şanzıman", K(0, 1, -4), .32f, .35f),
                Up.Diff => new("Diferansiyel", K(2, 3, 5), 1, .30f),
                Up.Susp => new("Süspansiyon", K(-1, -2, -7), .50f, .40f),
                Up.Brakes => new("Fren", K(0, 5, 9), .30f, .30f),
                Up.Weight => Hafifletme(s, kademe),
                Up.Steer => new("Direksiyon açı kiti", K(0, 2, 1), 0, .30f),
                _ => new("", 0, .5f, .5f)
            };
        }

        /// Kademeler üst üste biner: arka koltuk ve halı, sonra cam ve kapı içleri, sonra karbon parçalar.
        static Satir Hafifletme(CarSpec s, int kademe)
        {
            float[] toplam = s.id switch
            {
                "atmaca" => new float[]{0, -42, -60, -98},
                "poyraz" => new float[]{0, -40, -68, -110},
                _ => new float[]{0, -58, -95, -145}
            };
            float[] z = {0, .80f, .55f, .35f}, y = {0, .50f, .85f, .80f};
            float kg = 0, kz = 0, ky = 0;
            for (int i = 1; i <= kademe; i++)
            {
                float fark = toplam[i] - toplam[i - 1];
                kg += fark;
                kz += fark * z[i];
                ky += fark * y[i];
            }

            return kg == 0 ? new("Hafifletme", 0, .5f, .5f) : new("Hafifletme", kg, kz / kg, ky / kg);
        }

        static readonly Dictionary<string, Satir> Kitler = new()
        {
            ["cage"] = new("Takla kafesi", 30, .55f, .95f),
            ["seat"] = new("Yarış koltuğu, çift", -18, .52f, .55f),
            ["wheel"] = new("Spor direksiyon", -1, .35f, .85f),
            ["lip"] = new("Ön lip", 2, -.30f, .20f),
            ["skirt"] = new("Marşpiyel", 5, .50f, .20f),
            ["diffuser"] = new("Difüzör", 3, 1.30f, .20f),
            ["flares"] = new("Çamurluk kabartma", 5, .50f, .60f),
            ["rear1"] = new("Ördek kuyruğu", 2, 1.30f, 1.00f),
            ["rear2"] = new("Yarış kanadı", 7, 1.30f, 1.25f),
            ["neon"] = new("Alt neon", 2, .50f, .20f),
            ["gauge"] = new("Turbo saati", .5f, .30f, .90f)
        };

        /// Görünüm parçasının kilosu. Ad, CarSave alanının adıdır; kanatlar "rear1" ve "rear2".
        public static float Kit(string ad) => Kitler.TryGetValue(ad, out var k) ? k.kg : 0;

        // ---- jant ve lastik ----

        public static float LastikEni(CarSpec s, CarSave c, bool on) => s.tyreW + c.up[Up.Tyres] * (on ? .010f : .018f);

        /// Bir lastik: 175 genişlikte 6,8 kg, 205'te 9,1, 245'te 12,1.
        static float LastikKg(float en) => 6.8f + (en - .175f) * 75.7f;

        /// Bir jant: çelik 15 inçte 8,8 kg; alaşım 15 inçte 7, 17 inçte 8,5.
        static float JantKg(int jant, float yaricap)
        {
            float inc = yaricap * 2 / .0254f * .92f;
            return jant == 0 ? 8.8f + (inc - 15) * .9f : 7 + (inc - 15) * .75f;
        }

        /// Bir tekerin fabrikaya göre kilo farkı.
        static float TekerFarki(CarSpec s, CarSave c, bool on) =>
            LastikKg(LastikEni(s, c, on)) - LastikKg(s.tyreW) + JantKg(c.rim, c.rimR) - JantKg(0, s.rimR);

        /// Bir tekerin dönme ataleti (kg m2): lastik, jant, disk ve göbek; arkada aksın payı.
        public static float TekerAtaleti(CarSpec s, CarSave c, bool on, float yaricap)
        {
            float lastik = LastikKg(LastikEni(s, c, on)) * Mathf.Pow(yaricap * .87f, 2);
            float jant = JantKg(c.rim, c.rimR) * Mathf.Pow(c.rimR * .80f, 2);
            float disk = .06f + .015f * c.up[Up.Brakes];
            return lastik + jant + disk + (on ? .05f : .15f);
        }

        // ---- toplam ----

        /// Fabrika, takılı her parça, sürücü. Kiloyu değiştirmeyen parça listede yer almaz.
        public static List<Satir> Dokum(CarSpec s, CarSave c)
        {
            var l = new List<Satir>{new("Fabrika", s.mass, 1 - s.frontW, s.cgH)};
            void Ekle(Satir r)
            {
                if (r.kg != 0)
                    l.Add(r);
            }

            for (int i = 0; i < Up.N; i++)
                Ekle(Parca(s, i, c.up[i]));
            Ekle(new("Ön jant ve lastik", TekerFarki(s, c, true) * 2, 0, .30f));
            Ekle(new("Arka jant ve lastik", TekerFarki(s, c, false) * 2, 1, .30f));

            void Takili(bool var, string ad)
            {
                if (var)
                    l.Add(Kitler[ad]);
            }

            Takili(c.cage, "cage");
            Takili(c.seat > 0, "seat");
            Takili(c.wheel > 0, "wheel");
            Takili(c.lip, "lip");
            Takili(c.skirt, "skirt");
            Takili(c.diffuser, "diffuser");
            Takili(c.flares, "flares");
            Takili(c.rear == 1, "rear1");
            Takili(c.rear == 2, "rear2");
            Takili(c.neon > 0, "neon");
            Takili(c.gauge, "gauge");
            l.Add(new("Sürücü", SurucuKg, SurucuZ, SurucuY));
            return l;
        }

        /// Toplam kilo, ön dingilin payı, ağırlık merkezinin yüksekliği ve üç eksende atalet (x yunuslama, y savrulma, z yatma).
        public static (float kg, float on, float cgH, Vector3 atalet) Topla(CarSpec s, CarSave c, bool surucu)
        {
            var l = Dokum(s, c);
            if (!surucu)
                l.RemoveAt(l.Count - 1);
            return Topla(s, l);
        }

        /// Yayların ayarlandığı yük: fabrika arabası, içinde sürücü.
        public static (float kg, float on) Fabrika(CarSpec s)
        {
            float kg = s.mass + SurucuKg;
            return (kg, (s.mass * s.frontW + SurucuKg * (1 - SurucuZ)) / kg);
        }

        static (float kg, float on, float cgH, Vector3 atalet) Topla(CarSpec s, List<Satir> l)
        {
            float kg = 0, z = 0, y = 0;
            foreach (var r in l)
            {
                kg += r.kg;
                z += r.kg * r.z;
                y += r.kg * r.y;
            }

            z /= kg;
            y /= kg;
            // gövdenin kendi ataleti, sonra her parçanın ağırlık merkezine uzaklığının karesi
            var a = new Vector3(1.32f, 1.50f, .34f) * s.mass;
            foreach (var r in l)
            {
                float dz = (r.z - z) * Dingil(s), dy = r.y - y;
                a += new Vector3(dz * dz + dy * dy, dz * dz, dy * dy) * r.kg;
            }

            return (kg, 1 - z, y, a);
        }

        /// Dingil arası, metre (tools/car_body.py ile aynı).
        static float Dingil(CarSpec s) => s.id switch
        {
            "atmaca" => 2.49f,
            "poyraz" => 2.48f,
            _ => 2.76f
        };

        /// O kademe takılırsa arabanın toplamı şimdikine göre kaç kilo değişir.
        public static float Fark(CarSpec s, CarSave c, int parca, int kademe)
        {
            if (parca == Up.Tyres)
                return (kademe - c.up[parca]) * (.010f + .018f) * 2 * 75.7f;
            return Parca(s, parca, kademe).kg - Parca(s, parca, c.up[parca]).kg;
        }
    }
}
