using UnityEngine;

namespace Yanlama
{
    /// Bütün ses dosyalarının adı tek yerde. Dosyalar: Assets/_Game/Audio/Resources/Ses (kaynakları UCUNCU_TARAF.md).
    /// Motoru değiştirmek için dosyayı koyup buradaki satırını değiştirmek yeter.
    public static class SesListesi
    {
        /// Bir motor kaydı. devir, kaydın kendi devridir: oyun perdeyi buna göre hesaplar.
        public readonly struct Katman
        {
            public readonly string dosya;
            public readonly float devir;

            public Katman(string dosya, float devir)
            {
                this.dosya = dosya;
                this.devir = devir;
            }
        }

        /// Katmanlar düşük devirden yükseğe sıralı olmalı, sayısı serbest.
        public static Katman[] Motor(string araba) => araba switch
        {
            "lodos" => new Katman[]
            {
                new("motor_lodos_1", 660),
                new("motor_lodos_2", 1200),
                new("motor_lodos_3", 2060),
                new("motor_lodos_4", 3460),
                new("motor_lodos_5", 5280),
            },
            "poyraz" => new Katman[]
            {
                new("motor_poyraz_1", 990),
                new("motor_poyraz_2", 1800),
                new("motor_poyraz_3", 3090),
                new("motor_poyraz_4", 5190),
                new("motor_poyraz_5", 7920),
            },
            _ => new Katman[]
            {
                new("motor_atmaca_1", 990),
                new("motor_atmaca_2", 1800),
                new("motor_atmaca_3", 3090),
                new("motor_atmaca_4", 5190),
                new("motor_atmaca_5", 7920),
            },
        };

        public const string Mars = "mars";
        public const string Lastik = "lastik";
        public const string Yol = "yol";
        public const string Ruzgar = "ruzgar";
        public const string SokakGunduz = "sokak_gunduz";
        public const string SokakGece = "sokak_gece";
        public const string Tik = "tik";
        public const string Onay = "onay";

        public static readonly string[] Bosaltma = {"bosaltma_1", "bosaltma_2", "bosaltma_3"};
        public static readonly string[] Patlama = {"patlama_1", "patlama_2", "patlama_3"};
        public static readonly string[] CarpmaHafif = {"carpma_hafif_1", "carpma_hafif_2", "carpma_hafif_3"};
        public static readonly string[] CarpmaSert = {"carpma_sert_1", "carpma_sert_2", "carpma_sert_3"};
        public static readonly string[] Cam = {"cam_1", "cam_2", "cam_3"};

        public static AudioClip Yukle(string ad)
        {
            var c = Resources.Load<AudioClip>("Ses/" + ad);
            if (!c)
                Debug.LogWarning("ses dosyası yok: " + ad);
            return c;
        }
    }
}
