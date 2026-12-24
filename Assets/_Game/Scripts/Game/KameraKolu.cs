using UnityEngine;

namespace Yanlama
{
    /// Takip kamerasını arabaya bağlayan kol. Arada duvar varsa kısalır ve yükselir, hiçbir zaman duvarın içine girmez.
    public class KameraKolu
    {
        const float Kure = .30f, Yandan = 14, EnDik = 42;
        /// Kendiliğinden yükselince kolun ucundan en çok bu kadar yukarı çıkar (metre): birinci kat balkonlarının altında kalır.
        const float Tavan = 1.1f;
        const int Duvar = 1;
        float boy, dik;

        /// kok: kolun arabadaki ucu, bakis: kameranın baktığı yön, istenen: engelsiz kol boyu. Kameranın yerini verir.
        public Vector3 Yer(Vector3 kok, Quaternion bakis, float istenen, float dt, bool hemen)
        {
            // yan duyargalar duvarı önceden görür, kol duvara varmadan kısalmaya başlar
            float orta = Duvara(kok, bakis, 0, istenen);
            float yan = Mathf.Min(Duvara(kok, bakis, Yandan, istenen), Duvara(kok, bakis, -Yandan, istenen));
            float rahat = Mathf.Min(orta, Mathf.Lerp(yan, istenen, .35f));

            float dikHedef = EnDik * Mathf.InverseLerp(.85f, .30f, rahat / istenen);
            dik = hemen ? dikHedef : Mathf.Lerp(dik, dikHedef, 1 - Mathf.Exp(-dt * 5));
            float egim = Egim(bakis);
            float tavanAci = Mathf.Asin(Mathf.Clamp01(Tavan / Mathf.Max(boy, Tavan))) * Mathf.Rad2Deg;
            float aci = Mathf.Max(egim, Mathf.Min(egim + dik, tavanAci));
            var yon = Quaternion.AngleAxis(bakis.eulerAngles.y, Vector3.up) * Quaternion.Euler(aci, 0, 0) * Vector3.back;

            // yükselince önü açıldıysa kol o kadar kısalmaz
            float sinir = Bos(kok, yon, istenen);
            float hedef = Mathf.Min(sinir, Mathf.Max(rahat, sinir * .8f));
            float hiz = hedef < boy ? 12 : 2.5f;
            boy = hemen ? hedef : Mathf.Lerp(boy, hedef, 1 - Mathf.Exp(-dt * hiz));
            boy = Mathf.Min(boy, sinir);
            return kok + yon * boy;
        }

        static float Egim(Quaternion q) => Mathf.DeltaAngle(0, q.eulerAngles.x);

        /// Duvara kadar boşluk. Zemin duvar sayılmaz: yokuşta ve alttan bakarken kamera boşuna yükselmesin.
        static float Duvara(Vector3 kok, Quaternion bakis, float sapma, float boy)
        {
            var yon = Quaternion.AngleAxis(sapma, Vector3.up) * bakis * Vector3.back;
            return Carp(kok, Kure, yon, boy, out var h) && h.normal.y < .5f ? h.distance : boy;
        }

        static float Bos(Vector3 kok, Vector3 yon, float boy) => Carp(kok, Kure, yon, boy, out var h) ? h.distance : boy;

        static readonly RaycastHit[] carpan = new RaycastHit[12];

        /// Yoldaki ilk büyük engel. Direk ve ağaç gövdesi sayılmaz: kamera her direkte zıplamasın.
        static bool Carp(Vector3 kok, float kure, Vector3 yon, float boy, out RaycastHit enYakin)
        {
            enYakin = default;
            int n = Physics.SphereCastNonAlloc(kok, kure, yon, carpan, boy, Duvar, QueryTriggerInteraction.Ignore);
            float en = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var h = carpan[i];
                var olcu = h.collider.bounds.size;
                if (h.distance <= 0 || h.distance >= en || Mathf.Max(olcu.x, olcu.z) < 1)
                    continue;
                en = h.distance;
                enYakin = h;
            }

            return en < float.MaxValue;
        }

        /// Arabanın burnundaki kameranın önünde kalan boşluk (metre), en çok uzak kadar.
        public static float OnBosluk(Vector3 orta, Vector3 ileri, float burun, float uzak) =>
            Carp(orta, .15f, ileri, burun + uzak, out var h) ? Mathf.Max(0, h.distance + .15f - burun) : uzak;
    }
}
