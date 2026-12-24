using UnityEngine;

namespace Yanlama
{
    /// Yanlama zinciri: çarpanı büyütür, yerinde dönmeyi eskitir. Hep aynı yöne kayan araba bir süre sonra az puan alır;
    /// öbür yöne geçince ya da biraz ara verince puan yeniden tam yazar.
    public class Zincir
    {
        /// Yön değişimi sayılsın diye önceki yönde geçmesi gereken en az süre (titreterek puan toplanmasın).
        const float EnAzYon = .8f;

        public float carpan = 1;

        /// Aynı yöne kayma eskidi: ekranda "yön değiştir" yazar.
        public bool Eskidi => tekYon > Ekonomi.TekYonTam;

        float tekYon, yonSuresi;
        int yon;

        /// Yanlarken her kare. aci: işaretli kayma açısı (derece), hiz: m/s. Bu karede kazanılan puanı döndürür.
        public float Kay(float dt, float aci, float hiz)
        {
            int y = aci > 0 ? 1 : -1;
            if (y != yon)
            {
                if (yon != 0 && yonSuresi > EnAzYon)
                {
                    tekYon = 0;
                    Buyut(Ekonomi.GecisCarpani);
                }

                yon = y;
                yonSuresi = 0;
            }

            yonSuresi += dt;
            tekYon = Mathf.Min(tekYon + dt, Ekonomi.TekYonBitti);
            if (hiz > Ekonomi.CarpanHizi && !Eskidi)
                Buyut(dt * Ekonomi.CarpanArtisi);
            float verim = Mathf.Lerp(1, Ekonomi.TekYonVerimi, Mathf.InverseLerp(Ekonomi.TekYonTam, Ekonomi.TekYonBitti, tekYon));
            return Ekonomi.Puan(dt, Mathf.Abs(aci), hiz) * verim;
        }

        /// Yanlamadığı her kare: eskiyen yön dinlenir.
        public void Dinlen(float dt) => tekYon = Mathf.Max(0, tekYon - dt);

        /// Zincir bitti ya da çarpınca yandı.
        public void Bitir()
        {
            carpan = 1;
            yon = 0;
        }

        void Buyut(float ne) => carpan = Mathf.Min(Ekonomi.EnCokCarpan, carpan + ne);
    }
}
