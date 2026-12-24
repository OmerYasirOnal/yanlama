using System;

namespace Yanlama
{
    /// Motor, turbo, lastik ve rüzgâr sesini örnek örnek üretir (kayıt kullanılmaz).
    public class EngineSynth
    {
        public volatile float rpm = 850, load, boost, exhaust, squeal, squealPitch = 1, wind, road, inside, turboSize, whine;
        public volatile bool turbo, cut, on = true;
        public volatile int cyl = 4;
        volatile int bov, pop, thud;
        volatile float bovAmp, thudAmp;
        readonly float sr;
        uint rng = 12345;
        double ph;
        float env, envN, nlp, r, l, b, ex, sq, wi, ro, ins, sqPh, sqPh2, bovT, popT, thT, thPh, turPh, whPh, lim = 1;
        int lastBov, lastPop, lastThud, fire;
        readonly float[] d1 = new float[4096], d2 = new float[4096];
        int di;
        float fb1, fb2, hp, hpx, cab1, cab2, dc;
        readonly float[] vari = {1, .82f, 1.10f, .90f, 1.06f, .86f};
        struct BP
        {
            public float b0, a1, a2, z1, z2;
            public void Set(float f, float q, float sr)
            {
                float w = 2 * MathF.PI * f / sr, al = MathF.Sin(w) / (2 * q), a0 = 1 + al;
                b0 = al / a0;
                a1 = -2 * MathF.Cos(w) / a0;
                a2 = (1 - al) / a0;
            }

            public float Run(float x)
            {
                float y = b0 * x + z1;
                z1 = -a1 * y + z2;
                z2 = -b0 * x - a2 * y;
                return y;
            }
        }

        BP p1, p2, p3, p4, s1, s2, tw, bo;
        public EngineSynth(float sr)
        {
            this.sr = sr;
            p1.Set(95, 1.4f, sr);
            p2.Set(210, 2.0f, sr);
            p3.Set(460, 2.2f, sr);
            p4.Set(1350, 1.5f, sr);
            s1.Set(880, 9, sr);
            s2.Set(1420, 11, sr);
            tw.Set(5200, 6, sr);
            bo.Set(2600, .9f, sr);
        }

        public void Bov(float a)
        {
            bovAmp = a;
            bov++;
        }

        public void Pop() => pop++;
        public void Thud(float a)
        {
            thudAmp = a;
            thud++;
        }

        float N()
        {
            rng ^= rng << 13;
            rng ^= rng >> 17;
            rng ^= rng << 5;
            return rng * 4.6566129e-10f - 1;
        }

        public void Render(float[] o, int ch)
        {
            int n = o.Length / ch;
            float kS = 1 - MathF.Exp(-1f / (sr * .025f));
            int dl1 = (int)Math.Clamp(sr / (62f + 14 * cyl), 40, 4000), dl2 = (int)(sr / 171f);
            float f1 = 700 + 160 * squealPitch;
            s1.Set(Math.Clamp(780 * squealPitch, 300, 3000), 8, sr);
            s2.Set(Math.Clamp(1210 * squealPitch, 400, 4000), 10, sr);
            for (int i = 0; i < n; i++)
            {
                r += ((on ? rpm : 0) - r) * kS;
                l += (load - l) * kS;
                b += (boost - b) * kS * .4f;
                ex += (exhaust - ex) * kS;
                sq += (squeal - sq) * kS * .7f;
                wi += (wind - wi) * kS;
                ro += (road - ro) * kS;
                ins += (inside - ins) * kS * .4f;
                ph += r / 120.0 / sr * cyl;
                float ns = N();
                nlp += (ns - nlp) * .25f;
                if (ph >= 1)
                {
                    ph -= 1;
                    fire = (fire + 1) % cyl;
                    float amp = (.32f + .85f * l) * vari[fire % 6] * (1 + .10f * N());
                    if (cut)
                        amp *= .12f;
                    env = amp;
                    envN = amp * (.35f + .6f * l);
                }

                float dec = 1 - (170 + r * .075f) / sr;
                env *= dec;
                envN *= dec * .9985f;
                float pul = env * (float)(1 - ph * .6) + envN * ns * .55f - dc;
                dc += (pul - dc) * .0012f;
                if (r < 60)
                    pul *= r / 60;
                if (pop != lastPop)
                {
                    lastPop = pop;
                    popT = 1;
                }

                if (popT > .001f)
                {
                    pul += popT * ns * 2.6f;
                    popT *= 1 - 95 / sr;
                }

                // egzoz borusu: iki geri beslemeli gecikme
                di = (di + 1) & 4095;
                float o1 = d1[(di - dl1) & 4095], o2 = d2[(di - dl2) & 4095];
                fb1 += (o1 - fb1) * .42f;
                fb2 += (o2 - fb2) * .30f;
                d1[di] = pul - fb1 * .52f;
                d2[di] = pul + fb2 * .46f;
                float x = pul * .55f + o1 * .55f + o2 * .4f;
                float body = p1.Run(x) * 2.4f + p2.Run(x) * 2.1f + p3.Run(x) * (1.2f + .9f * ex) + p4.Run(x) * (.35f + .9f * ex) * (.4f + l);
                float e = body * (1.1f + .9f * ex) + x * .20f;
                e = MathF.Tanh(e * (1.5f + .8f * l + .5f * ex)) * .62f;
                // mekanik ve emme
                float ind = nlp * l * .10f * MathF.Min(1, r / 5000);
                e += ind;
                float t = 0;
                if (turbo)
                {
                    float tf = (1700 + b * 3600 + r * .12f) * (1.25f - .35f * turboSize);
                    turPh += tf / sr;
                    turPh -= MathF.Floor(turPh);
                    t = MathF.Sin(turPh * 6.28318f) * .026f * MathF.Min(1, b * 1.6f) * (.5f + turboSize) + tw.Run(ns) * .22f * b * (.4f + turboSize) * l;
                }

                if (bov != lastBov)
                {
                    lastBov = bov;
                    bovT = 1;
                }

                if (bovT > .001f)
                {
                    float fl = .65f + .35f * MathF.Sin(bovT * bovT * 95);
                    t += bo.Run(ns) * bovT * fl * .85f * bovAmp;
                    bovT *= 1 - 6.5f / sr;
                }

                whPh += r * .0105f * whine / sr * 9;
                whPh -= MathF.Floor(whPh);
                float wh = whine > .01f ? MathF.Sin(whPh * 6.28318f) * .016f : 0;
                // lastik çığlığı: iki dar bant + titreşen testere
                float sqv = 0;
                if (sq > .003f)
                {
                    sqPh += (f1 + 60 * nlp) / sr;
                    sqPh -= MathF.Floor(sqPh);
                    float saw = (sqPh * 2 - 1) * .25f;
                    sqv = (s1.Run(ns * 1.6f + saw) * 1.5f + s2.Run(ns * 1.2f + saw) * .8f) * sq * .75f;
                }

                float rd = nlp * ro * .20f + ns * ro * .015f;
                hp += (ns - hp) * .06f;
                float wd = hp * wi * .42f;
                if (thud != lastThud)
                {
                    lastThud = thud;
                    thT = 1;
                    thPh = 0;
                }

                float th = 0;
                if (thT > .001f)
                {
                    thPh += (48 + 90 * thT * thT) / sr;
                    th = (MathF.Sin(thPh * 6.28318f) * .9f + ns * thT * .9f + p4.z1 * .0f) * thT * thT * thudAmp;
                    thT *= 1 - 9f / sr;
                }

                float mix = e * .60f + t + wh + sqv * .55f + rd + wd * .5f;
                cab1 += (mix - cab1) * .16f;
                cab2 += (cab1 - cab2) * .30f;
                mix = mix * (1 - ins) + (cab2 * 1.15f + mix * .12f) * ins + th * .85f;
                float a = MathF.Abs(mix);
                if (a * lim > .88f)
                    lim = .88f / a;
                else
                    lim += (1 - lim) * .00004f;
                mix *= lim;
                for (int c = 0; c < ch; c++)
                    o[i * ch + c] += mix * .8f;
            }
        }
    }
}
