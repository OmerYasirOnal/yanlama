using UnityEngine;

namespace Yanlama
{
    /// Deneme sürücüsünün yolu: cadde ve çevre yolunu sağ şeritten dolaşan 1140 metrelik kapalı tur.
    /// Noktalar 5 metre arayla x ve z; mahalle planından (tools/city.py) hesaplandı, kenara en az 2,4 metre.
    static class TestYol
    {
        const float Aralik = 5;
        static readonly float[] N =
        {
            -188.7f, -21.8f, -183.8f, -21.2f, -178.8f, -20.7f, -173.8f, -20.1f, -168.8f, -19.6f, -163.9f, -19.0f, -158.9f, -18.5f, -153.9f, -17.9f,
            -149.0f, -17.4f, -144.0f, -16.8f, -139.0f, -16.3f, -134.0f, -15.8f, -129.1f, -15.2f, -124.1f, -14.7f, -119.1f, -14.1f, -114.2f, -13.6f,
            -109.2f, -13.1f, -104.2f, -12.6f, -99.2f, -12.1f, -94.3f, -11.5f, -89.3f, -11.0f, -84.3f, -10.5f, -79.3f, -10.0f, -74.4f, -9.6f,
            -69.4f, -9.1f, -64.4f, -8.6f, -59.4f, -8.1f, -54.5f, -7.6f, -49.5f, -7.1f, -44.5f, -6.6f, -39.5f, -6.2f, -34.5f, -5.7f,
            -29.6f, -5.1f, -24.7f, -3.8f, -19.9f, -2.8f, -14.9f, -2.8f, -11.3f, -6.0f, -8.1f, -9.9f, -3.8f, -12.2f, 1.2f, -12.7f,
            5.9f, -11.3f, 9.8f, -8.2f, 12.6f, -4.1f, 16.8f, -1.5f, 21.8f, -0.8f, 26.8f, -0.7f, 31.8f, -0.7f, 36.7f, -0.3f,
            41.7f, 0.0f, 46.7f, 0.4f, 51.7f, 0.7f, 56.7f, 0.9f, 61.7f, 1.2f, 66.7f, 1.4f, 71.7f, 1.5f, 76.7f, 1.6f,
            81.7f, 1.6f, 86.7f, 1.5f, 91.7f, 1.3f, 96.7f, 1.1f, 101.7f, 0.8f, 106.7f, 0.3f, 111.6f, -0.2f, 116.6f, -0.9f,
            121.6f, -1.5f, 126.5f, -2.3f, 131.4f, -3.1f, 136.4f, -3.9f, 141.3f, -4.8f, 146.2f, -5.7f, 151.1f, -6.6f, 156.0f, -7.6f,
            160.9f, -8.5f, 165.8f, -9.5f, 170.7f, -10.6f, 175.6f, -11.6f, 180.5f, -12.6f, 185.4f, -13.6f, 190.3f, -14.7f, 195.3f, -15.1f,
            199.9f, -13.4f, 203.0f, -9.5f, 204.5f, -4.7f, 205.1f, 0.2f, 205.7f, 5.2f, 206.4f, 10.2f, 207.1f, 15.1f, 208.0f, 20.0f,
            208.8f, 25.0f, 209.6f, 29.9f, 210.3f, 34.9f, 211.0f, 39.8f, 211.6f, 44.8f, 212.0f, 49.8f, 212.2f, 54.8f, 212.3f, 59.8f,
            212.2f, 64.8f, 212.2f, 69.8f, 212.1f, 74.8f, 212.0f, 79.8f, 211.9f, 84.8f, 211.6f, 89.8f, 211.4f, 94.7f, 211.0f, 99.7f,
            210.5f, 104.7f, 209.9f, 109.7f, 209.1f, 114.6f, 208.1f, 119.5f, 206.9f, 124.4f, 205.3f, 129.1f, 203.3f, 133.7f, 200.8f, 138.0f,
            197.9f, 142.1f, 194.7f, 145.9f, 191.0f, 149.3f, 187.1f, 152.4f, 182.8f, 155.0f, 178.4f, 157.3f, 173.7f, 159.2f, 169.0f, 160.7f,
            164.1f, 162.0f, 159.2f, 163.0f, 154.3f, 163.8f, 149.3f, 164.4f, 144.3f, 164.6f, 139.4f, 164.4f, 134.4f, 164.0f, 129.4f, 163.3f,
            124.5f, 162.5f, 119.6f, 161.6f, 114.7f, 160.7f, 109.8f, 159.6f, 104.9f, 158.6f, 100.0f, 157.6f, 95.1f, 156.6f, 90.2f, 155.6f,
            85.2f, 154.8f, 80.3f, 154.0f, 75.3f, 153.3f, 70.4f, 152.8f, 65.4f, 152.5f, 60.4f, 152.3f, 55.4f, 152.3f, 50.4f, 152.4f,
            45.4f, 152.6f, 40.4f, 152.9f, 35.4f, 153.3f, 30.4f, 153.7f, 25.4f, 154.2f, 20.5f, 154.7f, 15.5f, 155.2f, 10.5f, 155.8f,
            5.5f, 156.4f, 0.6f, 157.0f, -4.4f, 157.6f, -9.3f, 158.2f, -14.3f, 158.8f, -19.3f, 159.4f, -24.2f, 160.0f, -29.2f, 160.5f,
            -34.2f, 161.0f, -39.2f, 161.5f, -44.2f, 161.9f, -49.1f, 162.2f, -54.1f, 162.6f, -59.1f, 162.9f, -64.1f, 163.3f, -69.1f, 163.7f,
            -74.1f, 164.1f, -79.1f, 164.5f, -84.1f, 164.8f, -89.0f, 165.2f, -94.0f, 165.5f, -99.0f, 165.8f, -104.0f, 166.1f, -109.0f, 166.2f,
            -114.0f, 166.3f, -119.0f, 166.3f, -124.0f, 166.1f, -129.0f, 165.8f, -134.0f, 165.3f, -138.9f, 164.5f, -143.8f, 163.6f, -148.7f, 162.5f,
            -153.6f, 161.2f, -158.4f, 159.8f, -163.1f, 158.3f, -167.8f, 156.5f, -172.3f, 154.4f, -176.8f, 152.1f, -181.1f, 149.6f, -185.2f, 146.7f,
            -189.0f, 143.5f, -192.6f, 140.0f, -195.8f, 136.2f, -198.7f, 132.1f, -201.1f, 127.7f, -203.0f, 123.1f, -204.6f, 118.4f, -205.9f, 113.5f,
            -206.9f, 108.6f, -207.7f, 103.7f, -208.4f, 98.7f, -208.9f, 93.8f, -209.2f, 88.8f, -209.5f, 83.8f, -209.8f, 78.8f, -209.9f, 73.8f,
            -210.1f, 68.8f, -210.2f, 63.8f, -210.3f, 58.8f, -210.3f, 53.8f, -210.1f, 48.8f, -209.7f, 43.8f, -209.2f, 38.8f, -208.6f, 33.9f,
            -208.0f, 28.9f, -207.3f, 23.9f, -206.6f, 19.0f, -205.8f, 14.1f, -205.1f, 9.1f, -204.4f, 4.2f, -203.8f, -0.8f, -203.2f, -5.8f,
            -202.6f, -10.7f, -201.1f, -15.5f, -198.2f, -19.5f, -193.7f, -21.6f,
        };

        static int Say => N.Length / 2;

        static Vector3 P(int i)
        {
            i = (i % Say + Say) % Say;
            return new Vector3(N[i * 2], 0, N[i * 2 + 1]);
        }

        /// Arabayı turda en çok v (m/s) ile sürer, virajdan önce yavaşlar.
        public static void Sur(CarPhysics c, float v)
        {
            var yer = c.transform.position;
            yer.y = 0;
            int en = 0;
            float d = 1e9f;
            for (int i = 0; i < Say; i++)
            {
                float k = (P(i) - yer).sqrMagnitude;
                if (k < d)
                {
                    d = k;
                    en = i;
                }
            }

            // önündeki virajların kaldıracağı hız: yanal 0,35 g, fren 0,3 g
            float izin = v;
            for (int i = 1; i < 10; i++)
            {
                float donus = Vector3.Angle(P(en + i) - P(en + i - 1), P(en + i + 1) - P(en + i)) * Mathf.Deg2Rad;
                float viraj2 = 3.5f / Mathf.Max(donus / Aralik, .001f);
                izin = Mathf.Min(izin, Mathf.Sqrt(viraj2 + 2 * 3 * (i - 1) * Aralik));
            }

            int ileri = 1 + Mathf.RoundToInt((3 + c.speed * .45f) / Aralik);
            var yon = Vector3.ProjectOnPlane(c.transform.forward, Vector3.up);
            c.inSteer = Mathf.Clamp(Vector3.SignedAngle(yon, P(en + ileri) - yer, Vector3.up) / 22, -1, 1);
            c.inThr = Mathf.Clamp((izin - c.speed) * .25f + .08f, 0, .7f);
            c.inBrk = Mathf.Clamp01((c.speed - izin - .7f) * .25f);
            c.inHand = 0;
        }
    }
}
