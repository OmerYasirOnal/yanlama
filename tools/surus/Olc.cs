// Sürüş ölçümü: CarPhysics.cs değişmeden, Unity açmadan, taklit zeminde sürülür ve hedef tablosu basılır.
// surus.sh            hedef tablosu
// surus.sh iz [...]   tek sürüşün zaman izi (bkz. Iz)
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Yanlama;

static class Olc
{
    const float DT = .005f;
    static readonly string[] Arabalar = {"atmaca", "poyraz", "lodos"};
    static readonly string[] Duzeyler = {"Kolay", "Dengeli", "Simülasyon"};
    static CarPhysics c;
    static TusEgrisi tus;
    static int kalan;
    static bool kisa;

    // ---- araba ve sürüş ----

    /// Ön ve arka dingil, teker yarıçapı, yarım iz: tools/car_body.py ile aynı.
    static (float on, float arka, float r, float iz) Olcu(string id) => id switch
    {
        "atmaca" => (1.245f, -1.245f, .290f, .690f),
        "poyraz" => (1.240f, -1.240f, .312f, .735f),
        _ => (1.385f, -1.375f, .322f, .745f)};

    static CarSave Fabrika(string id) => CarSave.New(CarSpec.Get(id));

    /// Deneme betiğindeki "mod" ile aynı parça ve ayarlar (AutoTest.Mod).
    static CarSave Mod(string id)
    {
        var s = Fabrika(id);
        s.up = new[]{2, 2, 2, 2, 2, 2, 2, 1, 1, 2};
        s.cage = s.lip = s.diffuser = s.flares = true;
        s.rear = 2;
        foreach (var (k, v) in new[]{(Tn.HF, -.045f), (Tn.HR, -.035f), (Tn.SF, 1.7f), (Tn.SR, 1.25f), (Tn.CF, -4.5f), (Tn.CR, -1f), (Tn.PR, 2.6f), (Tn.LockA, .92f), (Tn.LockD, .75f), (Tn.Boost, .8f)})
            s.tune[k] = v;
        return s;
    }

    static IEnumerable<(string ad, CarSave s)> Alti()
    {
        foreach (var id in Arabalar)
        {
            yield return (id, Fabrika(id));
            yield return (id + "+", Mod(id));
        }
    }

    static void Kur(CarSave s, int duzey, float kmh = 0, int vites = 1)
    {
        var o = Olcu(s.id);
        c = new CarPhysics();
        tus = new TusEgrisi();
        c.Setup(CarSpec.Get(s.id), s, Realism.Preset(duzey), o.on, o.arka, o.r, o.iz);
        c.Teleport(Vector3.zero, Quaternion.identity);
        Sur(1, null);
        c.rb.linearVelocity = c.transform.forward * (kmh / 3.6f);
        foreach (var w in c.W)
            w.omega = kmh / 3.6f / c.tyreRadius;
        c.gear = vites;
    }

    /// Süre boyunca sürer; once kumandayı verir, sonra her adımdan sonra çağrılır.
    static void Sur(float sure, Action<float> once, Action<float> sonra = null)
    {
        int n = (int)MathF.Round(sure / DT);
        for (int i = 0; i < n; i++)
        {
            once?.Invoke(i * DT);
            c.Step();
            c.rb.Ilerlet(DT);
            sonra?.Invoke((i + 1) * DT);
        }
    }

    static void Tus(float gaz, float fren, float yon, bool el)
    {
        tus.Adim(gaz, fren, yon, DT);
        c.inThr = tus.gaz;
        c.inBrk = tus.fren;
        c.inSteer = tus.yon;
        c.inHand = el ? 1 : 0;
    }

    /// Kayma açısı, artı: burun sağda. 90 dereceyi geçse de okunur.
    static float Aci()
    {
        var v = Vector3.ProjectOnPlane(c.rb.linearVelocity, Vector3.up);
        return v.magnitude < 1 ? 0 : -Vector3.SignedAngle(c.transform.forward, v, Vector3.up);
    }

    static float Hiz => c.rb.linearVelocity.magnitude * 3.6f;
    static float Yatma => MathF.Asin(Math.Clamp(c.transform.right.y, -1, 1)) * Mathf.Rad2Deg;
    static bool Spin => MathF.Abs(Aci()) > 75 || Hiz < 6;

    // ---- tek tek denemeler ----

    struct Tutma
    {
        public bool spin;
        public float ort, tepe, hiz, kesici, dalga;
        public int vites;
    }

    /// Yön ve gaz basılı. elle: 50 km/sa'ten el freniyle, yoksa 30 km/sa'ten yalnız gazla giriş.
    static Tutma Tut(CarSave s, int duzey, bool elle)
    {
        Kur(s, duzey, elle ? 50 : 30, duzey == 2 && !elle ? 1 : 2);
        var r = new Tutma();
        int n = 0, k = 0;
        float a = 0, a2 = 0;
        int m = 0;
        Sur(6, t => Tus(elle && t < .45f ? 0 : 1, 0, 1, elle && t < .45f), t =>
        {
            r.spin |= Spin;
            r.tepe = MathF.Max(r.tepe, Aci());
            if (t > 1.5f)
            {
                a += Aci();
                a2 += Aci() * Aci();
                m++;
            }

            if (t < 4)
                return;
            n++;
            r.ort += Aci();
            r.hiz += Hiz;
            if (c.limiterCut)
                k++;
        });
        r.dalga = MathF.Sqrt(MathF.Max(0, a2 / m - a / m * (a / m)));
        r.ort /= n;
        r.hiz /= n;
        r.kesici = 100f * k / n;
        r.vites = c.gear;
        return r;
    }

    /// Yokuşta 10 saniye yön ve gaz basılı, dört ayrı yöne giriş: 2. saniyeden sonraki en büyük açı (yarım saniyelik ortalama). Spin olursa 99.
    static float YokusTut(CarSave s, bool elle, float egim)
    {
        float tepe = 0;
        for (int yon = 0; yon < 4; yon++)
        {
            Physics.Yukseklik = null;
            Kur(s, 1, elle ? 50 : 30, 2);
            float ex = egim * MathF.Sin(yon * MathF.PI / 2), ez = egim * MathF.Cos(yon * MathF.PI / 2), pay = 0, orta = 0;
            Physics.Yukseklik = (x, z) => (ex * x + ez * z) * pay;
            Sur(10, t =>
            {
                pay = MathF.Min(1, t * 2);
                Tus(elle && t < .45f ? 0 : 1, 0, 1, elle && t < .45f);
            }, t =>
            {
                if (Spin)
                    tepe = 99;
                orta += (Aci() - orta) * DT / .5f;
                if (t > 2)
                    tepe = MathF.Max(tepe, orta);
            });
        }

        Physics.Yukseklik = null;
        return tepe;
    }

    /// Kolay'da kısa el freniyle giriş: üç hız, üç el freni süresi, düz ve %2 eğimde dört yön.
    /// Kaçında 3 saniye sonra en az 20 derece tutulduğunu, spin sayısını ve deneme sayısını verir.
    static (int tuttu, int spin, int n) KolayGiris(CarSave s)
    {
        int tuttu = 0, spin = 0, n = 0;
        foreach (float kmh in new[]{40f, 48f, 56f})
            foreach (float el in new[]{.3f, .45f, .7f})
                for (int yon = -1; yon < 4; yon++)
                {
                    Kur(s, 0, kmh, 2);
                    float e = yon < 0 ? 0 : .02f, ex = e * MathF.Sin(yon * MathF.PI / 2), ez = e * MathF.Cos(yon * MathF.PI / 2), pay = 0, orta = 0;
                    Physics.Yukseklik = (x, z) => (ex * x + ez * z) * pay;
                    bool dondu = false;
                    Sur(4, t =>
                    {
                        pay = MathF.Min(1, t * 2);
                        Tus(t < el ? 0 : 1, 0, 1, t < el);
                    }, t =>
                    {
                        dondu |= Spin;
                        if (t > 3)
                            orta += Aci() * DT;
                    });
                    n++;
                    if (dondu)
                        spin++;
                    else if (orta >= 20)
                        tuttu++;
                }

        Physics.Yukseklik = null;
        return (tuttu, spin, n);
    }

    /// Yavaşken 1. viteste birden tam gaz ve tam yön: dört hız, düz ve %3 eğimde dört yön, asfalt ve toprak.
    /// Kaçında spin olduğunu, kaç deneme yapıldığını ve en büyük açıyı verir.
    static (int spin, int n, float tepe) Dalis(CarSave s)
    {
        int spin = 0, n = 0;
        float tepe = 0;
        foreach (string zemin in new[]{"zemin_yol", "zemin_arsa"})
            foreach (float kmh in new[]{20f, 25f, 29f, 34f})
                for (int yon = -1; yon < 4; yon++)
                {
                    Physics.Zemin = zemin;
                    Kur(s, 1, kmh, 1);
                    float e = yon < 0 ? 0 : .03f, ex = e * MathF.Sin(yon * MathF.PI / 2), ez = e * MathF.Cos(yon * MathF.PI / 2), pay = 0;
                    Physics.Yukseklik = (x, z) => (ex * x + ez * z) * pay;
                    bool dondu = false;
                    Sur(4, t =>
                    {
                        pay = MathF.Min(1, t * 2);
                        c.inThr = c.inSteer = 1;
                    }, t =>
                    {
                        dondu |= MathF.Abs(Aci()) > 75;
                        tepe = MathF.Max(tepe, Aci());
                    });
                    n++;
                    if (dondu)
                        spin++;
                }

        Physics.Zemin = "zemin_yol";
        Physics.Yukseklik = null;
        return (spin, n, tepe);
    }

    /// Sağa yanlarken yön tuşu ters çevrilir: karşı yanda -25 dereceye (Kolay'da -20) varma süresi.
    /// Spin olursa -1, hiç varmazsa 9.
    static (float sure, float tepe) Gecis(CarSave s, int duzey, float bekle)
    {
        Kur(s, duzey, 52, 2);
        float tepe = 0;
        bool spin = false;
        float sure = 0;
        Sur(bekle + 3.5f, t => Tus(t < .45f ? 0 : 1, 0, t < bekle ? 1 : -1, t < .45f), t =>
        {
            spin |= Spin;
            if (sure == 0 && t > bekle && Aci() < (duzey == 0 ? -20 : -25))
                sure = t - bekle;
            if (t > bekle)
                tepe = MathF.Max(tepe, -Aci());
        });
        return (spin ? -1 : sure == 0 ? 9 : sure, tepe);
    }

    /// Geçiş %3 eğimde dört yönde, asfaltta, toprakta ve asfalttan toprağa çıkarken: kaçında spin, en büyük açı.
    static (int spin, int n, float tepe) ZorGecis(CarSave s, int duzey)
    {
        int spin = 0, n = 0;
        float tepe = 0;
        foreach (string zemin in new[]{"zemin_yol", "zemin_arsa", "gecis"})
            foreach (float bekle in new[]{1.2f, 1.55f, 2f, 2.6f})
                for (int yon = 0; yon < 4; yon++)
                {
                    float ex = .03f * MathF.Sin(yon * MathF.PI / 2), ez = .03f * MathF.Cos(yon * MathF.PI / 2), pay = 0;
                    Physics.Zemin = zemin == "gecis" ? "zemin_yol" : zemin;
                    Kur(s, duzey, 50, 2);
                    Physics.Yukseklik = (x, z) => (ex * x + ez * z) * pay;
                    bool dondu = false;
                    Sur(bekle + 3, t =>
                    {
                        pay = MathF.Min(1, t * 2);
                        if (zemin == "gecis" && t > bekle + .4f)
                            Physics.Zemin = "zemin_arsa";
                        c.inThr = t < .45f ? 0 : 1;
                        c.inHand = t < .45f ? 1 : 0;
                        c.inSteer = t < bekle ? 1 : -1;
                    }, t =>
                    {
                        dondu |= MathF.Abs(Aci()) > 75;
                        if (t > bekle)
                            tepe = MathF.Max(tepe, -Aci());
                    });
                    n++;
                    if (dondu)
                        spin++;
                }

        Physics.Zemin = "zemin_yol";
        Physics.Yukseklik = null;
        return (spin, n, tepe);
    }

    static float enIyiG; // son Yanal ölçümünde çeyrek saniye tutulan en yüksek ivme
    /// Eğimli ve dalgalı caddede yön tuşuna basmadan tam gaz kalkış; iki kez yandan dürtülür.
    /// Dürtmeden 1 saniye sonra kalan en büyük açı: araba kuyruk sallamayı kendi kesmeli.
    static float Kuyruk(CarSave s)
    {
        Kur(s, 1);
        Physics.Yukseklik = (x, z) => .03f * x + .02f * z + .012f * MathF.Sin(z / 1.3f + x * 1.7f);
        c.Teleport(new Vector3(0, .02f, 0), Quaternion.identity);
        float a = 0;
        foreach (float yan in new[]{.5f, -.7f})
        {
            Sur(1.6f, t => c.inThr = 1);
            c.rb.angularVelocity += c.transform.up * yan;
            Sur(1, t => c.inThr = 1);
            Sur(1, t => c.inThr = 1, t => a = MathF.Max(a, MathF.Abs(Aci())));
        }

        Physics.Yukseklik = null;
        return a;
    }

    /// Hızı tutacak kadar gaz. Üst sınır düşük: viraj ölçüsü tutunmayı ölçer, güçle kıç koparmayı değil.
    static float HizTut(float kmh) => Mathf.Clamp((kmh - Hiz) * .06f + .05f, 0, .12f);

    /// Hızını koruyan arabada, verilen yön girdisiyle 1-2,2 saniye arasında ortalama yanal ivme (g).
    static float Yanal(CarSave s, int duzey, float kmh, float yon)
    {
        Kur(s, duzey, kmh, 3);
        float g = 0, son = 0;
        int n = 0;
        enIyiG = 0;
        Sur(2.2f, t => { Tus(0, 0, yon, false); c.inThr = HizTut(kmh); c.inSteer = MathF.Min(MathF.Abs(yon), tus.yon); }, t =>
        {
            son += (MathF.Abs(c.latG) - son) * DT / .25f;
            enIyiG = MathF.Max(enIyiG, son);
            if (t < 1)
                return;
            g += MathF.Abs(c.latG);
            n++;
        });
        return g / n;
    }

    static (float tam, float iyi) Donus(CarSave s, int duzey, float kmh)
    {
        float tam = Yanal(s, duzey, kmh, 1), iyi = tam;
        for (float y = .1f; y < 1; y += .1f)
            iyi = MathF.Max(iyi, Yanal(s, duzey, kmh, y));
        return (tam, iyi);
    }

    struct Duz
    {
        public float s100, s400, fren, viraj;
    }

    static Duz DuzYol(CarSave s, int duzey = 1)
    {
        var r = new Duz{s100 = 99, s400 = 99, fren = 99};
        Kur(s, duzey);
        float yol = 0;
        Sur(22, t => Tus(1, 0, 0, false), t =>
        {
            yol += Hiz / 3.6f * DT;
            if (r.s100 > 98 && c.speed > 27.78f)
                r.s100 = t;
            if (r.s400 > 98 && yol > 402)
                r.s400 = t;
        });
        Kur(s, duzey, 100, 4);
        Sur(7, t => Tus(0, 1, 0, false), t =>
        {
            if (r.fren > 98 && c.speed < .3f)
                r.fren = c.transform.position.z;
        });
        Yanal(s, duzey, 60, 1);
        r.viraj = enIyiG;
        return r;
    }

    /// El freniyle kaydırıp yönü bırakır, gaz basılı: araba 4 saniyede (yardımsız 6) toparlıyor mu?
    static bool Toparlar(CarSave s, int duzey)
    {
        Kur(s, duzey, 50, 2);
        bool spin = false;
        Sur(duzey == 2 ? 6 : 4, t => Tus(t < .45f ? 0 : 1, 0, t < .45f ? 1 : 0, t < .45f), t => spin |= Spin);
        return !spin && MathF.Abs(Aci()) < 15;
    }

    /// Yanlarken 14 cm bordüre ya da kasise çıkar. En büyük yatma (derece) ve fazladan yükselme (m).
    static (float yatma, float ziplama, bool spin) Engel(CarSave s, bool bordur)
    {
        Physics.Yukseklik = null;
        Kur(s, 1, 55, 2);
        float x0 = 0, yatma = 0, zip = 0, y0 = c.transform.position.y;
        bool spin = false;
        Sur(1.2f, t => Tus(t < .45f ? 0 : 1, 0, 1, t < .45f));
        x0 = c.transform.position.x + 4;
        if (bordur)
            Physics.Yukseklik = (x, z) => .14f * Math.Clamp((x - x0) / .06f, 0, 1);
        else
            Physics.Yukseklik = (x, z) => x < x0 || x > x0 + 1.6f ? 0 : .08f * MathF.Sin((x - x0) / 1.6f * MathF.PI);
        Sur(2.5f, t => Tus(1, 0, 1, false), t =>
        {
            yatma = MathF.Max(yatma, MathF.Abs(Yatma));
            float zemin = Physics.Yukseklik(c.transform.position.x, c.transform.position.z);
            zip = MathF.Max(zip, c.transform.position.y - y0 - zemin);
            spin |= Spin;
        });
        Physics.Yukseklik = null;
        return (yatma, zip, spin);
    }

    /// 60 km/sa'te en iyi tutunduğu dönüşte gövde yatması.
    static float YatmaOlc(CarSave s)
    {
        Kur(s, 1, 60, 3);
        float y = 0;
        Sur(2, t => { Tus(0, 0, 1, false); c.inThr = .25f; }, t =>
        {
            if (t > 1)
                y = MathF.Max(y, MathF.Abs(Yatma));
        });
        return y;
    }

    // ---- tablo ----

    static void Satir(bool tamam, string ad, string deger)
    {
        if (!tamam)
            kalan++;
        Console.WriteLine($"{(tamam ? "TAMAM" : "KALDI")}  {ad,-44} {deger}");
    }

    /// Tam tuşta tutulması gereken en az açı. Kolay'da yanlama kısa el freniyle başlar, yalnız gazla kaymamak hata değildir.
    static float EnAzAci(int duzey, bool elle, string ad)
    {
        if (duzey == 0)
            return elle ? 20 : 0;
        return ad == "atmaca" ? 24 : 28;
    }

    static void Tablo()
    {
        foreach (int d in new[]{0, 1})
            foreach (bool elle in new[]{false, true})
            {
                var r = Alti().Select(a => (a.ad, t: Tut(a.s, d, elle))).ToList();
                Satir(r.All(x => !x.t.spin && x.t.ort < 42 && x.t.ort >= EnAzAci(d, elle, x.ad)), $"{Duzeyler[d]}: yön+gaz basılı, {(elle ? "el freniyle" : "gazla")} giriş",
                    string.Join("  ", r.Select(x => x.t.spin ? $"{x.ad} SPİN" : $"{x.ad} {x.t.ort:F0}°(tepe {x.t.tepe:F0}) {x.t.hiz:F0}km/sa v{x.t.vites}")));
                if (d == 1)
                    Satir(r.All(x => x.t.dalga <= 3.5f), "   açının dalgalanması, en çok 3,5°", string.Join("  ", r.Select(x => $"{x.ad} {x.t.dalga:F1}")));
                if (d == 1)
                    Satir(r.All(x => x.t.kesici <= 15), "   kesicide geçen süre, en çok %15", string.Join("  ", r.Select(x => $"{x.ad} %{x.t.kesici:F0}")));
            }

        var kg = Alti().Select(a => (a.ad, d: KolayGiris(a.s))).ToList();
        Satir(kg.All(q => q.d.spin == 0 && q.d.tuttu >= .9f * q.d.n), "Kolay: kısa el freniyle en az 20° tutar, %90", string.Join("  ", kg.Select(q => $"{q.ad} {q.d.tuttu}/{q.d.n}{(q.d.spin > 0 ? $" SPİN {q.d.spin}" : "")}")));

        foreach (float e in new[]{.02f, .05f})
        {
            var r = Alti().Select(a => (a.ad, g: YokusTut(a.s, false, e), el: YokusTut(a.s, true, e))).ToList();
            Satir(r.All(q => q.g <= 45 && q.el <= 45), $"%{e * 100:F0} yokuşta 10 sn tutma, açı en çok 45°", string.Join("  ", r.Select(q => $"{q.ad} {q.g:F0}/{q.el:F0}°")));
        }

        foreach (int d in new[]{0, 1})
        {
            var zg = Alti().Select(a => (a.ad, d: ZorGecis(a.s, d))).ToList();
            Satir(zg.All(q => q.d.spin == 0 && q.d.tepe <= 60), $"{Duzeyler[d]}: geçiş eğimde, toprakta: spin yok, 60°", string.Join("  ", zg.Select(q => $"{q.ad} spin {q.d.spin}/{q.d.n} tepe {q.d.tepe:F0}°")));
        }

        var da = Alti().Select(a => (a.ad, d: Dalis(a.s))).ToList();
        Satir(da.All(q => q.d.spin == 0 && q.d.tepe <= 60), "yavaşken birden tam gaz tam yön: spin yok, 60°", string.Join("  ", da.Select(q => $"{q.ad} spin {q.d.spin}/{q.d.n} tepe {q.d.tepe:F0}°")));

        foreach (int d in new[]{0, 1})
        {
            float enCok = d == 0 ? 2 : 1.6f;
            float[] bekle = {1.2f, 1.55f, 2, 2.6f, 3.5f};
            var r = Alti().Select(a => (a.ad, g: bekle.Select(b => Gecis(a.s, d, b)).ToArray())).ToList();
            Satir(r.All(q => q.g.All(g => g.sure > 0 && g.sure <= enCok && g.tepe <= 52)), $"{Duzeyler[d]}: sağdan sola geçiş, en çok {enCok:0.#} sn ve 52°",
                string.Join("  ", r.Select(q => q.g.Any(g => g.sure < 0) ? $"{q.ad} SPİN {q.g.Count(g => g.sure < 0)}/5" : $"{q.ad} {q.g.Max(g => g.sure):F1}sn {q.g.Max(g => g.tepe):F0}°")));
        }

        foreach (float kmh in new[]{40f, 60f, 90f})
        {
            var r = Alti().Select(a => (a.ad, d: Donus(a.s, 1, kmh))).ToList();
            Satir(r.All(q => q.d.tam >= .945f * q.d.iyi), $"{kmh:F0} km/sa tam tuş, en iyi tutunmanın %95'i", string.Join("  ", r.Select(q => $"{q.ad} {q.d.tam:F2}/{q.d.iyi:F2}g")));
        }

        foreach (int d in new[]{0, 1, 2})
        {
            var r = Alti().Select(a => (a.ad, t: Toparlar(a.s, d))).ToList();
            Satir(r.All(q => q.t), $"{Duzeyler[d]}: yön bırakılınca toparlar", $"{r.Count(q => q.t)}/6 {string.Join(" ", r.Where(q => !q.t).Select(q => q.ad))}");
        }

        foreach (bool b in new[]{true, false})
        {
            var r = Alti().Select(a => (a.ad, e: Engel(a.s, b))).ToList();
            Satir(r.All(q => q.e.yatma < 20 && q.e.ziplama < .25f && !q.e.spin), $"yanlarken {(b ? "14 cm bordür" : "8 cm kasis")}", string.Join("  ", r.Select(q => $"{q.ad} yatma {q.e.yatma:F0}° zıplama {q.e.ziplama * 100:F0}cm{(q.e.spin ? " SPİN" : "")}")));
        }

        var ku = Alti().Select(a => (a.ad, a: Kuyruk(a.s))).ToList();
        Satir(ku.All(q => q.a <= 6), "tam gaz kalkışta dürtülünce kalan kuyruk, 6°", string.Join("  ", ku.Select(q => $"{q.ad} {q.a:F0}°")));

        var y = Alti().Select(a => (a.ad, y: YatmaOlc(a.s))).ToList();
        Satir(y[0].y is > (4) and < 6.5f, "gövde yatması, fabrika Atmaca 4-6,5°", string.Join("  ", y.Select(q => $"{q.ad} {q.y:F1}°")));

        Ayarlar();
        Agirliklar();
        if (!kisa)
            Parcalar();
        Console.WriteLine(kalan == 0 ? "\nbütün hedefler tamam" : $"\n{kalan} hedef kaldı");
    }

    /// Süspansiyon ayarının uçları gözle ayırt edilir: duruş yüksekliği, dönüşte yatma, frende burun dalması.
    static void Ayarlar()
    {
        var satir = new List<string>();
        bool tamam = true;
        foreach (var id in Arabalar)
        {
            CarSave Ayar(int on, int arka, float v)
            {
                var s = Fabrika(id);
                s.up[Up.Susp] = 3;
                s.tune[on] = s.tune[arka] = v;
                return s;
            }

            float Yukseklik(float v)
            {
                Kur(Ayar(Tn.HF, Tn.HR, v), 1);
                return c.transform.position.y * 100;
            }

            float Dalma(float v)
            {
                Kur(Ayar(Tn.SF, Tn.SR, v), 1, 70, 3);
                float d = 0;
                Sur(1.2f, t => Tus(0, 1, 0, false), t => d = MathF.Max(d, -MathF.Asin(c.transform.forward.y) * Mathf.Rad2Deg));
                return d;
            }

            float yer = Yukseklik(.035f) - Yukseklik(-.075f);
            float yumusak = YatmaOlc(Ayar(Tn.SF, Tn.SR, .6f)), sert = YatmaOlc(Ayar(Tn.SF, Tn.SR, 3.2f));
            float dy = Dalma(.6f), ds = Dalma(3.2f);
            tamam &= yer > 8 && yumusak > sert * 1.8f && dy > ds * 1.8f;
            satir.Add($"{id} yer {yer:F0} cm, yatma {yumusak:F1}/{sert:F1}°, dalma {dy:F1}/{ds:F1}°");
        }

        Satir(tamam, "süspansiyon ayarının iki ucu (yumuşak/sert)", string.Join("  ", satir));
    }

    /// Hiçbir parça hiçbir ölçüyü kötüleştirmez (pay: 0,15 sn, 0,5 m, 0,02 g); güç aldıkça araba belirgin hızlanır.
    static void Parcalar()
    {
        string[] ad = {"motor", "turbo", "egzoz", "şanzıman", "diferansiyel", "süspansiyon", "fren", "lastik", "hafifletme", "direksiyon"};
        var kotu = new List<string>();
        Console.WriteLine();
        foreach (var id in Arabalar)
        {
            var f = DuzYol(Fabrika(id));
            Yaz(id + " fabrika", f);
            for (int p = 0; p < Up.N; p++)
            {
                var once = f;
                for (int k = 1; k <= 3; k++)
                {
                    var s = Fabrika(id);
                    s.up[p] = k;
                    var y = DuzYol(s);
                    string n = $"{id} {ad[p]}{k}";
                    if (y.s100 > once.s100 + .15f)
                        kotu.Add($"{n} 0-100 {once.s100:F1}>{y.s100:F1}");
                    if (y.s400 > once.s400 + .15f)
                        kotu.Add($"{n} 400m {once.s400:F1}>{y.s400:F1}");
                    if (y.fren > once.fren + .5f)
                        kotu.Add($"{n} fren {once.fren:F1}>{y.fren:F1}");
                    if (y.viraj < once.viraj - .02f)
                        kotu.Add($"{n} viraj {once.viraj:F3}>{y.viraj:F3}");
                    once = y;
                }
            }

            var h = Fabrika(id);
            for (int i = 0; i < Up.N; i++)
                h.up[i] = 3;
            var son = DuzYol(h);
            Yaz(id + " bütün parçalar", son);
            Satir(son.s400 < f.s400 - 1.5f && son.s100 < f.s100 && son.fren < f.fren && son.viraj > f.viraj, $"{id}: bütün parçalar belirgin fark", $"400 m {f.s400:F1} > {son.s400:F1}");
        }

        Satir(kotu.Count == 0, "hiçbir parça hiçbir ölçüyü kötüleştirmez", kotu.Count == 0 ? "90 kademe" : $"{kotu.Count} kötüleşme: {string.Join(", ", kotu)}");
    }

    /// Her parçanın kilosu, ön dingil payına ve viraja etkisi. Kiloyu değiştiren parça sökülünce eski hâline döner.
    static void Agirliklar()
    {
        string[] ad = {"motor", "turbo", "egzoz", "şanzıman", "diferansiyel", "süspansiyon", "fren", "lastik", "hafifletme", "direksiyon"};
        bool tamam = true;
        Console.WriteLine();
        foreach (var id in Arabalar)
        {
            var spec = CarSpec.Get(id);
            var f = Agirlik.Topla(spec, Fabrika(id), false);
            var fs = Agirlik.Topla(spec, Fabrika(id), true);
            tamam &= MathF.Abs(f.kg - spec.mass) < .01f && MathF.Abs(fs.kg - f.kg - 75) < .01f;
            Console.WriteLine($"       {id} fabrika {f.kg:F0} kg, ön %{f.on * 100:F1}; sürücüyle {fs.kg:F0} kg, ön %{fs.on * 100:F1}");
            for (int p = 0; p < Up.N; p++)
            {
                var satir = new List<string>();
                for (int k = 1; k <= 3; k++)
                {
                    var s = Fabrika(id);
                    float fark = Agirlik.Fark(spec, s, p, k);
                    s.up[p] = k;
                    var y = Agirlik.Topla(spec, s, false);
                    tamam &= MathF.Abs(y.kg - f.kg - fark) < .05f;
                    s.up[p] = 0;
                    tamam &= MathF.Abs(Agirlik.Topla(spec, s, false).kg - f.kg) < .01f;
                    satir.Add($"{y.kg - f.kg,6:+0.0;-0.0;0} kg ön {(y.on - f.on) * 100,5:+0.0;-0.0;0.0}");
                }

                Console.WriteLine($"         {ad[p],-13} {string.Join("  |  ", satir)}");
            }

            float Burun(int turbo)
            {
                var s = Fabrika(id);
                s.up[Up.Turbo] = turbo;
                Kur(s, 1);
                return c.W[0].y * 1000;
            }

            var m = Agirlik.Topla(spec, Mod(id), false);
            Console.WriteLine($"         deneme arabası {m.kg:F0} kg, ön %{m.on * 100:F1}; büyük turbo burnu {Burun(3) - Burun(0):F1} mm çökertir");
        }

        Satir(tamam, "parça kilosu takınca gelir, sökünce gider", "3 araba, 90 kademe");

        foreach (var id in Arabalar)
        {
            float bos = OnKayma(id, 0, 0), onde = OnKayma(id, 60, 0);
            float gaz = KopmaGazi(id, 0, 0), hafif = KopmaGazi(id, 0, -60);
            Satir(onde > bos + .02f, $"{id}: öne 60 kg önden kaydırır", $"yarım tutunmada ön eksi arka kayma {bos:F2}° > {onde:F2}°");
            Satir(gaz > 1 || hafif < gaz, $"{id}: arkadan 60 kg eksilince kıç kolay kopar", gaz > 1 ? "bu güçle kopmuyor" : $"koparan gaz %{gaz * 100:F0} > %{hafif * 100:F0}");
        }
    }

    /// 60 km/sa'te hafif dönüşte ön lastiğin arkadan ne kadar fazla kaydığı, 1 g başına derece.
    static float OnKayma(string id, float on, float arka)
    {
        Kur(Fabrika(id), 2, 60, 3);
        Ekle(on, arka);
        float fark = 0, g = 0;
        Sur(3, t => { c.inThr = HizTut(60); c.inSteer = .10f; }, t =>
        {
            if (t < 2)
                return;
            fark += MathF.Abs(c.W[0].sy + c.W[1].sy) - MathF.Abs(c.W[2].sy + c.W[3].sy);
            g += MathF.Abs(c.latG);
        });
        return fark * .5f / g * Mathf.Rad2Deg;
    }

    /// Yarım yön tuşuyla 2. viteste kıçı koparan en az gaz (0-1), kopmuyorsa 9.
    static float KopmaGazi(string id, float on, float arka)
    {
        for (float gaz = .3f; gaz <= 1; gaz += .01f)
        {
            Kur(Fabrika(id), 2, 45, 2);
            Ekle(on, arka);
            float a = 0;
            Sur(2.5f, t => { c.inThr = t < .5f ? .15f : gaz; c.inSteer = .5f; }, t => a = MathF.Max(a, MathF.Abs(Aci())));
            if (a > 20)
                return gaz;
        }

        return 9;
    }

    /// Kurulu arabanın bir dingiline kilo ekler (yalnız ölçüm için).
    static void Ekle(float on, float arka)
    {
        var o = Olcu(c.live.s.id);
        float kg = c.rb.mass, z = c.rb.centerOfMass.z, yeni = kg + on + arka;
        c.rb.mass = yeni;
        c.rb.centerOfMass = new Vector3(0, c.rb.centerOfMass.y, (kg * z + on * o.on + arka * o.arka) / yeni);
    }

    static void Yaz(string ad, Duz d)
    {
        var p = c.live.Peak();
        Console.WriteLine($"       {ad,-24} {p.hp:F0} bg  0-100 {d.s100:F1}  400 m {d.s400:F1}  100-0 {d.fren:F1} m  viraj {d.viraj:F2} g");
    }

    // ---- iz ----

    /// "poyraz", "poyraz+" (modifiyeli) ya da "poyraz:1=2,8=3" (yalnız turbo 2 ve hafifletme 3)
    static CarSave Sec(string ad)
    {
        var p = ad.Split(':');
        if (p.Length == 1)
            return Alti().First(x => x.ad == ad).s;
        var s = Fabrika(p[0]);
        foreach (var k in p[1].Split(','))
            s.up[k[0] - '0'] = k[2] - '0';
        return s;
    }

    /// surus.sh iz poyraz+ 1 tut|gaz|dal|yokus|gecis|birak|duz|viraj
    static void Iz(string[] a)
    {
        var s = Sec(a[1]);
        int d = int.Parse(a[2]);
        float son = 0;
        string ne = a[3];
        Kur(s, d, ne == "duz" ? 0 : ne == "dal" ? 22 : ne is "gaz" or "yokus" ? 30 : ne == "viraj" ? 60 : 52, ne == "duz" ? 1 : ne == "viraj" ? 3 : ne == "dal" ? 1 : 2);
        Physics.Zemin = Environment.GetEnvironmentVariable("ZEMIN") ?? Physics.Zemin;
        if (ne == "yokus")
            Physics.Yukseklik = (x, z) => .05f * z;
        Sur(ne is "duz" or "yokus" ? 12 : 6, t =>
        {
            bool el = ne is not ("gaz" or "dal" or "yokus" or "duz" or "viraj") && t < .45f;
            float yon = ne == "duz" || ne == "birak" && t > .45f ? 0 : ne == "gecis" && t > 2.5f ? -1 : 1;
            Tus(el ? 0 : 1, 0, yon, el);
            if (ne == "viraj")
                c.inThr = HizTut(60);
            if (ne == "dal")
                c.inThr = c.inSteer = 1;
        }, t =>
        {
            if (c.blowOff)
                Console.WriteLine($"{t,5:F2} sn  boşaltma valfi");
            c.blowOff = false;
            if (t < son + .249f)
                return;
            son = t;
            Console.WriteLine($"{t,5:F2} sn  {Hiz,4:F0} km/sa  açı {Aci(),4:F0}°  teker {c.steerDeg,4:F0}°  vites {c.gear}  {c.rpm,5:F0} d/dk  turbo {c.boost:F2}  patinaj {c.W[3].slip:F1}  yanal {c.latG:F2}  yatma {Yatma:F1}°{(c.limiterCut ? " kesici" : "")}");
        });
    }

    static void Main(string[] a)
    {
        kisa = a.Contains("kisa");
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
        if (a.Length > 3 && a[0] == "iz")
            Iz(a);
        else
            Tablo();
    }
}
