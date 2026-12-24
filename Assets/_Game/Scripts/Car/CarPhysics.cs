using System;
using UnityEngine;

namespace Yanlama
{
    /// Gerçekçilik ayarı: hazır üç düzey, istenirse yardımlar tek tek.
    [Serializable]
    public class Realism
    {
        public int level = 1;
        public bool abs = true, tcs, counter = true, autoGear = true, autoClutch = true, stall, tyreHeat, mechDamage = true;
        public float grip = 1;
        public static readonly string[] Names = {"Kolay", "Dengeli", "Simülasyon"};
        public static Realism Preset(int l) => l switch
        {
            0 => new Realism{level = 0, abs = true, tcs = true, counter = true, autoGear = true, autoClutch = true, grip = 1.12f, mechDamage = false},
            1 => new Realism{level = 1, abs = true, tcs = false, counter = true, autoGear = true, autoClutch = true, grip = 1},
            _ => new Realism{level = 2, abs = false, tcs = false, counter = false, autoGear = false, autoClutch = true, stall = true, tyreHeat = true, grip = 1}};
    }

    /// Kendi araç fiziğimiz: 200 Hz gövde, 800 Hz teker ve aktarma.
    [DefaultExecutionOrder(-20)]
    public class CarPhysics : MonoBehaviour
    {
        public class Wheel
        {
            public Vector3 mount;
            public bool front, left;
            public float y, yv, ry, ryPrev, omega, sx, sy, fz, fx, fy, steer, camber, temp = 45, slip, vx, vy, spin, muSurf = 1, rough, bent;
            public bool ground, locked;
            public Vector3 cp, n = Vector3.up, fwd, right;
            public string surf = "";
            public float slipPower, absT;
        }

        public Wheel[] W = new Wheel[4];
        public Rigidbody rb;
        public Live live;
        public Realism real = new();
        public CarSave save;
        public float inThr, inBrk, inSteer, inHand, inClutch;
        public bool engineOn = true;
        public float rpm => we * 9.5493f;
        public float we;
        public float boost, thr, steerDeg, clutchE, load;
        public int gear = 1;
        public bool shifting;
        public float shiftT;
        int nextGear;
        public float speed, latG, longG, driftAngle;
        public bool limiterCut, blowOff, tcsOn, absOn;
        public float engineHeat = 70, engineHp = 1, coolHp = 1, steerBias;
        public Action<int> onShift;
        public Action onStall, onBlowOff, onBackfire;
        float axF, axR, track, tyreR, idleI, gazT, limT, holdUp, hubMin, hubMax;
        int mask;
        Vector3 lastV;
        readonly RaycastHit[] hits = new RaycastHit[1];
        public float tyreRadius => tyreR;
        public float wheelbase => axF - axR;
        public float[] scrape = new float[1];
        float autoT;
        bool reverseArm;
        static readonly float[] Ang = {-58, -30, 0, 30, 58};
        float kesiciT, dusmeT, elT;
        float yanT; // yanlama istendi ya da sürüyor: Kolay'ın yol yardımlarının kapalı kalacağı süre
        float kayma, derin, kaymaHizi, tepeAci;
        Vector3 gidis;
        /// Elin tekeri döndürme hızı, derece/sn (direksiyonda yaklaşık 1600: ustanın savurduğu hız).
        const float ElHizi = 127;
        /// Yanlamada el: açı farkına, savrulma hızına ve savrulmayı önceden görmeye verdiği karşılık.
        const float ElFark = .5f, ElSonum = .115f, ElOngoru = .12f;
        /// Araba bir yandan ötekine hızla savrulurken el bu kadar daha erken karşılar.
        const float ElOngoruHizli = .12f;
        /// Tam tuşun istediği yanlama açısı. Araba bunun 5-10 derece altında oturur.
        const float YanAci = 43, YanAciKolay = 38;
        /// Hızlı giderken tam tuşun istediği lastik kayması, tutunma tepesine oranı.
        const float HizliPay = .55f;
        const int SUB = 4;
        const float MU = 34;
        float iwF, iwR;
        public void Setup(CarSpec s, CarSave c, Realism r, float axF, float axR, float tyreR, float track)
        {
            rb = GetComponent<Rigidbody>();
            save = c;
            real = r;
            this.axF = axF;
            this.axR = axR;
            this.tyreR = tyreR;
            this.track = track;
            mask = ~((1 << 9) | (1 << 2) | (1 << 8));
            live = Live.From(s, c);
            tepeAci = Mathf.Atan(.172f * live.peak) * Mathf.Rad2Deg;
            float wb = axF - axR;
            rb.mass = live.mass;
            rb.centerOfMass = new Vector3(0, live.cgH, axR + wb * live.frontW);
            rb.inertiaTensor = live.atalet;
            iwF = Agirlik.TekerAtaleti(s, c, true, tyreR);
            iwR = Agirlik.TekerAtaleti(s, c, false, tyreR);
            rb.inertiaTensorRotation = Quaternion.identity;
            rb.linearDamping = 0;
            rb.angularDamping = .02f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.maxAngularVelocity = 12;
            rb.sleepThreshold = 0;
            for (int i = 0; i < 4; i++)
            {
                bool f = i < 2, l = i % 2 == 0;
                var o = W[i];
                W[i] = new Wheel{front = f, left = l, mount = new Vector3((l ? -1 : 1) * track, 0, f ? axF : axR), y = tyreR - (f ? live.hF : live.hR), temp = o?.temp ?? 45, bent = o?.bent ?? 0};
                W[i].ry = W[i].ryPrev = W[i].y;
            }

            engineHp = c.dmg[0] > 0 ? 1 - c.dmg[0] : 1;
            steerBias = c.dmg[1];
            coolHp = 1 - c.dmg[2];
            if (we < 1)
                we = live.idle / 9.55f;
            gear = Mathf.Min(gear, live.gears.Length);
        }

        public float StaticY(Wheel w) => tyreR - (w.front ? live.hF : live.hR);
        public void Teleport(Vector3 p, Quaternion q)
        {
            transform.SetPositionAndRotation(p, q);
            rb.position = p;
            rb.rotation = q;
            rb.linearVelocity = rb.angularVelocity = Vector3.zero;
            lastV = gidis = Vector3.zero;
            kayma = derin = kaymaHizi = steerDeg = yanT = 0;
            foreach (var w in W)
            {
                w.omega = w.sx = w.sy = w.yv = 0;
                w.y = StaticY(w);
                w.ryPrev = w.ry = w.y;
            }

            gear = 1;
            boost = 0;
            we = live.idle / 9.55f;
            engineOn = true;
        }

        float Ratio(int g) => g == 0 ? 0 : (g < 0 ? -live.gears[0] * .96f : live.gears[g - 1]) * live.final;
        public void Shift(int d)
        {
            if (shifting)
                return;
            int g = Mathf.Clamp(gear + d, -1, live.gears.Length);
            if (g == gear)
                return;
            if (d < 0 && g > 0 && Mathf.Abs(W[2].omega + W[3].omega) * .5f * Ratio(g) * 9.55f > live.limiter + 900)
                return;
            nextGear = g;
            shifting = true;
            shiftT = live.shift * (gear == 0 || g == 0 ? .6f : 1);
            onShift?.Invoke(d);
        }

        public void StartEngine()
        {
            if (!engineOn && engineHp > .03f)
            {
                engineOn = true;
                we = live.idle / 9.55f;
            }
        }

        void FixedUpdate() => Step();
        public void Step()
        {
            if (live == null || rb.isKinematic)
                return;
            float dt = Time.fixedDeltaTime;
            var up = transform.up;
            var vel = rb.linearVelocity;
            speed = Vector3.Dot(vel, transform.forward);
            var acc = (vel - lastV) / dt;
            lastV = vel;
            latG = Mathf.Lerp(latG, Vector3.Dot(acc, transform.right) / 9.81f, .06f);
            longG = Mathf.Lerp(longG, Vector3.Dot(acc, transform.forward) / 9.81f, .06f);
            var flat = Vector3.ProjectOnPlane(vel, up);
            driftAngle = flat.magnitude > 3 ? Vector3.SignedAngle(transform.forward, flat, up) : 0;
            if (Mathf.Abs(driftAngle) > 150)
                driftAngle = 0;
            Steering(dt, flat);
            Controls(dt);
            Probe(up);
            float h = dt / SUB;
            Span<float> sF = stackalloc float[4], sFx = stackalloc float[4], sFy = stackalloc float[4], sFz = stackalloc float[4];
            float reactE = 0;
            for (int i = 0; i < 4; i++)
            {
                var w = W[i];
                w.absT = 0;
            }

            for (int k = 0; k < SUB; k++)
            {
                float a = (k + 1f) / SUB;
                Susp(h, a, sF, sFz);
                for (int i = 0; i < 4; i++)
                {
                    Tyre(W[i], h);
                    sFx[i] += W[i].fx;
                    sFy[i] += W[i].fy;
                }

                reactE += Drive(h);
            }

            float inv = 1f / SUB;
            for (int i = 0; i < 4; i++)
            {
                var w = W[i];
                w.ryPrev = w.ry;
                var hub = transform.TransformPoint(w.mount + Vector3.up * w.y);
                rb.AddForceAtPosition(up * (sF[i] * inv), hub);
                if (!w.ground)
                    continue;
                float fz = sFz[i] * inv;
                var push = w.n * fz;
                push -= up * Vector3.Dot(push, up); // bordüre çarpınca geri iten bileşen
                var f = w.fwd * (sFx[i] * inv) + w.right * (sFy[i] * inv) + push;
                rb.AddForceAtPosition(f, w.cp + up * .055f);
            }

            rb.AddRelativeTorque(0, 0, reactE * inv * .2f);
            float v2 = vel.sqrMagnitude;
            rb.AddForce(-vel.normalized * (.5f * 1.22f * live.cda * v2));
            float q = .5f * 1.22f * speed * speed;
            rb.AddForceAtPosition(-up * (q * (live.dfF * 1.5f - .06f)), transform.TransformPoint(0, .4f, axF));
            rb.AddForceAtPosition(-up * (q * (live.dfR * 1.7f - .08f)), transform.TransformPoint(0, .7f, axR));

            engineHeat = Mathf.MoveTowards(engineHeat, 72 + 22 * load * (rpm / live.redline) + (1 - coolHp) * 75 * (.3f + load), dt * 1.6f);
            if (real.mechDamage && engineHeat > 118)
                engineHp = Mathf.Max(.15f, engineHp - dt * .01f);
        }

        public int Grounded
        {
            get
            {
                int n = 0;
                foreach (var w in W)
                    if (w.ground)
                        n++;
                return n;
            }
        }

        /// Direksiyon: önce ön tekerlerin gittiği yön bulunur (o açıda lastik yana kuvvet üretmez), sonra üstüne
        /// lastiğin istenen kayma açısı eklenir. Yön tuşu normal dönüşte en iyi tutunmayı, yanlamada istenen açıyı verir.
        void Steering(float dt, Vector3 flat)
        {
            float max = live.maxSteer, yon = Mathf.Clamp(inSteer, -1, 1);
            float serbest = SerbestAci(max);
            float target;
            if (real.counter)
            {
                float aci = -driftAngle;
                float savrulma = KaymaHizi(dt, flat);
                YanlamaDurumu(dt, aci, flat.magnitude);

                // normal dönüş: tam tuş lastiği tutunma tepesinde tutar, tuş bırakılınca direksiyon düzelir
                float hizli = Mathf.InverseLerp(18, 28, speed);
                // düz giderken direksiyon bırakılıysa arabayı lastik düzeltir; arka patinajdayken el erken karşılar
                float patinaj = Mathf.InverseLerp(.08f, .25f, Mathf.Max(W[2].slip, W[3].slip));
                float birak = Mathf.InverseLerp(Mathf.Lerp(1.5f, .2f, patinaj), Mathf.Lerp(6, 2, patinaj), Mathf.Abs(aci)) * (1 - Mathf.Abs(yon));
                float kaymaPayi = yon * tepeAci * Mathf.Lerp(1, HizliPay, hizli);
                float donus = serbest * Mathf.Clamp01(Mathf.Abs(yon) * 2 + birak) + kaymaPayi - aci * .3f * birak * (1 - patinaj);

                // düz patinajda kuyruk sallamasını savrulma hızına bakarak keser
                donus -= savrulma * .07f * patinaj * (1 - Mathf.Abs(yon));

                // hızlıyken gaz ya da el freni istemedikçe arka kopmaz: burun fazla içeri girince direksiyon biraz açılır
                float fazla = Mathf.Max(0, Mathf.Abs(aci) - 2.5f) * Mathf.Sign(aci);
                donus -= (fazla * 1.5f + savrulma * .1f) * hizli * (1 - inThr) * (1 - inHand);

                // savrulurken direksiyon, araba oraya varmadan karşılamaya başlar
                float ongoru = ElOngoru + ElOngoruHizli * Mathf.InverseLerp(50, 110, Mathf.Abs(savrulma));
                float onde = serbest - savrulma * ongoru;

                // yanlama: tuş istenen açıdır; el freniyle kazanılan fazladan açı yavaşça geri alınır
                float hedef = yon * Mathf.Min((real.level == 0 ? YanAciKolay : YanAci) + derin, max);
                // el yavaş savrulmayı serbest bırakır, hızlısını tam keser
                float sonum = ElSonum * Mathf.Lerp(.4f, 1, Mathf.Abs(savrulma) / 60);
                float fark = (hedef - aci) * ElFark - savrulma * sonum;
                float yanlama = onde + Mathf.Clamp(fark, -tepeAci * 1.3f, tepeAci * 1.1f * Mathf.Abs(yon) + tepeAci * .3f);
                if (yon < 0 || yon == 0 && aci < 0)
                    yanlama = onde + Mathf.Clamp(fark, -tepeAci * 1.1f * Mathf.Abs(yon) - tepeAci * .3f, tepeAci * 1.3f);

                target = Mathf.Lerp(donus, yanlama, kayma);
            }
            else
            {
                // yardımsız: el direksiyonu çevirir, bırakınca kaster tekerleri gidilen yöne döndürür
                float el = yon * Mathf.Lerp(max, max * .62f, Mathf.InverseLerp(8, 45, Mathf.Abs(speed)));
                target = el + serbest * (1 - Mathf.Abs(yon));
            }

            // park hızında yön tuşu doğrudan teker açısıdır; yan dönen arabanın ileri hızı düşük görünür, o yüzden toplam hıza bakılır
            float hizi = speed > 0 ? flat.magnitude : speed;
            target = Mathf.Lerp(yon * max, target, Mathf.InverseLerp(1.5f, 4, hizi));
            target = Mathf.Clamp(target, -max, max);

            // el direksiyonu ElHizi ile çevirir; tekerin kendiliğinden döndüğü yönde eller yalnız bırakır, daha hızlıdır
            bool kendi = Mathf.Abs(serbest) > 3 && (target - steerDeg) * (serbest - steerDeg) > 0;
            float rate = ElHizi * (kendi ? 1.5f : 1) * (1 + .08f * (save?.up[Up.Steer] ?? 0));
            steerDeg = Mathf.MoveTowards(steerDeg, target, rate * dt);
            float wb = wheelbase;
            for (int i = 0; i < 2; i++)
            {
                var w = W[i];
                float d = steerDeg + steerBias;
                if (Mathf.Abs(d) > .5f)
                {
                    float r = wb / Mathf.Tan(d * Mathf.Deg2Rad);
                    float ack = Mathf.Atan(wb / (r + (w.left ? 1 : -1) * track)) * Mathf.Rad2Deg;
                    d = Mathf.Lerp(d, ack, .45f);
                }

                w.steer = d + (w.left ? -1 : 1) * -live.toe * .5f + w.bent;
            }

            W[2].steer = W[2].bent;
            W[3].steer = W[3].bent;
        }

        /// Ön dingilin gerçekten gittiği yön, gövdeye göre derece (sağ artı).
        float SerbestAci(float max)
        {
            var v = rb.GetPointVelocity(transform.TransformPoint(0, .3f, axF));
            float ileri = Vector3.Dot(v, transform.forward), yan = Vector3.Dot(v, transform.right);
            if (ileri < 1)
                return 0;
            return Mathf.Clamp(Mathf.Atan2(yan, ileri) * Mathf.Rad2Deg, -max, max);
        }

        /// Kayma açısının değişme hızı (derece/sn): gövdenin dönüşü eksi gidilen yönün dönüşü.
        float KaymaHizi(float dt, Vector3 flat)
        {
            var yer = Vector3.ProjectOnPlane(flat, Vector3.up);
            float yolDonus = 0;
            if (yer.magnitude > 3 && gidis.magnitude > 3)
                yolDonus = Vector3.SignedAngle(gidis, yer, Vector3.up) / dt;
            gidis = yer;
            float ham = Vector3.Dot(rb.angularVelocity, transform.up) * Mathf.Rad2Deg - yolDonus;
            kaymaHizi = Mathf.Lerp(kaymaHizi, ham, .15f);
            return kaymaHizi;
        }

        /// kayma: 0 normal sürüş, 1 yanlama. Çabuk girer, sağdan sola geçerken kopmasın diye yavaş çıkar.
        void YanlamaDurumu(float dt, float aci, float hizi)
        {
            float olmali = speed > 0 && hizi > 3 ? Mathf.InverseLerp(8, 14, Mathf.Abs(aci)) : 0;
            kayma = Mathf.MoveTowards(kayma, olmali, dt * (olmali > kayma ? 10 : 2));
            // el freni ya da başlamış yanlama: Kolay'ın yol yardımları (çekiş denetimi, fazladan tutunma) bir süre bırakır
            yanT = Mathf.Max(yanT - dt, inHand > .5f ? 2 : kayma > .5f ? 1 : 0);
            bool elFreni = inHand > .5f && kayma > .5f;
            derin = Mathf.MoveTowards(derin, elFreni ? 25 : 0, dt * (elFreni ? 50 : 12));
        }

        /// Düzeyin lastik payı. Kolay'ın fazladan tutunması yol içindir: yanlama istenince biter, yoksa güçsüz arabayı geri toplar.
        float Tutunma => Mathf.Lerp(real.grip, 1, yanT / .5f);

        /// Yalnız Kolay: açı büyürken ya da hızla açılırken gazın bir kısmı kesilir, araba kendi etrafında dönmez.
        float KolayGaz()
        {
            float aci = -driftAngle;
            if (Mathf.Abs(aci) < 15 || gear < 1)
                return 1;
            float acilma = kaymaHizi * Mathf.Sign(aci); // eksi: araba zaten toparlanıyor, gaz geri verilir
            float asiri = Mathf.Abs(aci) - 36 - derin + acilma * .15f;
            return Mathf.Clamp(1 - asiri * .05f, .25f, 1);
        }

        /// Gaz kökteyken çeyrek saniye içinde bırakılırsa (ya da vites atarken kesilirse) boşaltma valfi açılır, egzoz geri teper.
        void GazKesildi(float dt, float want)
        {
            gazT = thr > .55f ? .25f : gazT - dt;
            if (gazT <= 0 || thr >= .35f || want >= .35f)
                return;
            gazT = 0;
            if (boost > .22f)
            {
                blowOff = true;
                onBlowOff?.Invoke();
                boost *= .6f;
            }

            if (rpm > live.redline * .62f && live.exhaust > 0)
                onBackfire?.Invoke();
        }

        void Controls(float dt)
        {
            float want = engineOn ? inThr : 0;
            float brk = inBrk;
            if (real.autoGear)
            { // geri vites: dururken fren tuşu
                if (gear >= 0 && speed < .8f && inBrk > .3f && inThr < .1f)
                {
                    autoT += dt;
                    if (autoT > .18f && !shifting)
                    {
                        nextGear = -1;
                        shifting = true;
                        shiftT = .15f;
                        autoT = 0;
                    }
                }
                else if (gear == -1 && speed > -.8f && inThr > .3f && inBrk < .1f)
                {
                    autoT += dt;
                    if (autoT > .1f && !shifting)
                    {
                        nextGear = 1;
                        shifting = true;
                        shiftT = .15f;
                        autoT = 0;
                    }
                }
                else
                    autoT = 0;
                if (gear == -1 && !shifting)
                {
                    want = engineOn ? inBrk : 0;
                    brk = inThr;
                }
            }

            brakeIn = brk;
            if (shifting)
            {
                shiftT -= dt;
                if (nextGear < gear && nextGear > 0)
                    want = Mathf.Max(want * .3f, .55f);
                else
                    want = 0;
                if (shiftT <= 0)
                {
                    gear = nextGear;
                    shifting = false;
                    holdUp = .35f;
                }
            }

            if (real.level == 0)
                want *= KolayGaz();
            thr = Mathf.MoveTowards(thr, want, dt * 14);
            GazKesildi(dt, want);
            tcsOn = false;
            if (real.tcs && gear > 0)
            {
                float sl = Mathf.Max(W[2].slip, W[3].slip);
                if (sl > .16f && Mathf.Abs(driftAngle) < 12 && yanT <= 0)
                {
                    tcsOn = true;
                    thr *= Mathf.Clamp(1 - (sl - .16f) * 2.4f, .25f, 1);
                }
            }

            holdUp -= dt;
            kesiciT = Mathf.Max(0, kesiciT + (limiterCut || rpm > live.redline * .985f ? dt : -dt * .5f));
            if (real.autoGear && !shifting && gear > 0 && holdUp < 0)
                OtomatikVites();

            // turbo: egzoz akışı türbini döndürür
            float flow = Mathf.Clamp01(rpm / live.redline) * thr;
            float tgt = live.turbo ? live.boostMax * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(live.spoolRpm * .55f, live.spoolRpm * 1.12f, rpm)) * Mathf.Clamp01(thr * 1.25f - .1f) : 0;
            float tau = live.lag * (tgt > boost ? Mathf.Lerp(1.6f, .55f, flow) : .35f);
            boost += (tgt - boost) * (1 - Mathf.Exp(-dt / Mathf.Max(.02f, tau)));
        }

        /// Tutunurken vitesi yer hızı seçer. Kayarken vites tutulur: kesicide kalırsa bir üste geçer,
        /// teker devri iyice düşerse bir alta iner, 15 km/sa üstünde bire düşmez.
        void OtomatikVites()
        {
            float birim = 9.55f / tyreR;
            float yer = Vector3.ProjectOnPlane(rb.linearVelocity, Vector3.up).magnitude * birim;
            float ileri = Mathf.Abs(speed) * birim;
            float teker = Mathf.Abs(W[2].omega + W[3].omega) * .5f * 9.55f;
            bool yan = Mathf.Abs(driftAngle) > 14;
            elT = inHand > .5f ? .8f : elT - Time.fixedDeltaTime; // el freninden sonra gazla yanlamaya girilecek, vites kalsın
            bool kayiyor = yan || elT > 0 || Mathf.Max(W[2].slip, W[3].slip) > .25f;

            if (gear < live.gears.Length && inHand < .5f)
            {
                float tamGaz = live.VitesDevri(gear);
                float yukari = Mathf.Lerp(live.redline * .42f, tamGaz, Mathf.Clamp01(inThr * 1.1f));
                bool sirasi = !kayiyor && ileri * Ratio(gear) > yukari;
                float enAz = gear == 1 ? .20f : .30f; // üst viteste motor boğulacaksa kesicide bekler
                // düz kalkışta patinaj birinci viteste biter: erken yükseltmek arabayı yavaşlatır
                bool doydu = yan || ileri * Ratio(gear) > tamGaz * .95f || kesiciT > 1;
                bool kesicide = doydu && kesiciT > .12f && yer * Ratio(gear + 1) > live.redline * enAz;
                if (sirasi || kesicide)
                {
                    Shift(1);
                    dusmeT = kesicide ? 1.2f : 0;
                    kesiciT = 0;
                    return;
                }
            }

            dusmeT -= Time.fixedDeltaTime;
            if (gear < 2 || dusmeT > 0)
                return;
            if (kayiyor)
            {
                bool izin = gear > 2 || yer < 15 / 3.6f * birim;
                if (izin && teker * Ratio(gear - 1) < live.redline * .62f)
                    Shift(-1);
            }
            else
            {
                // alt vitesin devri, o vitesten çıkılan devrin epey altında kalmalı ki vites gidip gelmesin
                float asagi = Mathf.Lerp(live.redline * .26f, live.VitesDevri(gear - 1) * .78f, inThr * inThr);
                if (ileri * Ratio(gear - 1) < asagi)
                    Shift(-1);
            }
        }

        float brakeIn;
        void Probe(Vector3 up)
        { // her teker için çember boyunca 5 ışın: bordür ve kasis yuvarlak tekere göre hissedilir
            for (int i = 0; i < 4; i++)
            {
                var w = W[i];
                float cam = (w.front ? live.camF : live.camR);
                var q = transform.rotation * Quaternion.Euler(0, w.steer, 0);
                Vector3 f = q * Vector3.forward, r = q * Vector3.right;
                var top = transform.TransformPoint(w.mount + Vector3.up * (tyreR + .32f));
                float topY = tyreR + .32f, best = -1;
                Vector3 bp = default, bn = up;
                Collider bc = null;
                foreach (var ang in Ang)
                {
                    float s = Mathf.Sin(ang * Mathf.Deg2Rad) * tyreR, c = Mathf.Cos(ang * Mathf.Deg2Rad) * tyreR;
                    if (!Physics.Raycast(top + f * s, -up, out var h, topY + tyreR + .15f, mask, QueryTriggerInteraction.Ignore))
                        continue;
                    if (h.normal.y < .2f)
                        continue;
                    float need = topY - h.distance + c;
                    if (need > best)
                    {
                        best = need;
                        bp = h.point;
                        bc = h.collider;
                        bn = ang == 0 ? h.normal : (transform.TransformPoint(w.mount + Vector3.up * need) - h.point).normalized;
                        if (ang != 0 && Vector3.Dot(bn, h.normal) > .995f)
                            bn = h.normal;
                    }
                }

                float hubMin = StaticY(w) - .11f;
                w.ground = best > hubMin - .01f;
                w.ry = w.ground ? Mathf.Min(best, tyreR + .30f) : hubMin - .05f;
                if (w.ry - w.ryPrev > .12f)
                    w.ryPrev = w.ry - .12f;
                if (w.ryPrev - w.ry > .05f)
                    w.ryPrev = w.ry + .05f;
                if (w.ground)
                {
                    w.cp = bp;
                    w.n = bn;
                    var gn = Vector3.Dot(bn, up) > .93f ? bn : up;
                    w.fwd = Vector3.ProjectOnPlane(f, gn).normalized;
                    w.right = Vector3.Cross(gn, w.fwd);
                    var v = rb.GetPointVelocity(bp);
                    w.vx = Vector3.Dot(v, w.fwd);
                    w.vy = Vector3.Dot(v, w.right);
                    Surf(w, bc);
                    float roll = -Vector3.Dot(transform.right, gn) * Mathf.Rad2Deg;
                    w.camber = (w.left ? -1 : 1) * cam + roll + (w.left ? -1 : 1) * (w.y - StaticY(w)) * -18;
                }
                else
                {
                    w.fz = w.fx = w.fy = 0;
                }
            }
        }

        static void Surf(Wheel w, Collider c)
        {
            var n = c ? c.name : "";
            if (n == w.surf)
                return;
            w.surf = n;
            (w.muSurf, w.rough) = n switch
            {
                "zemin_yol" or "zemin_kasis" => (1f, 0f),
                "zemin_kaldirim" => (.90f, .35f),
                "zemin_arsa" => (.72f, .6f),
                "zemin_park" => (.52f, 1f),
                _ => (.95f, .1f)};
        }

        void Susp(float h, float a, Span<float> sF, Span<float> sFz)
        {
            float arbF = live.arbF * (W[0].y - W[1].y), arbR = live.arbR * (W[2].y - W[3].y);
            for (int i = 0; i < 4; i++)
            {
                var w = W[i];
                bool f = w.front;
                float k = f ? live.kF : live.kR, ys = StaticY(w), ax = f ? live.yukF : live.yukR;
                float spring = Mathf.Max(0, ax + k * (w.y - ys));
                float stop = tyreR + .072f;
                if (w.y > stop)
                    spring += (w.y - stop) * 190000;
                float lo = ys - .10f;
                if (w.y < lo)
                    spring -= (lo - w.y) * 90000;
                float c = w.yv > 0 ? (f ? live.bumpF : live.bumpR) : (f ? live.rebF : live.rebR);
                float av = Mathf.Abs(w.yv);
                if (av > .22f)
                    c *= (.22f + (av - .22f) * .42f) / av;
                float arb = (f ? arbF : arbR) * (w.left ? 1 : -1);
                float fs = spring + c * w.yv + arb;
                if (!w.ground && fs < -800)
                    fs = -800;
                float ry = Mathf.Lerp(w.ryPrev, w.ry, a), pen = ry - w.y, ft = 0;
                if (w.ground && pen > 0)
                {
                    float ryv = (w.ry - w.ryPrev) / Time.fixedDeltaTime;
                    ft = Mathf.Max(0, 185000 * (f ? live.pF : live.pR) / 2.2f * pen + 900 * (ryv - w.yv));
                    ft = Mathf.Min(ft, 42000);
                }

                w.yv += (ft - fs) / MU * h;
                w.yv = Mathf.Clamp(w.yv, -6, 6);
                w.y += w.yv * h;
                if (w.y > tyreR + .16f)
                {
                    w.y = tyreR + .16f;
                    if (w.yv > 0)
                        w.yv = 0;
                }

                w.fz = ft;
                sF[i] += fs;
                sFz[i] += ft;
            }
        }

        const float C = 1.42f, BS = 1.993f;
        void Tyre(Wheel w, float h)
        {
            if (!w.ground || w.fz < 1)
            {
                w.fx = w.fy = 0;
                w.sx *= .9f;
                w.sy *= .9f;
                w.slip = 0;
                w.spin = w.omega * tyreR - w.vx;
                w.slipPower = 0;
                return;
            }

            float avx = Mathf.Abs(w.vx), vs = w.omega * tyreR - w.vx;
            w.sy = (w.sy - h * w.vy / .34f) / (1 + h * avx / .34f);
            w.sx = (w.sx + h * vs / .22f) / (1 + h * avx / .22f);
            w.sx = Mathf.Clamp(w.sx, -6, 6);
            w.sy = Mathf.Clamp(w.sy, -5, 5);
            // lastik fabrika yüküne göre seçilmiştir: hafif araba ve geniş lastik biraz daha iyi tutunur
            float en = (w.front ? live.tyreWF : live.tyreWR) / live.s.tyreW, fz0 = (live.yukF + live.yukR) * .5f * en, ld = w.fz / fz0;
            float mu = (w.front ? live.muF : live.muR) * Tutunma * w.muSurf * Mathf.Clamp(1.07f - .085f * ld, .72f, 1.08f);
            if (real.tyreHeat)
                mu *= w.temp < 80 ? Mathf.Lerp(.90f, 1.02f, w.temp / 80) : Mathf.Lerp(1.02f, .80f, (w.temp - 95) / 90);
            float cb = w.camber * (w.left ? -1 : 1), camLoss = 1 - .0024f * Mathf.Pow(cb + 1.2f, 2);
            float kp = .115f * live.peak, ap = (.150f + .018f * ld) * live.peak;
            float nx = w.sx / kp, ny = w.sy / ap, s = Mathf.Sqrt(nx * nx + ny * ny);
            if (s < 1e-5f)
            {
                w.fx = w.fy = 0;
            }
            else
            {
                float m = Mathf.Sin(C * Mathf.Atan(BS * s));
                float t = Mathf.SmoothStep(0, 1, (s - 1) / 3.5f);
                float ex = nx / s, ey = ny / s, l2 = Mathf.Sqrt(w.sx * w.sx + w.sy * w.sy);
                ex = Mathf.Lerp(ex, w.sx / l2, t);
                ey = Mathf.Lerp(ey, w.sy / l2, t);
                float g = mu * w.fz * m;
                w.fx = g * ex * 1.04f;
                w.fy = g * ey * Mathf.Max(.6f, camLoss) + w.fz * w.camber * .0085f;
            }

            if (avx < 3)
            {
                float d = (1 - avx / 3) * live.mass * .9f;
                w.fy -= Mathf.Clamp(w.vy * d, -mu * w.fz * .5f, mu * w.fz * .5f);
            }

            w.slip = Mathf.Abs(vs) / Mathf.Max(3, avx);
            w.spin = vs;
            float sp = Mathf.Sqrt(vs * vs + w.vy * w.vy);
            w.slipPower = Mathf.Sqrt(w.fx * w.fx + w.fy * w.fy) * sp;
            w.temp += h * (w.slipPower * .00042f - (w.temp - 28) * .018f - (w.temp - 28) * avx * .0009f + w.fz * avx * .0000022f);
        }

        float Drive(float h)
        {
            // motor torku
            float r = rpm;
            if (r > live.limiter)
                limT = .055f;
            limT -= h;
            limiterCut = limT > 0;
            float t = 0;
            bool fire = engineOn && !limiterCut;
            float idleT = 0;
            if (engineOn && r < live.idle * 1.08f)
                idleT = Mathf.Clamp((live.idle - r) * .9f, 0, 75);
            float fric = (9 + r * .0036f + r * r * 2.6e-7f) * (live.s.inertia / .15f) * (r > 40 ? 1 : 0);
            if (fire)
                t = live.Torque(r) * engineHp * thr * (1 + boost * .80f) + fric * thr;
            t += idleT - fric * (1.6f - .6f * thr);
            load = engineOn ? Mathf.Clamp01(thr * (limiterCut ? .2f : 1)) : 0;
            float ratio = shifting ? 0 : Ratio(gear), wd = (W[2].omega + W[3].omega) * .5f, wg = wd * ratio;
            float cl = 1;
            if (real.autoClutch)
            {
                if (ratio != 0)
                {
                    float lo = live.idle * .95f, hi = live.idle * 1.05f + 1500 + thr * 900;
                    float gr = Mathf.Abs(wg) * 9.55f;
                    cl = gr > hi * .72f ? 1 : Mathf.Clamp01(Mathf.InverseLerp(lo, hi, r));
                    if (thr < .04f && gr < live.idle * .9f)
                        cl = 0;
                }

                if (inClutch > .1f)
                    cl *= 1 - inClutch;
                if (inHand > .5f && thr < .1f && Mathf.Abs(speed) < 12)
                    cl = 0;
            }
            else
                cl = 1 - inClutch;
            if (ratio == 0)
                cl = 0;
            clutchE = cl;
            float tc = 0;
            if (cl > 0)
            {
                float id = 2 * iwR / (ratio * ratio), slip = we - wg;
                float sync = slip / h * (live.inertia * id / (live.inertia + id));
                tc = Mathf.Clamp(sync * .9f, -live.clutch * cl, live.clutch * cl);
            }

            we += (t - tc) / live.inertia * h;
            if (we < 0)
                we = 0;
            if (engineOn && real.stall && r < live.idle * .38f)
            {
                engineOn = false;
                onStall?.Invoke();
            }

            if (engineOn && !real.stall && we < live.idle * .6f / 9.55f)
                we = live.idle * .6f / 9.55f;
            float axle = tc * ratio * .92f; // diferansiyel
            float dif = W[2].omega - W[3].omega, need = dif * iwR * .5f / h, cap = live.preload + Mathf.Abs(axle) * (tc >= 0 ? live.lockA : live.lockD) * .9f;
            if (Mathf.Max(live.lockA, .001f) > .985f && live.preload > 1000)
                cap = 1e6f;
            float lk = Mathf.Clamp(need, -cap, cap);
            float dT0 = axle * .5f - lk, dT1 = axle * .5f + lk;
            absOn = false;
            for (int i = 0; i < 4; i++)
            {
                var w = W[i];
                float dr = i == 2 ? dT0 : i == 3 ? dT1 : 0;
                float b = brakeIn * (w.front ? live.brakeF : live.brakeR) * .5f;
                if (real.abs)
                { // ABS basıncı lastiğin o andaki yükünün taşıyabildiğinin hemen üstünde tutar: güçlü fren fazladan kilitlemez
                    float tutar = w.fz * tyreR * (w.front ? live.muF : live.muR) * Tutunma * w.muSurf;
                    b = Mathf.Min(b, tutar * 1.05f);
                }

                if (real.abs && brakeIn > .05f && Mathf.Abs(w.vx) > 2.5f)
                {
                    if (w.sx * Mathf.Sign(w.vx) < -.13f)
                        w.absT = Mathf.Min(1, w.absT + h * 60);
                    else
                        w.absT = Mathf.Max(0, w.absT - h * 25);
                    b *= 1 - w.absT * .85f;
                    if (w.absT > .2f)
                        absOn = true;
                }

                if (!w.front)
                    b += inHand * live.handbrake;
                float rr = w.fz * tyreR * (.013f + .05f * w.rough) + 1.5f;
                b += rr;
                float iw = w.front ? iwF : iwR;
                w.omega += (dr - w.fx * tyreR) / iw * h;
                float bd = b / iw * h;
                w.locked = Mathf.Abs(w.omega) <= bd;
                w.omega = w.locked ? 0 : w.omega - Mathf.Sign(w.omega) * bd;
            }

            return tc;
        }
    }
}
