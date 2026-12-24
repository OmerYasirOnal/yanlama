using UnityEngine;

namespace Yanlama
{
    /// Oyunun bütün para ve puan sayıları burada. Sürüş değişince yalnız bu dosya yeniden ayarlanır.
    public static class Ekonomi
    {
        /// yeni oyuna başlarken cepteki para: ilk parça birkaç yanlama uzakta
        public const int IlkPara = 500;

        /// bir yanlama puanının para karşılığı (çarpan dahil puan üzerinden)
        public const float PuanPara = .10f;

        /// her 100 metrede kazanılan para
        public const int YuzMetre = 30;

        /// yanlama sayılması için en küçük kayma açısı (derece) ve hız (m/s, 12 km/sa)
        public const float EnAzAci = 11, EnAzHiz = 12 / 3.6f;

        /// bu hızın (20 km/sa) altındaki dar dairede puan yazar ama çarpan büyümez
        public const float CarpanHizi = 20 / 3.6f;

        /// yanlama bittikten sonra puanın cebe girmesine kalan süre (saniye); yeni yanlama başlarsa zincir sürer
        public const float ZincirSuresi = 1.5f;

        /// çarpanın tavanı, yanlarken saniyede artışı ve öbür yöne geçince eklenen
        public const float EnCokCarpan = 3, CarpanArtisi = .2f, GecisCarpani = .4f;

        /// aynı yöne kayma kaç saniye tam puan yazar, kaçıncı saniyede en aza iner ve o en az verim
        public const float TekYonTam = 6, TekYonBitti = 12, TekYonVerimi = .15f;

        const int PoyrazFiyat = 32000, LodosFiyat = 65000;

        /// Parça fiyatları: Up sırasıyla, 1. 2. ve 3. kademe.
        static readonly int[][] Parca =
        {
            new[]{1600, 8500, 22000}, // motor
            new[]{1900, 9500, 25000}, // turbo
            new[]{900, 3000, 8000}, // egzoz
            new[]{1600, 5000, 13000}, // şanzıman
            new[]{700, 4000, 10000}, // diferansiyel
            new[]{1000, 4500, 12000}, // süspansiyon
            new[]{1300, 3500, 9000}, // fren
            new[]{1500, 3500, 8000}, // lastik
            new[]{1600, 4500, 12000}, // hafifletme
            new[]{900, 2800, 7000} // direksiyon
        };

        /// Hedef seçilmemişse önerilen sıra: önce yanlamayı açan ucuz parçalar, sonra turbo.
        static readonly (int parca, int kademe)[] Sira =
        {
            (Up.Diff, 1), (Up.Susp, 1), (Up.Steer, 1), (Up.Turbo, 1), (Up.Exhaust, 1), (Up.Engine, 1), (Up.Tyres, 1), (Up.Gearbox, 1), (Up.Brakes, 1), (Up.Weight, 1),
            (Up.Steer, 2), (Up.Diff, 2), (Up.Exhaust, 2), (Up.Susp, 2), (Up.Turbo, 2), (Up.Engine, 2), (Up.Tyres, 2), (Up.Gearbox, 2), (Up.Brakes, 2), (Up.Weight, 2),
            (Up.Steer, 3), (Up.Turbo, 3), (Up.Engine, 3), (Up.Exhaust, 3), (Up.Tyres, 3), (Up.Diff, 3), (Up.Susp, 3), (Up.Gearbox, 3), (Up.Brakes, 3), (Up.Weight, 3)
        };

        /// Arabanın fiyatı; 0 ise baştan oyuncunun.
        public static int ArabaFiyati(string id) => id switch
        {
            "poyraz" => PoyrazFiyat,
            "lodos" => LodosFiyat,
            _ => 0
        };

        /// Tamir ücreti. Hasar sırası: motor, ön düzen, soğutma (0..1) ve kaporta (0..9). Pahalı arabanın tamiri de pahalı.
        public static int Tamir(CarSave c)
        {
            float hasar = c.dmg[0] * 1050 + Mathf.Abs(c.dmg[1]) * 120 + c.dmg[2] * 360 + Mathf.Min(c.dmg[3], 4) * 150;
            return Mathf.RoundToInt(hasar * (1 + ArabaFiyati(c.id) / 60000f) / 10) * 10;
        }

        public static int ParcaFiyati(int parca, int kademe) => Parca[parca][kademe - 1];

        /// Bir karede kazanılan yanlama puanı. aci: derece, hiz: m/s
        public static float Puan(float dt, float aci, float hiz) => dt * Mathf.Min(aci, 45) * Mathf.Min(hiz, 40) * .42f;

        public static bool Yanliyor(float aci, float hiz) => aci > EnAzAci && hiz > EnAzHiz;

        public static int Para(float puan) => Mathf.RoundToInt(puan * PuanPara);

        /// Oyuncunun peşinde olduğu parça: kendi seçtiği, yoksa önerilen sıradaki ilk eksik. Hepsi tamsa -1.
        public static int Hedef(CarSave c)
        {
            if (c.hedef >= 0 && c.hedef < Up.N && c.Kademe(c.hedef) < 3)
                return c.hedef;
            foreach (var (parca, kademe) in Sira)
                if (c.Kademe(parca) < kademe)
                    return parca;
            return -1;
        }

        /// Şu an cepteki parayla alınabilen parça sayısı.
        public static int Alinabilir(CarSave c, int para)
        {
            int n = 0;
            for (int i = 0; i < Up.N; i++)
                if (c.Kademe(i) < 3 && ParcaFiyati(i, c.Kademe(i) + 1) <= para)
                    n++;
            return n;
        }
    }
}
