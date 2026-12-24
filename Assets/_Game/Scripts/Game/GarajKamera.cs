using UnityEngine;

namespace Yanlama
{
    /// Garaj kamerası: arabanın çevresinde döner, seçilen parçaya yaklaşır, motor için kaputu açar.
    public class GarajKamera
    {
        /// bakılacak yer: 0 genel 1 ön 2 arka 3 teker 4 motor 5 iç
        public int focus;
        public bool Interior => focus == 5;

        // g: şimdiki değer, t: gidilecek değer (yön, eğim, uzaklık, hedef nokta)
        float gy = 145, gp = 11, gd = 5.6f;
        float tgy = 145, tgp = 11, tgd = 5.6f;
        Vector3 gt, tgt;
        float idle;
        bool hoodOpen;
        float hoodA;

        public void Focus(int f, CarVisual vis)
        {
            focus = f;
            (tgt, tgy, tgp, tgd) = f switch
            {
                1 => (new Vector3(0, .55f, 1.2f), 158f, 8f, 3.9f),
                2 => (new Vector3(0, .6f, -1.2f), 28f, 10f, 3.9f),
                3 => (new Vector3(.8f, .35f, vis ? vis.meta.axF : 1.2f), 112f, 6f, 2.1f),
                4 => (new Vector3(0, .72f, 1.35f), 170f, 38f, 2.5f),
                5 => (new Vector3(0, .95f, -.2f), 0f, 6f, 0f),
                _ => (new Vector3(0, .58f, 0), 146f, 9f, 5.9f)
            };
            if (vis)
                hoodOpen = f == 4;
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
            else if ((idle += udt) > 6 && focus == 0)
                tgy += udt * 4;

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

            var q = t.rotation * Quaternion.Euler(gp, gy + 180, 0);
            var piv = t.TransformPoint(gt);
            cam.transform.SetPositionAndRotation(piv - q * Vector3.forward * gd + q * Vector3.right * gd * .115f, q);
            return 38;
        }
    }
}
