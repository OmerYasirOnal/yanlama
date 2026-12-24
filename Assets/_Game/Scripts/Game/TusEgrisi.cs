using UnityEngine;

namespace Yanlama
{
    /// Basılı ya da bırakılmış tuşu gaz, fren ve direksiyona çevirir. Ölçüm düzeneği (tools/surus.sh) de bunu kullanır.
    public class TusEgrisi
    {
        public float gaz, fren, yon;

        public void Adim(float hedefGaz, float hedefFren, float hedefYon, float dt)
        {
            gaz = Mathf.MoveTowards(gaz, hedefGaz, dt * (hedefGaz > 0 ? 5 : 9));
            fren = Mathf.MoveTowards(fren, hedefFren, dt * (hedefFren > 0 ? 4 : 10));

            float hiz = 2.9f;
            if (hedefYon == 0)
                hiz = 4.6f;
            else if (yon != 0 && Mathf.Sign(hedefYon) != Mathf.Sign(yon))
                hiz = 7.5f;
            yon = Mathf.MoveTowards(yon, hedefYon, dt * hiz);
        }
    }
}
