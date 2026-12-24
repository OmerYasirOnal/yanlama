using UnityEngine;

namespace Yanlama
{
    /// Devir ve gazdan motor katmanlarının perdesini, gücünü ve süzgecini hesaplar. Oyun ve örnek yazıcı aynı hesabı kullanır.
    public static class MotorKarisimi
    {
        /// Komşu iki katman arasında eşit güçlü geçiş. Aynı anda en çok iki katman duyulur.
        public static void Katmanlar(SesListesi.Katman[] k, float devir, float[] perde, float[] guc)
        {
            devir = Mathf.Max(devir, 150);
            for (int i = 0; i < k.Length; i++)
            {
                perde[i] = Mathf.Clamp(devir / k[i].devir, .4f, 2.2f);
                guc[i] = 0;
            }

            int a = 0;
            while (a < k.Length - 2 && devir > k[a + 1].devir)
                a++;
            float t = Mathf.Log(devir / k[a].devir) / Mathf.Log(k[a + 1].devir / k[a].devir);
            t = Mathf.Clamp01((t - .3f) / .4f);
            guc[a] = Mathf.Cos(t * Mathf.PI / 2);
            guc[a + 1] = Mathf.Sin(t * Mathf.PI / 2);
        }

        /// oran: devir / kırmızı çizgi. egzoz: 0 ile 3 arası parça düzeyi.
        public static float Seviye(float oran, float yuk, int egzoz, bool kesik, bool iceride)
        {
            float db = -9 + 4 * Mathf.Clamp01(oran) - 8 * (1 - yuk) + 1.7f * egzoz;
            if (kesik)
                db -= 7;
            if (iceride)
                db -= 5;
            return Mathf.Pow(10, db / 20);
        }

        /// Alçak geçiren süzgecin kesim sıklığı (Hz).
        public static float Suzgec(float oran, float yuk, int egzoz, bool iceride)
        {
            float f = Mathf.Lerp(1100, 3600, yuk) * (1 + 1.6f * Mathf.Clamp01(oran)) * (1 + .25f * egzoz);
            return iceride ? f * .35f : f;
        }
    }
}
