using UnityEngine;

namespace Yanlama
{
    /// Çarpılınca devrilen sokak eşyası: uzakta fizik uyur, oyuncu geri dönünce yerine konabilir.
    /// Kendi dosyasında durmalı: başka sınıfın dosyasındayken Unity prefab bağını kaydedemiyor.
    public class Prop : MonoBehaviour
    {
        Vector3 p;
        Quaternion r;
        Rigidbody b;
        void Awake()
        {
            p = transform.position;
            r = transform.rotation;
            b = GetComponent<Rigidbody>();
        }

        void Start()
        {
            if (b)
                b.Sleep();
        }

        public void ResetProp()
        {
            if (!b)
                return;
            b.linearVelocity = Vector3.zero;
            b.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(p, r);
            b.Sleep();
        }
    }
}
