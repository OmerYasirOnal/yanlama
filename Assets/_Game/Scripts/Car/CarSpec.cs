using UnityEngine;

namespace Yanlama
{
    /// Fabrika çıkışı araç verileri (SI birimleri, tork Nm).
    public class CarSpec
    {
        public string id, title, desc;
        public int price;
        public float mass, frontW, cgH, idle, redline, inertia, natBoost, finalD, shift, cda, maxSteer, brake, springF, springR, arbF, arbR, tyreMu, spool;
        public float[] rpm, tq, gears;
        public bool turbo;
        public float tyreW, rimR, baseLock;
        public static readonly CarSpec[] All =
        {
            new() {id = "atmaca", title = "Atmaca 1.6", desc = "80'lerin köşeli sedanı. Hafif, arkadan itiş, modifiyenin alfabesi.", price = 0, mass = 985, frontW = .54f, cgH = .53f, idle = 850, redline = 6200, inertia = .13f, finalD = 4.10f, shift = .34f, cda = .78f, maxSteer = 36, brake = 1500, springF = 21000, springR = 19000, arbF = 7500, arbR = 2800, tyreMu = .90f, spool = 2700, tyreW = .175f, rimR = .165f, baseLock = .04f, rpm = new float[]{500, 1000, 2000, 3000, 3600, 4500, 5500, 6200, 7000, 8000}, tq = new float[]{60, 88, 114, 127, 131, 127, 114, 98, 74, 30}, gears = new[]{3.67f, 2.10f, 1.36f, 1.00f, .86f}},
            new() {id = "poyraz", title = "Poyraz 200T", desc = "90'ların turbo kupesi. Hafif burun, kilitli diferansiyel, tam drift arabası.", price = 42000, mass = 1255, frontW = .55f, cgH = .48f, idle = 900, redline = 7400, inertia = .15f, natBoost = .70f, turbo = true, finalD = 4.08f, shift = .27f, cda = .66f, maxSteer = 40, brake = 2300, springF = 27000, springR = 25000, arbF = 11000, arbR = 5500, tyreMu = .98f, spool = 3000, tyreW = .215f, rimR = .205f, baseLock = .32f, rpm = new float[]{500, 1000, 2000, 3000, 4000, 5000, 6000, 7000, 7600, 8600}, tq = new float[]{80, 118, 146, 164, 176, 180, 174, 156, 136, 60}, gears = new[]{3.32f, 1.90f, 1.31f, 1.00f, .76f}},
            new() {id = "lodos", title = "Lodos 2.8i", desc = "Uzun burunlu altı silindirli sedan. Ağır ama torku her devirde hazır.", price = 78000, mass = 1400, frontW = .51f, cgH = .52f, idle = 750, redline = 6500, inertia = .21f, finalD = 3.38f, shift = .30f, cda = .68f, maxSteer = 41, brake = 2700, springF = 29000, springR = 28000, arbF = 10000, arbR = 4500, tyreMu = .98f, spool = 2900, tyreW = .225f, rimR = .215f, baseLock = .20f, rpm = new float[]{500, 1000, 2000, 3000, 3950, 5000, 6000, 6500, 7200, 8000}, tq = new float[]{130, 185, 232, 262, 280, 268, 240, 212, 160, 60}, gears = new[]{4.21f, 2.49f, 1.66f, 1.24f, 1.00f}}
        };
        public static CarSpec Get(string id)
        {
            foreach (var c in All)
                if (c.id == id)
                    return c;
            return All[0];
        }
    }

    /// Araç + parça + ayar = fizik motorunun kullandığı canlı değerler.
    public class Live
    {
        public CarSpec s;
        /// mass: takılı parçalar ve sürücüyle. yukF, yukR: yayların ayarlandığı fabrika yükü, bir teker (N).
        public float mass, frontW, cgH, yukF, yukR;
        public Vector3 atalet;
        public float redline, limiter, idle, inertia, tqMul, boostMax, spoolRpm, lag, shift, final, lockA, lockD, preload, brakeF, brakeR, handbrake, maxSteer, muF, muR, tyreWF, tyreWR, dfF, dfR, cda, clutch, arbF, arbR, camF, camR, toe, pF, pR, hF, hR;
        public float[] gears;
        public float kF, kR, bumpF, bumpR, rebF, rebR, peak;
        public bool turbo;
        public int exhaust;
        public static Live From(CarSpec s, CarSave c)
        {
            var l = new Live{s = s};
            int U(int i) => c.up[i];
            float T(int i) => c.Unlocked(i) ? c.tune[i] : i == Tn.Final ? s.finalD : i == Tn.LockA ? s.baseLock : i == Tn.LockD ? s.baseLock * .5f : Tn.Defs[i].def;
            (l.mass, l.frontW, l.cgH, l.atalet) = Agirlik.Topla(s, c, true);
            var fab = Agirlik.Fabrika(s);
            l.yukF = fab.kg * 9.81f * fab.on * .5f;
            l.yukR = fab.kg * 9.81f * (1 - fab.on) * .5f;
            l.idle = s.idle;
            l.redline = s.redline + new[]{0, 250, 600, 1100}[U(Up.Engine)];
            l.limiter = l.redline + 150;
            l.inertia = s.inertia * new[]{1, .95f, .86f, .74f}[U(Up.Engine)];
            l.tqMul = new[]{1, 1.08f, 1.18f, 1.30f}[U(Up.Engine)] * new[]{1, 1.015f, 1.03f, 1.05f}[U(Up.Exhaust)];
            l.turbo = c.HasTurbo;
            l.boostMax = l.turbo ? Mathf.Lerp(.2f, c.MaxBoost, Mathf.InverseLerp(.2f, 1, c.tune[Tn.Boost])) : 0;
            int tl = U(Up.Turbo);
            l.spoolRpm = (tl > 0 ? new[]{0, 2500, 3400, 4500}[tl] : s.spool) - U(Up.Exhaust) * 130;
            l.lag = tl > 0 ? new[]{0, .32f, .55f, .85f}[tl] : .45f;
            l.exhaust = U(Up.Exhaust);
            l.shift = s.shift * new[]{1, .74f, .55f, .22f}[U(Up.Gearbox)];
            l.final = T(Tn.Final);
            float cl = T(Tn.Close);
            l.gears = (float[])s.gears.Clone();
            int n = l.gears.Length;
            for (int i = 0; i < n - 1; i++)
            {
                float top = l.gears[n - 1];
                l.gears[i] = Mathf.Lerp(l.gears[i], top * Mathf.Pow(l.gears[0] * .80f / top, (n - 1f - i) / (n - 1f)), cl);
            }

            l.lockA = T(Tn.LockA);
            l.lockD = T(Tn.LockD);
            l.preload = s.baseLock * 90 + 15 * U(Up.Diff);
            if (l.lockA > .985f)
                l.preload = 5000;
            float bf = s.brake * new[]{1, 1.18f, 1.42f, 1.7f}[U(Up.Brakes)] * T(Tn.BForce), bi = T(Tn.Bias);
            l.brakeF = bf * bi * 2;
            l.brakeR = bf * (1 - bi) * 2;
            l.handbrake = 1900;
            l.maxSteer = s.maxSteer * new[]{1, 1.06f, 1.28f, 1.50f}[U(Up.Steer)] * T(Tn.Lock);
            // iyi amortisör tekeri yerde tutar: her kademe tutunmaya %1,5 ekler
            float mu = s.tyreMu * new[]{1, 1.09f, 1.19f, 1.30f}[U(Up.Tyres)] * (1 + .015f * U(Up.Susp));
            float Pg(float p) => 1 - .16f * Mathf.Pow((p - 2.2f) / .9f, 2);
            l.pF = T(Tn.PF);
            l.pR = T(Tn.PR);
            l.muF = mu * Pg(l.pF);
            l.muR = mu * Pg(l.pR);
            l.tyreWF = Agirlik.LastikEni(s, c, true);
            l.tyreWR = Agirlik.LastikEni(s, c, false);
            l.peak = 1 - .05f * U(Up.Tyres);
            l.dfF = c.lip ? .10f : 0;
            l.dfR = (c.rear == 2 ? .34f : c.rear == 1 ? .09f : 0) + (c.diffuser ? .06f : 0);
            l.cda = s.cda + (c.rear == 2 ? .05f : 0) + (c.flares ? .02f : 0) + l.dfR * .06f;
            l.hF = T(Tn.HF);
            l.hR = T(Tn.HR);
            float sb = new[]{1, 1.3f, 1.55f, 1.8f}[U(Up.Susp)];
            l.kF = s.springF * sb * T(Tn.SF);
            l.kR = s.springR * sb * T(Tn.SR);
            // amortisör fabrika yüküne göre ayarlıdır, parça takınca kendiliğinden değişmez
            float cF = 2 * Mathf.Sqrt(l.kF * l.yukF / 9.81f), cR = 2 * Mathf.Sqrt(l.kR * l.yukR / 9.81f), z = new[]{.26f, .32f, .37f, .41f}[U(Up.Susp)];
            l.bumpF = cF * z * .75f * T(Tn.Bump);
            l.bumpR = cR * z * .75f * T(Tn.Bump);
            l.rebF = cF * z * 1.35f * T(Tn.Reb);
            l.rebR = cR * z * 1.35f * T(Tn.Reb);
            l.arbF = s.arbF * T(Tn.AF);
            l.arbR = s.arbR * T(Tn.AR);
            l.camF = T(Tn.CF);
            l.camR = T(Tn.CR);
            l.toe = T(Tn.Toe);
            float maxT = 0;
            foreach (var t in s.tq)
                maxT = Mathf.Max(maxT, t);
            l.clutch = maxT * l.tqMul * (1 + l.boostMax * .85f) * 1.7f + 60;
            l.VitesDevirleri();
            return l;
        }

        float[] vitesDevri;
        /// Tam gazda bu vitesten çıkılacak devir: üst vites tekere daha çok kuvvet vermeye başladığı an.
        public float VitesDevri(int vites) => vitesDevri[Mathf.Clamp(vites, 1, gears.Length) - 1];

        void VitesDevirleri()
        {
            float son = redline * .97f;
            vitesDevri = new float[gears.Length];
            for (int i = 0; i < gears.Length; i++)
            {
                vitesDevri[i] = son;
                if (i == gears.Length - 1)
                    break;
                float oran = gears[i + 1] / gears[i];
                for (float r = redline * .6f; r < son; r += 50)
                {
                    float simdi = Torque(r) * (1 + BoostAt(r) * .80f);
                    float ustte = Torque(r * oran) * (1 + BoostAt(r * oran) * .80f) * oran;
                    if (ustte < simdi)
                        continue;
                    vitesDevri[i] = r;
                    break;
                }
            }
        }

        public float Torque(float rpm)
        {
            var r = s.rpm;
            float x = rpm * s.redline / redline * .35f + rpm * .65f;
            if (x <= r[0])
                return s.tq[0] * tqMul * x / r[0];
            for (int i = 1; i < r.Length; i++)
                if (x < r[i])
                    return Mathf.Lerp(s.tq[i - 1], s.tq[i], (x - r[i - 1]) / (r[i] - r[i - 1])) * tqMul;
            return 0;
        }

        public (float hp, float hpRpm, float nm, float nmRpm) Peak()
        {
            float bh = 0, br = 0, bn = 0, bnr = 0;
            for (float r = 1500; r <= redline; r += 50)
            {
                float t = Torque(r) * (1 + BoostAt(r) * .80f), h = t * r / 7022f;
                if (h > bh)
                {
                    bh = h;
                    br = r;
                }

                if (t > bn)
                {
                    bn = t;
                    bnr = r;
                }
            }

            return (bh, br, bn, bnr);
        }

        public float BoostAt(float rpm) => turbo ? boostMax * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(spoolRpm * .55f, spoolRpm * 1.12f, rpm)) : 0;
    }
}
