using UnityEngine;

namespace Yanlama
{
    /// Para ve puan kuralları. Parça fiyatları Parcalar.cs, araba fiyatları CarSpec.cs içinde.
    public static class Ekonomi
    {
        /// yeni oyuna başlarken cepteki para
        public const int IlkPara = 5000;

        /// bir yanlama puanının para karşılığı
        public const float PuanPara = .22f;

        /// her 100 metrede kazanılan para
        public const int YuzMetre = 12;

        /// Bir karede kazanılan yanlama puanı. aci: derece, hiz: m/s
        public static float Puan(float dt, float aci, float hiz) => dt * Mathf.Min(aci, 60) * Mathf.Min(hiz, 40) * .42f;

        /// Yanlama sürdükçe büyüyen çarpan. sure: saniye
        public static float Carpan(float sure) => Mathf.Min(5, 1 + sure * .16f);
    }
}
