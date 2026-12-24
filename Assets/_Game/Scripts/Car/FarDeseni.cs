using UnityEngine;

namespace Yanlama
{
    /// Kısa farın yola düşen deseni. Yere yakın açıda ışık az, ufka doğru çok: böylece 3 metredeki asfalt yanmaz,
    /// 30-40 metre ilerisi yine görünür. Ufkun üstü karanlık kalır, kenarlar yumuşak biter.
    public static class FarDeseni
    {
        public const float Koni = 84;   // ışığın tam açısı, derece
        public const float Tepe = 22000; // en parlak yönde kandela
        const int N = 512;

        // ufkun altına açı (derece) -> kandela; eksi açı ufkun üstü
        static readonly Vector2[] Dik =
        {
            new(-14, 0), new(-6, 90), new(-2, 350), new(-.7f, 2200), new(.2f, 15000), new(1.1f, 22000), new(2, 13500),
            new(3.3f, 6200), new(6.6f, 1400), new(11, 330), new(17, 85), new(26, 14), new(36, 0)
        };

        static Texture2D doku;

        public static Texture2D Doku
        {
            get
            {
                if (!doku)
                    doku = Uret();
                return doku;
            }
        }

        static float Kandela(float aci)
        {
            for (int i = 1; i < Dik.Length; i++)
            {
                if (aci > Dik[i].x)
                    continue;
                float t = Mathf.Clamp01((aci - Dik[i - 1].x) / (Dik[i].x - Dik[i - 1].x));
                return Mathf.Exp(Mathf.Lerp(Mathf.Log(Dik[i - 1].y + 1), Mathf.Log(Dik[i].y + 1), t)) - 1;
            }

            return 0;
        }

        static Texture2D Uret()
        {
            var d = new Texture2D(N, N, TextureFormat.RGBAHalf, false, true) { name = "far_deseni", wrapMode = TextureWrapMode.Clamp };
            var px = new Color[N * N];
            float k = Mathf.Tan(Koni * .5f * Mathf.Deg2Rad);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = ((x + .5f) / N * 2 - 1) * k, v = ((y + .5f) / N * 2 - 1) * k;
                    float alt = -Mathf.Atan(v / Mathf.Sqrt(1 + u * u)) * Mathf.Rad2Deg, yan = Mathf.Atan(u) * Mathf.Rad2Deg;
                    // yakındaki ışık geniş, uzaktaki dar
                    float en = 13 + 1.5f * Mathf.Clamp(alt, 0, 12);
                    float kenar = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.72f, .98f, Mathf.Sqrt(u * u + v * v) / k));
                    float f = Kandela(alt) / Tepe * Mathf.Exp(-Mathf.Pow(Mathf.Abs(yan) / en, 2.1f)) * kenar;
                    px[y * N + x] = new Color(f, f, f, 1);
                }

            d.SetPixels(px);
            d.Apply(false, true);
            return d;
        }
    }
}
