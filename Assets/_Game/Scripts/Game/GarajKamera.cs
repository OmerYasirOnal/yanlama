using UnityEngine;

namespace Yanlama
{
    /// Garaj kamerası: arabayı panellerin arasında kalan boş alana ortalar, seçilen parçaya yaklaşır, motor için kaputu açar.
    public class GarajKamera
    {
        public const int Genel = 0, On = 1, Arka = 2, Teker = 3, Motor = 4, Ic = 5, Yan = 6;

        /// bakılacak yer (yukarıdaki sabitler)
        public int focus;
        public bool Interior => focus == Ic;

        // Panellerin boş bıraktığı alan, ekran genişliğinin oranı olarak. Arayüz her yerleşimde bildirir.
        static float bosSol = .24f, bosSag = .81f;
        public static void Bosluk(float sol, float sag)
        {
            bosSol = sol;
            bosSag = Mathf.Max(sag, sol + .2f);
        }

        // g: şimdiki değer, t: gidilecek değer. Yön, kameranın arabaya göre durduğu yer: 0 ön, 90 sağ yan, 180 arka.
        /// Arabanın bastığı zemin. Kamera zemine bağlıdır: yükseklik ayarında araba alçalır, kamera yerinde kalır.
        float zemin;
        float gy = 32, gp = 6, gd = 5.2f;
        float tgy = 32, tgp = 6, tgd = 5.2f;
        Vector3 gt, tgt;
        float kayma, olcek = 1;
        float idle, idleYon;
        bool hoodOpen;
        float hoodA;

        public void Focus(int f, CarVisual vis)
        {
            focus = f;
            idle = 0;
            float axF = vis ? vis.meta.axF : 1.2f;
            (tgt, tgy, tgp, tgd) = f switch
            {
                On => (new Vector3(0, .50f, .9f), 20f, 6f, 4.0f),
                Arka => (new Vector3(0, .55f, -.9f), 152f, 8f, 4.2f),
                Teker => (new Vector3(.8f, .34f, axF), 64f, 5f, 2.3f),
                Motor => (new Vector3(0, .62f, 1.3f), 14f, 33f, 2.7f),
                Ic => (new Vector3(0, .95f, -.2f), 0f, 6f, 0f),
                Yan => (new Vector3(0, .52f, 0), 84f, 2.5f, 6.1f),
                _ => (new Vector3(0, .56f, .55f), 32f, 6f, 5.2f)
            };
            if (vis)
                hoodOpen = f == Motor;
        }

        /// Kaput: garajda motora bakınca açılır, garajdan çıkınca kapanır.
        public void Hood(CarVisual vis, bool garage, float udt)
        {
            if (vis.P.TryGetValue("hood", out var hd) && garage)
            {
                hoodA = Mathf.MoveTowards(hoodA, hoodOpen ? 1 : 0, udt * 1.6f);
                hd.localRotation = Quaternion.Euler(-58 * Mathf.SmoothStep(0, 1, hoodA), 0, 0);
            }
            else if (hoodA > 0)
            {
                hoodA = 0;
                hd.localRotation = Quaternion.identity;
            }
        }

        /// Kamerayı yerleştirir, görüş açısını döndürür. snap: yumuşatmadan yerine otur.
        public float Tick(Camera cam, CarVisual vis, Vector2 look, float udt, bool snap)
        {
            var t = vis.transform;
            if (look.sqrMagnitude > .0001f)
            {
                idle = 0;
                tgy += look.x * 1.3f;
                tgp = Mathf.Clamp(tgp - look.y, Interior ? -40 : 1.5f, 70);
            }
            else
                Salin(udt);

            if (!Interior)
                tgd = Mathf.Clamp(tgd - Keys.zoom * .25f, 1.6f, 6.6f);

            float k = snap ? 1 : 1 - Mathf.Exp(-udt * 6);
            gy = Mathf.LerpAngle(gy, tgy, k);
            gp = Mathf.Lerp(gp, tgp, k);
            gd = Mathf.Lerp(gd, tgd, k);
            gt = Vector3.Lerp(gt, tgt, k);

            if (Interior)
            {
                var goz = t.TransformPoint(vis.Eye + new Vector3(.12f, .02f, -.12f));
                cam.transform.SetPositionAndRotation(goz, t.rotation * Quaternion.Euler(gp + 6, gy + 6, 0));
                return 72;
            }

            // Boş alanın ortası (-1..1) ve darlığı: alan daralınca kamera geri çekilir ki araba panelin altına girmesin.
            float orta = bosSol + bosSag - 1;
            float dar = 1.22f / ((bosSag - bosSol) * cam.aspect);
            kayma = Mathf.Lerp(kayma, orta, k);
            olcek = Mathf.Lerp(olcek, Mathf.Clamp(dar, .9f, 1.6f), k);

            // Duvara girmemek için uzaklık sınırlı; gerisini görüş açısı tamamlar.
            const float EnUzak = 7.8f;
            float ister = gd * olcek, d = Mathf.Min(ister, EnUzak);
            float yari = Mathf.Tan(19 * Mathf.Deg2Rad) * ister / d;
            float yana = kayma * d * yari * cam.aspect;
            if (Physics.Raycast(t.position + Vector3.up * .5f, Vector3.down, out var yer, 3, 1, QueryTriggerInteraction.Ignore))
                zemin = yer.point.y;
            var duz = Quaternion.Euler(0, t.eulerAngles.y, 0);
            var q = duz * Quaternion.Euler(gp, gy + 180, 0);
            var piv = new Vector3(t.position.x, zemin, t.position.z) + duz * gt;
            cam.transform.SetPositionAndRotation(piv - q * Vector3.forward * d - q * Vector3.right * yana, q);
            return 2 * Mathf.Atan(yari) * Mathf.Rad2Deg;
        }

        /// Kimse dokunmuyorsa genel bakış yavaşça öne doğru döner ve geri gelir; araba hep önden görünür, tabela panelin arkasına girmez.
        void Salin(float udt)
        {
            if (focus != Genel)
                return;
            if (idle < 6)
                idleYon = tgy;
            if ((idle += udt) > 6)
                tgy = idleYon - 9 * (1 - Mathf.Cos((idle - 6) * .2f));
        }
    }
}
