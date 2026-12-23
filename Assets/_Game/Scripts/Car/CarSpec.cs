using System; using System.Collections.Generic; using UnityEngine;
namespace Yanlama {
    /// Fabrika çıkışı araç verileri (SI birimleri, tork Nm).
    public class CarSpec {
        public string id, title, desc; public int price; public float mass, frontW, cgH, idle, redline, inertia, natBoost, finalD, shift, cda, maxSteer, brake, springF, springR, tyreMu, spool; public float[] rpm, tq, gears; public bool turbo; public float tyreW, rimR, baseLock;
        public static readonly CarSpec[] All = {
            new() { id = "atmaca", title = "Atmaca 1.6", desc = "80'lerin köşeli sedanı. Hafif, arkadan itiş, modifiyenin alfabesi.", price = 0, mass = 1035, frontW = .54f, cgH = .53f, idle = 850, redline = 6200, inertia = .13f, finalD = 4.10f, shift = .34f, cda = .78f, maxSteer = 36, brake = 1500, springF = 21000, springR = 19000, tyreMu = .90f, spool = 2700, tyreW = .175f, rimR = .165f, baseLock = .04f,
                rpm = new float[] { 500, 1000, 2000, 3000, 3600, 4500, 5500, 6200, 7000, 8000 }, tq = new float[] { 60, 88, 114, 127, 131, 127, 114, 98, 74, 30 }, gears = new[] { 3.67f, 2.10f, 1.36f, 1.00f, .86f } },
            new() { id = "poyraz", title = "Poyraz 200T", desc = "90'ların turbo kupesi. Hafif burun, kilitli diferansiyel, tam drift arabası.", price = 42000, mass = 1255, frontW = .53f, cgH = .48f, idle = 900, redline = 7400, inertia = .15f, natBoost = .70f, turbo = true, finalD = 4.08f, shift = .27f, cda = .66f, maxSteer = 40, brake = 2300, springF = 27000, springR = 25000, tyreMu = .98f, spool = 3000, tyreW = .215f, rimR = .205f, baseLock = .32f,
                rpm = new float[] { 500, 1000, 2000, 3000, 4000, 5000, 6000, 7000, 7600, 8600 }, tq = new float[] { 80, 118, 146, 164, 176, 180, 174, 156, 136, 60 }, gears = new[] { 3.32f, 1.90f, 1.31f, 1.00f, .76f } },
            new() { id = "lodos", title = "Lodos 2.8i", desc = "Uzun burunlu altı silindirli sedan. Ağır ama torku her devirde hazır.", price = 78000, mass = 1435, frontW = .51f, cgH = .52f, idle = 750, redline = 6500, inertia = .21f, finalD = 3.38f, shift = .30f, cda = .68f, maxSteer = 41, brake = 2700, springF = 29000, springR = 28000, tyreMu = .98f, spool = 2900, tyreW = .225f, rimR = .215f, baseLock = .20f,
                rpm = new float[] { 500, 1000, 2000, 3000, 3950, 5000, 6000, 6500, 7200, 8000 }, tq = new float[] { 130, 185, 232, 262, 280, 268, 240, 212, 160, 60 }, gears = new[] { 4.21f, 2.49f, 1.66f, 1.24f, 1.00f } } };
        public static CarSpec Get(string id) { foreach (var c in All) if (c.id == id) return c; return All[0]; }
    }
    /// Satın alınan parçalar. Her biri 0-3 kademe.
    public static class Up {
        public const int Engine = 0, Turbo = 1, Exhaust = 2, Gearbox = 3, Diff = 4, Susp = 5, Brakes = 6, Tyres = 7, Weight = 8, Steer = 9, N = 10;
        public class Def { public string title, info; public string[] lv; public int[] cost; }
        public static readonly Def[] Defs = {
            new() { title = "Motor", info = "Tork ve devir sınırı artar.", lv = new[] { "Fabrika", "Sokak: eksantrik, emme", "Spor: dövme piston", "Yarış: tam yapım motor" }, cost = new[] { 0, 3500, 9500, 22000 } },
            new() { title = "Turbo", info = "Basınç gücü katlar. Büyük salyangoz geç dolar, sert vurur.", lv = new[] { "Fabrika", "Küçük turbo: 0,8 bar", "Orta turbo: 1,3 bar", "Büyük turbo: 1,9 bar" }, cost = new[] { 0, 5000, 12500, 26000 } },
            new() { title = "Egzoz", info = "Ses açılır, turbo erken dolar, geri tepme alevi gelir.", lv = new[] { "Fabrika", "Spor susturucu", "Düz boru", "Titanyum hat" }, cost = new[] { 0, 1200, 3200, 8000 } },
            new() { title = "Şanzıman", info = "Vites geçişi hızlanır, dişli oranları ayarlanır.", lv = new[] { "Fabrika", "Kısa kollu", "Sıkı oranlı", "Dog box, sıralı" }, cost = new[] { 0, 1800, 6000, 15000 } },
            new() { title = "Diferansiyel", info = "Kilitli diferansiyel iki arka tekeri birlikte döndürür: yanlamanın anahtarı.", lv = new[] { "Fabrika", "1,5 yollu kilit", "2 yollu kilit", "Ayarlı yarış kiliti" }, cost = new[] { 0, 2200, 5500, 11000 } },
            new() { title = "Süspansiyon", info = "Yükseklik, sertlik, kamber ayarı açılır.", lv = new[] { "Fabrika", "Spor yay", "Ayarlı coilover", "Yarış coilover" }, cost = new[] { 0, 1500, 5200, 12000 } },
            new() { title = "Fren", info = "Daha kısa duruş, ısınmaya dayanıklı disk.", lv = new[] { "Fabrika", "Delikli disk", "Dört pistonlu", "Altı pistonlu" }, cost = new[] { 0, 1300, 4200, 10000 } },
            new() { title = "Lastik", info = "Tutunma ve genişlik artar.", lv = new[] { "Sokak", "Spor", "Yarı slik", "Slik" }, cost = new[] { 0, 1400, 3800, 8500 } },
            new() { title = "Hafifletme", info = "Koltuk, halı, cam: her kilo hız demek.", lv = new[] { "Fabrika", "Arka koltuk söküldü", "Polikarbon cam", "Karbon parçalar" }, cost = new[] { 0, 1600, 5000, 14000 } },
            new() { title = "Direksiyon", info = "Açı kiti: teker daha çok döner, derin açıda bile toparlarsın.", lv = new[] { "Fabrika", "Hızlı kutu", "Açı kiti", "Tam açı kiti" }, cost = new[] { 0, 1000, 3000, 7500 } } };
    }
    /// Kaydırıcıyla değişen ayarlar.
    public static class Tn {
        public const int HF = 0, HR = 1, SF = 2, SR = 3, Bump = 4, Reb = 5, AF = 6, AR = 7, CF = 8, CR = 9, Toe = 10, PF = 11, PR = 12, Boost = 13, Final = 14, Close = 15, LockA = 16, LockD = 17, Bias = 18, BForce = 19, Lock = 20, N = 21;
        public class Def { public string title, unit, info, group; public float min, max, def, scale = 1; public int dec, up = -1, lv; }
        public static readonly Def[] Defs = {
            new() { group = "Süspansiyon", title = "Ön yükseklik", unit = "cm", min = -.075f, max = .035f, def = 0, scale = 100, dec = 1, up = Up.Susp, lv = 1, info = "Alçak araba az yatar ama kasiste karnını vurur." },
            new() { group = "Süspansiyon", title = "Arka yükseklik", unit = "cm", min = -.075f, max = .035f, def = 0, scale = 100, dec = 1, up = Up.Susp, lv = 1, info = "Arka yüksekse ağırlık öne biner, kıç kolay kayar." },
            new() { group = "Süspansiyon", title = "Ön yay sertliği", unit = "%", min = .6f, max = 3.2f, def = 1, scale = 100, up = Up.Susp, lv = 1, info = "Sert ön: daha geç dönüş, daha az yatma." },
            new() { group = "Süspansiyon", title = "Arka yay sertliği", unit = "%", min = .6f, max = 3.2f, def = 1, scale = 100, up = Up.Susp, lv = 1, info = "Sert arka: kıç daha çabuk kopar." },
            new() { group = "Süspansiyon", title = "Amortisör basma", unit = "%", min = .4f, max = 2.5f, def = 1, scale = 100, up = Up.Susp, lv = 2, info = "Kasise vururken direnç." },
            new() { group = "Süspansiyon", title = "Amortisör açma", unit = "%", min = .4f, max = 2.5f, def = 1, scale = 100, up = Up.Susp, lv = 2, info = "Düşükse araba kasisten sonra sallanmaya devam eder." },
            new() { group = "Süspansiyon", title = "Ön viraj demiri", unit = "%", min = 0, max = 3, def = 1, scale = 100, up = Up.Susp, lv = 2, info = "Sert ön demir önden kaymayı artırır." },
            new() { group = "Süspansiyon", title = "Arka viraj demiri", unit = "%", min = 0, max = 3, def = 1, scale = 100, up = Up.Susp, lv = 2, info = "Sert arka demir arkadan kaymayı artırır." },
            new() { group = "Teker açıları", title = "Ön kamber", unit = "°", min = -8, max = 1, def = -.8f, dec = 1, up = Up.Susp, lv = 2, info = "Eksi açı virajda dış lastiği yere tam bastırır." },
            new() { group = "Teker açıları", title = "Arka kamber", unit = "°", min = -8, max = 1, def = -.6f, dec = 1, up = Up.Susp, lv = 2, info = "Çok eksi: güzel durur, çekiş azalır." },
            new() { group = "Teker açıları", title = "Ön toe", unit = "°", min = -1.5f, max = 1.5f, def = 0, dec = 2, up = Up.Susp, lv = 2, info = "Eksi (dışa açık): dönüşe daha çabuk girer." },
            new() { group = "Lastik", title = "Ön basınç", unit = "bar", min = 1.4f, max = 3.2f, def = 2.2f, dec = 2, info = "2,2 bar civarı en iyi tutunma." },
            new() { group = "Lastik", title = "Arka basınç", unit = "bar", min = 1.4f, max = 3.6f, def = 2.2f, dec = 2, info = "Yüksek basınç arka tutunmayı azaltır, yanlamayı kolaylaştırır." },
            new() { group = "Turbo ve aktarma", title = "Turbo basıncı", unit = "bar", min = .2f, max = 1, def = .8f, scale = 1, dec = 2, up = Up.Turbo, lv = -1, info = "Yüksek basınç daha çok güç; sınıra yakın motor ısınır." },
            new() { group = "Turbo ve aktarma", title = "Son dişli oranı", unit = "", min = 2.6f, max = 5.6f, def = 4, dec = 2, up = Up.Gearbox, lv = 2, info = "Yüksek oran: sert kalkış, düşük son hız." },
            new() { group = "Turbo ve aktarma", title = "Vites sıklığı", unit = "%", min = 0, max = 1, def = 0, scale = 100, up = Up.Gearbox, lv = 2, info = "Oranlar birbirine yaklaşır, devir düşmez." },
            new() { group = "Turbo ve aktarma", title = "Gazda kilit", unit = "%", min = 0, max = 1, def = .3f, scale = 100, up = Up.Diff, lv = 1, info = "Yüksek: gaza basınca iki teker birden yakar." },
            new() { group = "Turbo ve aktarma", title = "Gaz kesince kilit", unit = "%", min = 0, max = 1, def = .1f, scale = 100, up = Up.Diff, lv = 2, info = "Yüksek: gaz kesince araba dengede kalır." },
            new() { group = "Fren ve direksiyon", title = "Fren dengesi (ön)", unit = "%", min = .4f, max = .8f, def = .64f, scale = 100, up = Up.Brakes, lv = 1, info = "Arkaya kaydırırsan frende kıç açılır." },
            new() { group = "Fren ve direksiyon", title = "Fren gücü", unit = "%", min = .5f, max = 1.5f, def = 1, scale = 100, up = Up.Brakes, lv = 1, info = "Fazlası tekeri kilitler." },
            new() { group = "Fren ve direksiyon", title = "Direksiyon açısı", unit = "%", min = .6f, max = 1, def = 1, scale = 100, info = "En büyük teker açısı." } };
    }
    [Serializable] public class CarSave {
        public string id; public bool owned; public int[] up = new int[Up.N]; public float[] tune; public float odo; public int bestDrift;
        public Color paint = new(.66f, .06f, .08f); public int finish; public int rim; public float rimR; public Color rimCol = new(.77f, .78f, .80f); public float tint = .25f; public int neon; public bool lip, skirt, diffuser, flares, vents, strip; public int rear; public int seat, wheel; public bool cage, gauge; public float[] dmg = new float[4]; public System.Collections.Generic.List<Hit> hits = new(); // dmg: motor, ön düzen, soğutma, kaporta
        public static CarSave New(CarSpec s) { var c = new CarSave { id = s.id, owned = s.price == 0, rimR = s.rimR, tune = new float[Tn.N] }; for (int i = 0; i < Tn.N; i++) c.tune[i] = Tn.Defs[i].def; c.tune[Tn.Final] = s.finalD; c.tune[Tn.LockA] = s.baseLock; c.tune[Tn.LockD] = s.baseLock * .5f; c.paint = s.id == "poyraz" ? new Color(.86f, .87f, .89f) : s.id == "lodos" ? new Color(.05f, .06f, .09f) : new Color(.78f, .76f, .70f); return c; }
        public bool Unlocked(int t) { var d = Tn.Defs[t]; if (d.up < 0) return true; if (t == Tn.Boost) return HasTurbo; return up[d.up] >= d.lv; }
        public bool HasTurbo => CarSpec.Get(id).turbo || up[Up.Turbo] > 0;
        public float MaxBoost => Mathf.Max(CarSpec.Get(id).natBoost * 1.25f, new[] { 0, .8f, 1.3f, 1.9f }[up[Up.Turbo]]);
    }
    /// Araç + parça + ayar = fizik motorunun kullandığı canlı değerler.
    public class Live {
        public CarSpec s; public float mass, frontW, cgH, redline, limiter, idle, inertia, tqMul, boostMax, spoolRpm, lag, shift, final, lockA, lockD, preload, brakeF, brakeR, handbrake, maxSteer, muF, muR, tyreWF, tyreWR, dfF, dfR, cda, clutch, arbF, arbR, camF, camR, toe, pF, pR, hF, hR; public float[] gears; public float kF, kR, bumpF, bumpR, rebF, rebR, peak; public bool turbo; public int exhaust;
        public static Live From(CarSpec s, CarSave c) {
            var l = new Live { s = s }; int U(int i) => c.up[i]; float T(int i) => c.Unlocked(i) ? c.tune[i] : i == Tn.Final ? s.finalD : i == Tn.LockA ? s.baseLock : i == Tn.LockD ? s.baseLock * .5f : Tn.Defs[i].def;
            l.mass = s.mass * new[] { 1, .955f, .915f, .86f }[U(Up.Weight)] + (c.cage ? 28 : 0) + (U(Up.Turbo) > 0 && !s.turbo ? 18 : 0); l.frontW = s.frontW; l.cgH = s.cgH + (T(Tn.HF) + T(Tn.HR)) * .5f; l.idle = s.idle; l.redline = s.redline + new[] { 0, 250, 600, 1100 }[U(Up.Engine)]; l.limiter = l.redline + 150; l.inertia = s.inertia * new[] { 1, .95f, .86f, .74f }[U(Up.Engine)];
            l.tqMul = new[] { 1, 1.08f, 1.18f, 1.30f }[U(Up.Engine)] * new[] { 1, 1.015f, 1.03f, 1.05f }[U(Up.Exhaust)]; l.turbo = c.HasTurbo; l.boostMax = l.turbo ? Mathf.Lerp(.2f, c.MaxBoost, Mathf.InverseLerp(.2f, 1, c.tune[Tn.Boost])) : 0; int tl = U(Up.Turbo); l.spoolRpm = (tl > 0 ? new[] { 0, 2500, 3400, 4500 }[tl] : s.spool) - U(Up.Exhaust) * 130; l.lag = tl > 0 ? new[] { 0, .32f, .55f, .85f }[tl] : .45f; l.exhaust = U(Up.Exhaust);
            l.shift = s.shift * new[] { 1, .74f, .55f, .22f }[U(Up.Gearbox)]; l.final = T(Tn.Final); float cl = T(Tn.Close); l.gears = (float[])s.gears.Clone(); int n = l.gears.Length; for (int i = 0; i < n - 1; i++) { float top = l.gears[n - 1]; l.gears[i] = Mathf.Lerp(l.gears[i], top * Mathf.Pow(l.gears[0] * .80f / top, (n - 1f - i) / (n - 1f)), cl); }
            l.lockA = T(Tn.LockA); l.lockD = T(Tn.LockD); l.preload = U(Up.Diff) > 0 ? 70 + 40 * U(Up.Diff) : s.baseLock * 90; if (l.lockA > .985f) l.preload = 5000;
            float bf = s.brake * new[] { 1, 1.18f, 1.42f, 1.7f }[U(Up.Brakes)] * T(Tn.BForce), bi = T(Tn.Bias); l.brakeF = bf * bi * 2; l.brakeR = bf * (1 - bi) * 2; l.handbrake = 1900; l.maxSteer = s.maxSteer * new[] { 1, 1.06f, 1.28f, 1.50f }[U(Up.Steer)] * T(Tn.Lock);
            float mu = s.tyreMu * new[] { 1, 1.09f, 1.19f, 1.30f }[U(Up.Tyres)]; float Pg(float p) => 1 - .16f * Mathf.Pow((p - 2.2f) / .9f, 2); l.pF = T(Tn.PF); l.pR = T(Tn.PR); l.muF = mu * Pg(l.pF); l.muR = mu * Pg(l.pR); l.tyreWF = s.tyreW + U(Up.Tyres) * .010f; l.tyreWR = s.tyreW + U(Up.Tyres) * .018f; l.peak = 1 - .05f * U(Up.Tyres);
            l.dfF = c.lip ? .10f : 0; l.dfR = (c.rear == 2 ? .34f : c.rear == 1 ? .09f : 0) + (c.diffuser ? .06f : 0); l.cda = s.cda + (c.rear == 2 ? .05f : 0) + (c.flares ? .02f : 0) + l.dfR * .06f; l.hF = T(Tn.HF); l.hR = T(Tn.HR);
            float sb = new[] { 1, 1.3f, 1.55f, 1.8f }[U(Up.Susp)]; l.kF = s.springF * sb * T(Tn.SF); l.kR = s.springR * sb * T(Tn.SR); float cF = 2 * Mathf.Sqrt(l.kF * l.mass * l.frontW * .5f), cR = 2 * Mathf.Sqrt(l.kR * l.mass * (1 - l.frontW) * .5f), z = new[] { .26f, .32f, .37f, .41f }[U(Up.Susp)]; l.bumpF = cF * z * .75f * T(Tn.Bump); l.bumpR = cR * z * .75f * T(Tn.Bump); l.rebF = cF * z * 1.35f * T(Tn.Reb); l.rebR = cR * z * 1.35f * T(Tn.Reb);
            l.arbF = 13000 * T(Tn.AF); l.arbR = 7000 * T(Tn.AR); l.camF = T(Tn.CF); l.camR = T(Tn.CR); l.toe = T(Tn.Toe); float maxT = 0; foreach (var t in s.tq) maxT = Mathf.Max(maxT, t); l.clutch = maxT * l.tqMul * (1 + l.boostMax * .85f) * 1.7f + 60; return l;
        }
        public float Torque(float rpm) { var r = s.rpm; float x = rpm * s.redline / redline * .35f + rpm * .65f; if (x <= r[0]) return s.tq[0] * tqMul * x / r[0]; for (int i = 1; i < r.Length; i++) if (x < r[i]) return Mathf.Lerp(s.tq[i - 1], s.tq[i], (x - r[i - 1]) / (r[i] - r[i - 1])) * tqMul; return 0; }
        public (float hp, float hpRpm, float nm, float nmRpm) Peak() { float bh = 0, br = 0, bn = 0, bnr = 0; for (float r = 1500; r <= redline; r += 50) { float t = Torque(r) * (1 + BoostAt(r) * .80f), h = t * r / 7022f; if (h > bh) { bh = h; br = r; } if (t > bn) { bn = t; bnr = r; } } return (bh, br, bn, bnr); }
        public float BoostAt(float rpm) => turbo ? boostMax * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(spoolRpm * .55f, spoolRpm * 1.12f, rpm)) : 0;
    }
}
