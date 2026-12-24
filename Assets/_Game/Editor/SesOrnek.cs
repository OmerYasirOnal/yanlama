using System;
using System.IO;
using UnityEngine;

namespace Yanlama.EditorTools
{
    /// Oyundaki motor hesabıyla kısa bir gezintiyi dosyaya yazar. Hiçbir şey çalınmaz.
    public static class SesOrnek
    {
        public const int Hiz = 48000;
        public const float Sure = 26;

        public struct An
        {
            public float oran, yuk, kayma, hiz;
            public bool calisir, kesik, iceride;
        }

        /// Bütün arabalar için aynı gezinti: marş, rölanti, gaz dokunuşu, üç vites, yanlama, yavaşlama, içeriden bir çekiş.
        public static An Gezinti(float t, float rolanti)
        {
            var a = new An {calisir = t > .9f, oran = rolanti};
            float D(float bas, float son) => Mathf.Clamp01((t - bas) / (son - bas));
            if (t is > 3.5f and < 5)
            {
                a.yuk = t < 3.9f ? 1 : 0;
                a.oran = t < 3.9f ? Mathf.Lerp(rolanti, .65f, D(3.5f, 3.9f)) : Mathf.Lerp(.65f, rolanti, D(3.9f, 5));
            }
            else if (t is >= 5 and < 7.2f)
                a = new An {calisir = true, yuk = 1, oran = Mathf.Lerp(.28f, 1, D(5, 7.2f)), hiz = 12 * D(5, 7.2f)};
            else if (t is >= 7.2f and < 7.5f)
                a = new An {calisir = true, oran = Mathf.Lerp(1, .6f, D(7.2f, 7.5f)), hiz = 12};
            else if (t is >= 7.5f and < 10.3f)
                a = new An {calisir = true, yuk = 1, oran = Mathf.Lerp(.6f, 1, D(7.5f, 10.3f)), hiz = 12 + 9 * D(7.5f, 10.3f)};
            else if (t is >= 10.3f and < 10.6f)
                a = new An {calisir = true, oran = Mathf.Lerp(1, .68f, D(10.3f, 10.6f)), hiz = 21};
            else if (t is >= 10.6f and < 13)
                a = new An {calisir = true, yuk = 1, oran = Mathf.Lerp(.68f, .9f, D(10.6f, 13)), hiz = 21 + 6 * D(10.6f, 13)};
            else if (t is >= 13 and < 14)
                a = new An {calisir = true, oran = Mathf.Lerp(.9f, .6f, D(13, 14)), hiz = 27 - 12 * D(13, 14)};
            else if (t is >= 14 and < 18)
            {
                a = new An {calisir = true, yuk = .9f, oran = .86f + .15f * Mathf.Sin((t - 14) * 2.6f), hiz = 14};
                a.kayma = Mathf.Clamp01((t - 14) * 2) * (.7f + .3f * Mathf.Sin(t * 3));
                a.kesik = a.oran > .99f && (int)(t * 18) % 2 == 0;
            }
            else if (t is >= 18 and < 21)
                a = new An {calisir = true, oran = Mathf.Lerp(.8f, rolanti, D(18, 20.5f)), hiz = 14 * (1 - D(18, 21))};
            else if (t >= 21)
                a = new An {calisir = true, iceride = true, yuk = 1, oran = Mathf.Lerp(.35f, 1, D(21, 25.7f)), hiz = 6 + 14 * D(21, 25.7f)};
            return a;
        }

        public static readonly float[] Birakma = {7.2f, 10.3f, 13};

        /// Kaydırmalı okuyan, süzgeçli bir döngü: AudioSource ve AudioLowPassFilter'ın dosyaya yazan karşılığı.
        class Okur
        {
            readonly float[] d;
            readonly float adim;
            double yer;
            public float ses, perde = 1;

            public Okur(string ad)
            {
                var c = SesListesi.Yukle(ad);
                var ham = new float[c.samples * c.channels];
                if (!c.GetData(ham, 0))
                    throw new Exception("okunamadı: " + ad);
                d = new float[c.samples];
                for (int i = 0; i < ham.Length; i++)
                    d[i / c.channels] += ham[i] / c.channels;
                adim = c.frequency / (float)Hiz;
            }

            public float Al(bool dongu = true)
            {
                int i = (int)yer;
                if (!dongu && i >= d.Length - 1)
                    return 0;
                float f = (float)(yer - i);
                float v = d[i % d.Length] * (1 - f) + d[(i + 1) % d.Length] * f;
                yer += adim * perde;
                if (dongu && yer >= d.Length)
                    yer -= d.Length;
                return v * ses;
            }
        }

        public static string Yaz(string araba, string dosya)
        {
            var s = CarSpec.Get(araba);
            int cizgi = Mathf.RoundToInt(s.redline);
            var k = SesListesi.Motor(araba);
            var perde = new float[k.Length];
            var guc = new float[k.Length];
            var motor = Array.ConvertAll(k, q => new Okur(q.dosya));
            var lastik = new Okur(SesListesi.Lastik);
            var yol = new Okur(SesListesi.Yol);
            var ruzgar = new Okur(SesListesi.Ruzgar);
            var sokak = new Okur(SesListesi.SokakGunduz) {ses = .09f};
            var mars = new Okur(SesListesi.Mars) {ses = .5f};
            var pat = Array.ConvertAll(SesListesi.Patlama, q => new Okur(q) {ses = .45f});
            var bos = Array.ConvertAll(SesListesi.Bosaltma, q => new Okur(q) {ses = .5f});

            var o = new float[(int)(Hiz * Sure)];
            float calisma = 0, yuk = 0, y1 = 0, y2 = 0, ses = 0;
            An a = default;
            float kat = 1;
            for (int i = 0; i < o.Length; i++)
            {
                float t = i / (float)Hiz;
                if (i % 480 == 0)
                {
                    const float dt = .01f;
                    a = Gezinti(t, s.idle / cizgi);
                    calisma = Mathf.MoveTowards(calisma, a.calisir ? 1 : 0, dt / .7f);
                    yuk = Mathf.MoveTowards(yuk, a.yuk, dt * 9);
                    MotorKarisimi.Katmanlar(k, a.oran * cizgi, perde, guc);
                    for (int j = 0; j < k.Length; j++)
                    {
                        motor[j].perde = perde[j];
                        motor[j].ses = guc[j];
                    }

                    ses = calisma * MotorKarisimi.Seviye(a.oran, yuk, 1, a.kesik, a.iceride);
                    kat = 1 - Mathf.Exp(-2 * Mathf.PI * MotorKarisimi.Suzgec(a.oran, yuk, 1, a.iceride) / Hiz);
                    float ic = a.iceride ? .56f : 1;
                    lastik.ses = .42f * Mathf.Sqrt(Mathf.Clamp01(a.kayma)) * ic;
                    yol.ses = .3f * Mathf.Clamp01(a.hiz / 35) * ic;
                    ruzgar.ses = .4f * Mathf.Clamp01(a.hiz * a.hiz / 2500);
                }

                float m = 0;
                foreach (var q in motor)
                    m += q.Al();
                y1 += (m * ses - y1) * kat;
                y2 += (y1 - y2) * kat;
                float v = y2 + lastik.Al() + yol.Al() + ruzgar.Al() + sokak.Al() + mars.Al(false);
                for (int j = 0; j < Birakma.Length; j++)
                    if (t > Birakma[j])
                        v += pat[j].Al(false) + (s.turbo ? bos[j].Al(false) : 0);
                o[i] = v * .8f;
            }

            return Wav(dosya, o);
        }

        public static string Wav(string dosya, float[] o)
        {
            using var w = new BinaryWriter(File.Create(dosya));
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + o.Length * 2);
            w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(Hiz);
            w.Write(Hiz * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            w.Write(o.Length * 2);
            float tepe = 0;
            foreach (var v in o)
            {
                tepe = Mathf.Max(tepe, Mathf.Abs(v));
                w.Write((short)(Mathf.Clamp(v, -1, 1) * 32000));
            }

            return $"{Path.GetFileName(dosya)}: tepe {tepe:F2}";
        }
    }
}
