using System.IO;
using UnityEngine;

namespace Yanlama.EditorTools
{
    public static class SynthTest
    {
        /// Sesi hoparlörden çalmadan dosyaya yazar.
        public static string Wav()
        {
            const int R = 48000;
            var s = new EngineSynth(R)
            {turbo = true, exhaust = .7f, turboSize = .6f};
            var o = new float[R * 14];
            var b = new float[256];
            float rpm = 850;
            for (int i = 0; i < o.Length; i += 256)
            {
                float t = i / (float)R;
                if (t < 2)
                {
                    s.load = 0;
                    rpm = 850;
                }
                else if (t < 5)
                {
                    s.load = 1;
                    rpm = 1500 + (t - 2) / 3 * 5800;
                    s.boost = Mathf.Clamp01((t - 2.8f));
                }
                else if (t < 5.05f)
                {
                    s.load = 0;
                    if (s.boost > 0)
                    {
                        s.Bov(1);
                        s.Pop();
                        s.boost = 0;
                    }
                }
                else if (t < 8)
                {
                    s.load = .9f;
                    rpm = 4200 + (t - 5) / 3 * 3000;
                    s.boost = 1;
                    s.cut = t > 7.5f && (int)(t * 18) % 2 == 0;
                }
                else if (t < 11)
                {
                    s.cut = false;
                    s.load = .8f;
                    rpm = 6000;
                    s.squeal = 1;
                    s.squealPitch = 1 + .2f * Mathf.Sin(t * 3);
                }
                else
                {
                    s.squeal = 0;
                    s.load = 0;
                    rpm = Mathf.Lerp(rpm, 900, .01f);
                    s.boost = 0;
                }

                s.rpm = rpm;
                System.Array.Clear(b, 0, 256);
                s.Render(b, 1);
                System.Array.Copy(b, 0, o, i, Mathf.Min(256, o.Length - i));
            }

            var p = Path.Combine(YMesh.RawDir, "motor.wav");
            using var w = new BinaryWriter(File.Create(p));
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + o.Length * 2);
            w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(R);
            w.Write(R * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            w.Write(o.Length * 2);
            float mx = 0;
            foreach (var v in o)
            {
                mx = Mathf.Max(mx, Mathf.Abs(v));
                w.Write((short)(Mathf.Clamp(v, -1, 1) * 32000));
            }

            return "tepe " + mx;
        }
    }
}
