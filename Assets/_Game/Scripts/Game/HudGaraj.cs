using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Yanlama
{
    /// Garaj ekranı: solda sekmeler ve dar panel, sağda para ve araba kartı, altta bakış düğmeleri ve SÜR.
    /// Araba panellerin arasında kalan boşlukta durur; boşluğun yerini Yerles kameraya bildirir.
    public partial class Hud
    {
        const float SolEn = 440, SagEn = 330, Kenar = 26;
        const int Arabalar = 0, Parcalar = 1, Gorunum = 2, Ayar = 3, Oyun = 4;
        static readonly string[] Tabs = {"Arabalar", "Parçalar", "Görünüm", "Ayar", "Oyun"};
        static readonly string[] Bakislar = {"Genel", "Ön", "Arka", "Teker", "Motor", "İçerisi", "Yandan"};
        static readonly Color Artti = new(.49f, .86f, .54f), Azaldi = new(1, .55f, .45f);

        VisualElement left, right, bakisSerit;
        ScrollView list;
        Label money2, kartAd, hedefGYazi, egriYazi;
        VisualElement hedefG, hedefGDolu;
        Button sur, pist;
        PowerGraph graph;
        readonly Dictionary<int, Button> tabs = new();
        readonly Button[] bakisB = new Button[Bakislar.Length];
        readonly Label[] deger = new Label[7], fark = new Label[7];
        int tab, bakis, secParca = -1;
        float sc;

        /// Ayar sekmesi açıldığındaki hâl: kaydırınca sayılar ve eğri buna göre ne değiştiğini gösterir.
        Hal ayarTaban;

        void GarageUi()
        {
            gar = E("", root);
            gar.style.flexGrow = 1;
            gar.pickingMode = PickingMode.Ignore;

            var serit = E("satir", gar);
            Abs(serit, Kenar, 24);
            for (int i = 0; i < Tabs.Length; i++)
            {
                int k = i;
                tabs[i] = B(Tabs[i], () => SekmeTikla(k), serit, "sekme");
            }

            left = E("panel", gar);
            Abs(left, Kenar, 82, null, 24);
            left.style.width = SolEn;
            list = new ScrollView(ScrollViewMode.Vertical);
            list.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            left.Add(list);

            ArabaKarti();

            bakisSerit = E("satir", gar);
            Abs(bakisSerit, null, null, null, 28);
            for (int i = 0; i < Bakislar.Length; i++)
            {
                int k = i;
                bakisB[i] = B(Bakislar[i], () => Bak(k), bakisSerit, "kucuk");
            }

            var bt = E("satir", gar);
            Abs(bt, null, null, Kenar, 24);
            pist = B("Drift alanı", () => Cik(true), bt, "koyu");
            pist.style.fontSize = 26;
            sur = B("SÜR", () => Cik(false), bt, "ana");

            foreach (var p in new[]{serit, left, right, bakisSerit, bt})
            {
                p.RegisterCallback<PointerEnterEvent>(_ => PointerOver = true);
                p.RegisterCallback<PointerLeaveEvent>(_ => PointerOver = false);
            }

            gar.RegisterCallback<GeometryChangedEvent>(_ => Yerles());
            bakisSerit.RegisterCallback<GeometryChangedEvent>(_ => Yerles());
        }

        void ArabaKarti()
        {
            right = E("", gar);
            Abs(right, null, 20, Kenar);
            right.style.width = SagEn;
            money2 = L("", "kalin golge", right);
            money2.style.fontSize = 44;
            money2.style.unityTextAlign = TextAnchor.MiddleRight;

            hedefG = E("panel hedef", right);
            hedefGYazi = L("", "sb golge", hedefG);
            var c = E("cubuk", hedefG);
            c.style.marginTop = 4;
            hedefGDolu = E("cubuk-ic", c);
            hedefGDolu.style.backgroundColor = Soguk;

            var k = E("panel", right);
            k.style.marginTop = 6;
            kartAd = L("", "baslik", k);
            string[] ad = {"Güç", "Tork", "Boş ağırlık", "Ön / arka", "Ton başına", "0-100", "Turbo"};
            for (int i = 0; i < ad.Length; i++)
            {
                var r = E("satir", k);
                r.style.height = 31;
                var a = L(ad[i], "soluk", r);
                a.style.flexGrow = 1;
                fark[i] = L("", "sb", r);
                fark[i].style.fontSize = 21;
                fark[i].style.marginRight = 10;
                deger[i] = L("", "kalin", r);
                deger[i].style.fontSize = 27;
                deger[i].style.minWidth = 92;
                deger[i].style.unityTextAlign = TextAnchor.MiddleRight;
            }

            graph = new PowerGraph();
            k.Add(graph);
            egriYazi = L("<color=#FF6A2B>■</color> güç   <color=#9EA8B8>■</color> tork   (devir x1000)", "soluk", k);
            egriYazi.style.fontSize = 18;
            egriYazi.style.marginTop = 6;
            DokumUi(k);
        }

        /// Panellerin boş bıraktığı alanı kameraya bildirir, bakış düğmelerini bu alana ortalar.
        void Yerles()
        {
            float w = gar.resolvedStyle.width;
            if (float.IsNaN(w) || w < 10)
                return;
            float sol = tab < 0 ? 0 : Kenar + SolEn, sag = w - Kenar - SagEn;
            GarajKamera.Bosluk(sol / w, sag / w);
            float bw = bakisSerit.resolvedStyle.width;
            if (bw > 1)
                bakisSerit.style.left = Mathf.Max(sol + 8, (sol + sag - bw) * .5f);
        }

        void Cik(bool alan)
        {
            if (G.Car.owned)
                G.ToCity(alan);
            else
                G.Say("Önce arabayı satın al");
        }

        // ---- sekmeler ve bakış ----

        /// Açık sekmeye yeniden basmak paneli kapatır, araba tek başına kalır.
        void SekmeTikla(int k)
        {
            if (k == tab)
            {
                Tab(-1);
                return;
            }

            OzetKapat();
            secParca = -1;
            Bak(k == Ayar && G.Car.owned ? GarajKamera.Yan : GarajKamera.Genel);
            Tab(k);
        }

        void Tab(int k)
        {
            bool yeni = k != tab;
            sc = yeni ? 0 : list.scrollOffset.y;
            tab = k;
            foreach (var kv in tabs)
                kv.Value.EnableInClassList("secili", kv.Key == k);
            Show(left, k >= 0);
            if (k < 0)
                PointerOver = false;
            if (yeni || ayarTaban == null || ayarTaban.l.s.id != G.Car.id)
                ayarTaban = Simdi();
            list.Clear();
            kaydirici.Clear();
            switch (k)
            {
                case Arabalar:
                    CarsTab();
                    break;
                case Parcalar:
                    PartsTab();
                    break;
                case Gorunum:
                    LookTab();
                    break;
                case Ayar:
                    TuneTab();
                    break;
                case Oyun:
                    OptTab(list);
                    break;
            }

            list.schedule.Execute(() => list.scrollOffset = new Vector2(0, sc)).StartingIn(20);
            Yerles();
            Stats();
        }

        void Again() => Tab(tab);

        void Bak(int k)
        {
            G.cams.Focus(k);
            BakisSec(k);
        }

        /// Kaydırıcı sürüklenirken: kamera zaten oradaysa oyuncunun çevirdiği açıyı bozma.
        void BakGerekirse(int k)
        {
            if (bakis != k)
                Bak(k);
        }

        void BakisSec(int k)
        {
            bakis = k;
            for (int i = 0; i < bakisB.Length; i++)
                bakisB[i].EnableInClassList("acik", i == k);
        }

        // ---- araba kartı ----

        /// Parça bir kademe ilerlerse arabanın alacağı hâl.
        Hal Takilinca(int u, int kademe) => Olsa(() => G.Car.up[u] = kademe);

        /// Kartı doldurur. onizle: fare parçanın üstündeyken takılınca olacak hâl; eğride ve sayılarda fark görünür.
        void Stats(Hal onizle = null)
        {
            if (!G || !G.vis)
                return;
            money2.text = M(G.data.money);
            int h = G.Car.owned ? Ekonomi.Hedef(G.Car) : -1;
            Show(hedefG, h >= 0);
            if (h >= 0)
                HedefYaz(h, hedefGYazi, hedefGDolu, "Alabilirsin: ", Artti);
            sur.EnableInClassList("sonuk", !G.Car.owned);
            pist.EnableInClassList("sonuk", !G.Car.owned);
            var simdi = Simdi();
            var once = onizle != null ? simdi : tab == Ayar ? ayarTaban : null;
            var h2 = onizle ?? simdi;
            var h1 = once ?? h2;
            Live l = h2.l, l1 = h1.l;
            kartAd.text = l.s.title;

            var p = l.Peak();
            var q = l1.Peak();
            float t = Est(l), t0 = Est(l1);
            Yaz(0, $"{p.hp:F0} bg", Mathf.Round(p.hp) - Mathf.Round(q.hp), "F0", true);
            Yaz(1, $"{p.nm:F0} Nm", Mathf.Round(p.nm) - Mathf.Round(q.nm), "F0", true);
            Yaz(2, $"{h2.kg:F0} kg", Mathf.Round(h2.kg) - Mathf.Round(h1.kg), "F0", false);
            Yaz(3, h2.Denge, (h2.on - h1.on) * 100, "F1", true);
            fark[3].style.color = Soguk;
            Yaz(4, $"{h2.BgTon:F0} bg", Mathf.Round(h2.BgTon) - Mathf.Round(h1.BgTon), "F0", true);
            Yaz(5, t.ToString("F1", TR) + " sn", t - t0, "F1", false);
            Yaz(6, l.turbo ? l.boostMax.ToString("F1", TR) + " bar" : "yok", l.boostMax - l1.boostMax, "F1", true);
            graph.Set(l, once?.l);
            DokumTazele();
        }

        void Yaz(int i, string v, float d, string bicim, bool coguIyi)
        {
            deger[i].text = v;
            var s = Mathf.Abs(d).ToString(bicim, TR);
            bool bos = s is "0" or "0,0";
            fark[i].text = bos ? "" : (d > 0 ? "+" : "-") + s;
            fark[i].style.color = d > 0 == coguIyi ? Artti : Azaldi;
        }

        /// 0-100 km/sa süresinin yaklaşık hesabı.
        static float Est(Live l)
        {
            float v = 0, t = 0;
            int g = 0;
            while (v < 27.8f && t < 40)
            {
                float r = Mathf.Max(2200, v / .31f * l.gears[g] * l.final * 9.55f);
                if (r > l.redline && g < l.gears.Length - 1)
                {
                    g++;
                    t += l.shift;
                    continue;
                }

                float f = l.Torque(Mathf.Min(r, l.redline)) * (1 + l.BoostAt(r) * .8f * Mathf.Clamp01(t)) * l.gears[g] * l.final * .9f / .31f;
                float gr = l.muR * l.mass * 9.81f * (1 - l.frontW + .12f) * .92f;
                float a = (Mathf.Min(f, gr) - .6f * l.cda * v * v - l.mass * .14f) / (l.mass * 1.06f);
                v += a * .02f;
                t += .02f;
            }

            return t;
        }

        // ---- arabalar ----

        void CarsTab()
        {
            foreach (var s in CarSpec.All)
            {
                int fiyat = Ekonomi.ArabaFiyati(s.id);
                var c = G.data.cars.Find(q => q.id == s.id);
                bool secili = G.data.car == s.id;
                var k = E(secili ? "kart kart-secili" : "kart", list);
                var h = E("satir ara", k);
                L(s.title, "baslik", h);
                L(c.owned ? (secili ? "Seçili" : "Senin") : "", "soluk", h);
                L(s.desc, "soluk", k);
                var a = HalOf(s, c);
                L($"{a.l.Peak().hp:F0} bg   {a.l.Peak().nm:F0} Nm   {a.kg:F0} kg", "sb", k).style.marginTop = 6;
                var r = E("satir", k);
                r.style.marginTop = 6;
                if (!secili)
                    B(c.owned ? "Seç" : "İncele", () => ArabaGetir(s.id), r);
                if (!c.owned)
                    B($"Satın al  {M(fiyat)}", () =>
                    {
                        if (!G.Buy(fiyat, s.title))
                            return;
                        c.owned = true;
                        ArabaGetir(s.id);
                        G.Say(s.title + " artık senin");
                        G.Save();
                    }, r, G.data.money >= fiyat ? "al" : "pahali");
            }

            Tamir();
        }

        void ArabaGetir(string id)
        {
            G.data.car = id;
            G.Spawn();
            Bak(GarajKamera.Genel);
            G.phys.engineOn = false;
            G.phys.we = 0;
            Again();
        }

        void Tamir()
        {
            int rc = G.dmg ? G.dmg.RepairCost() : 0;
            if (rc <= 0)
                return;
            var k = E("kart", list);
            L("Tamir", "baslik", k);
            L("Kaporta, cam, motor ve ön düzen elden geçer.", "soluk", k);
            B($"Tamir et  {M(rc)}", () =>
            {
                if (!G.Buy(Mathf.Min(rc, G.data.money), "Tamir"))
                    return;
                G.dmg.Repair();
                G.Refresh();
                G.Save();
                Again();
            }, k, "al").style.alignSelf = Align.FlexStart;
            if (G.data.money < rc)
                L("Paran yetmiyorsa usta elindekine yapar.", "soluk", k);
        }

        bool Need()
        {
            if (G.Car.owned)
                return true;
            L("Bu arabayı henüz almadın. Parça ve boya için önce satın al.", "soluk", list);
            return false;
        }

        // ---- parçalar ----

        static int ParcaBakisi(int u) => u switch
        {
            Up.Engine or Up.Turbo => GarajKamera.Motor,
            Up.Exhaust or Up.Diff => GarajKamera.Arka,
            Up.Gearbox or Up.Weight => GarajKamera.Ic,
            Up.Susp => GarajKamera.Yan,
            _ => GarajKamera.Teker
        };

        void PartsTab()
        {
            if (!Need())
                return;
            for (int i = 0; i < Up.N; i++)
                ParcaKarti(i);
        }

        void ParcaKarti(int u)
        {
            var d = Up.Defs[u];
            int lv = G.Car.Kademe(u);
            var k = E(u == secParca ? "kart kart-secili tikla" : "kart tikla", list);
            void Sec()
            {
                secParca = u;
                Bak(ParcaBakisi(u));
                Again();
            }

            k.RegisterCallback<ClickEvent>(e =>
            {
                if (e.target is not Button)
                    Sec();
            });
            k.userData = (Action)Sec;
            var h = E("satir ara", k);
            L(d.title, "baslik", h).style.fontSize = 27;
            var sonra = lv < 3 ? Takilinca(u, lv + 1) : null;
            var kg = L(sonra == null ? "" : KiloFarki(Simdi(), sonra), "soluk", h);
            kg.style.fontSize = 19;
            kg.style.flexGrow = 1;
            kg.style.marginLeft = 12;
            Kademeler(h, lv);
            if (u == secParca)
                L(d.info, "soluk", k);
            bool hedef = Ekonomi.Hedef(G.Car) == u;
            if (lv >= 3)
            {
                L("Takılı: " + d.lv[3], "soluk", k);
                return;
            }

            int cost = Ekonomi.ParcaFiyati(u, lv + 1);
            var r = E("satir ara", k);
            r.style.marginTop = 2;
            var sol = E("", r);
            sol.style.flexShrink = 1;
            L(d.lv[lv + 1], "sb", sol).style.whiteSpace = WhiteSpace.Normal;
            L(Kazanc(u, Simdi(), sonra), "kazanc", sol);
            B(M(cost), () => ParcaAl(u, lv + 1, cost), r, G.data.money >= cost ? "al kartdugme" : "pahali kartdugme").style.flexShrink = 0;
            // Kolla ilk basış parçayı gösterir, ikincisi satın alır
            if (u == secParca)
                k.userData = (Action)(() => ParcaAl(u, lv + 1, cost));
            if (hedef)
                L("Hedefin bu", "vurgu sb", k);
            else if (u == secParca)
                B("Hedef yap", () =>
                {
                    G.Car.hedef = u;
                    G.Save();
                    Again();
                }, k, "kucuk").style.alignSelf = Align.FlexStart;
            k.RegisterCallback<PointerEnterEvent>(_ => Stats(sonra));
            k.RegisterCallback<PointerLeaveEvent>(_ => Stats());
        }

        static void Kademeler(VisualElement p, int lv)
        {
            var r = E("satir", p);
            for (int q = 1; q <= 3; q++)
                E(q <= lv ? "kademe kademe-dolu" : "kademe", r);
        }

        void ParcaAl(int u, int kademe, int cost)
        {
            if (!G.Buy(cost, Up.Defs[u].lv[kademe]))
                return;
            G.Car.up[u] = kademe;
            G.Car.hedef = -1;
            if (u == Up.Diff)
            {
                G.Car.tune[Tn.LockA] = new[]{.3f, .45f, .7f, .85f}[kademe];
                G.Car.tune[Tn.LockD] = new[]{.1f, .15f, .5f, .6f}[kademe];
            }

            G.Refresh();
            G.phys.engineOn = false;
            secParca = u;
            Bak(ParcaBakisi(u));
            Again();
        }

        /// Parçanın oyuncuya ne kazandırdığı, tek kısa satır.
        static string Kazanc(int u, Hal x, Hal y)
        {
            Live a = x.l, b = y.l;
            string Yuzde(float eski, float yeni) => $"%{(yeni / eski - 1) * 100:F0}";
            int bg = Mathf.RoundToInt(b.Peak().hp) - Mathf.RoundToInt(a.Peak().hp);
            return u switch
            {
                Up.Engine or Up.Turbo => $"+{bg} bg",
                Up.Exhaust => bg > 0 ? $"+{bg} bg, daha gür ses" : "daha gür ses",
                Up.Gearbox => $"vites {a.shift.ToString("F2", TR)} yerine {b.shift.ToString("F2", TR)} sn",
                Up.Diff => "yanlamada iki teker birlikte çeker",
                Up.Susp => b.kF > a.kF ? $"{Yuzde(a.kF, b.kF)} sert, ayar açılır" : "ayar açılır",
                Up.Brakes => $"{Yuzde(a.brakeF, b.brakeF)} güçlü fren",
                Up.Tyres => $"{Yuzde(a.muR, b.muR)} fazla tutunma",
                Up.Weight => $"ton başına {x.BgTon:F0} yerine {y.BgTon:F0} bg",
                _ => $"teker {a.maxSteer:F0}° yerine {b.maxSteer:F0}° döner"
            };
        }

        // ---- görünüm ----

        static readonly Color[] Paints = {new(.66f, .05f, .07f), new(.90f, .28f, .03f), new(.95f, .72f, .04f), new(.10f, .34f, .13f), new(.04f, .17f, .50f), new(.20f, .52f, .80f), new(.32f, .10f, .42f), new(.86f, .87f, .89f), new(.52f, .54f, .57f), new(.17f, .18f, .20f), new(.035f, .036f, .04f), new(.78f, .76f, .70f), new(.44f, .30f, .20f), new(.02f, .30f, .30f), new(.88f, .30f, .48f), new(.55f, .72f, .20f)};
        static readonly Color[] RimCols = {new(.77f, .78f, .80f), new(.05f, .05f, .055f), new(.93f, .93f, .92f), new(.62f, .43f, .16f), new(.42f, .30f, .20f), new(.70f, .05f, .06f), new(.26f, .27f, .29f), new(.10f, .24f, .60f)};
        void Swatch(Color[] cs, Color cur, Action<Color> a)
        {
            var r = E("satir sar", list);
            foreach (var c in cs)
            {
                var cc = c;
                var b = B("", () =>
                {
                    a(cc);
                    G.Refresh();
                    G.phys.engineOn = false;
                    Again();
                }, r, "kutu");
                b.style.backgroundColor = c;
                if (((Vector4)(c - cur)).sqrMagnitude < 1e-4f)
                    b.AddToClassList("kutu-secili");
            }
        }

        void Pick(string title, string[] n, int cur, Action<int> a, int[] cost = null, string key = null, int foc = -1, bool agir = false)
        {
            L(title, "grup", list);
            var r = E("satir sar", list);
            for (int i = 0; i < n.Length; i++)
            {
                int k = i;
                bool own = cost == null || cost[i] == 0 || G.Owns(key + i);
                var b = B(n[i] + (agir && i != cur ? KiloEki(() => a(k)) : "") + (own ? "" : "  " + M(cost[i])), () =>
                {
                    if (!own)
                    {
                        if (!G.Buy(cost[k], n[k]))
                            return;
                        G.Own(key + k);
                    }

                    a(k);
                    G.Refresh();
                    G.phys.engineOn = false;
                    if (foc >= 0)
                        Bak(foc);
                    Again();
                }, r, i == cur ? "secili" : "");
                if (i != cur && agir)
                    Onizle(b, () => a(k));
            }
        }

        /// Fare düğmenin üstündeyken kartta takılınca olacak hâli gösterir.
        void Onizle(VisualElement e, Action degis)
        {
            e.RegisterCallback<PointerEnterEvent>(_ => Stats(Olsa(degis)));
            e.RegisterCallback<PointerLeaveEvent>(_ => Stats());
        }

        void Part(string n, int cost, string key, Func<bool> get, Action<bool> set, VisualElement r, int foc)
        {
            bool own = G.Owns(key);
            var b = B(n + (get() ? "" : KiloEki(() => set(true))) + (own ? "" : "  " + M(cost)), () =>
            {
                if (!own)
                {
                    if (!G.Buy(cost, n))
                        return;
                    G.Own(key);
                }

                set(!get());
                G.Refresh();
                G.phys.engineOn = false;
                Bak(foc);
                Again();
            }, r, get() ? "secili" : "");
            Onizle(b, () => set(!get()));
        }

        void LookTab()
        {
            if (!Need())
                return;
            var c = G.Car;
            L("Boya", "grup", list);
            Swatch(Paints, c.paint, q =>
            {
                c.paint = q;
                Bak(0);
            });
            Pick("Boya türü", CarVisual.Finish, c.finish, k => c.finish = k, new[]{0, 0, 1200, 1500, 4000}, "fin", 0);
            Pick("Jant", CarVisual.RimNames, c.rim, k =>
            {
                c.rim = k;
                if (k > 0 && c.rimR < .20f)
                    c.rimR = .20f;
            }, new[]{0, 1400, 2600, 3200}, "rim", 3, true);
            L("Jant rengi", "grup", list);
            Swatch(RimCols, c.rimCol, q =>
            {
                c.rimCol = q;
                Bak(3);
            });
            Sld("Jant çapı", c.rimR, .165f, .232f, v => $"{Mathf.RoundToInt(v * 2 / .0254f * .92f)}\"", v =>
            {
                c.rimR = v;
                G.vis.Apply(CarSpec.Get(c.id), c);
            }, true);
            L("Gövde kiti", "grup", list);
            var r = E("satir sar", list);
            Part("Ön lip", 800, "lip", () => c.lip, v => c.lip = v, r, 1);
            Part("Marşpiyel", 900, "skirt", () => c.skirt, v => c.skirt = v, r, 0);
            Part("Difüzör", 700, "dif", () => c.diffuser, v => c.diffuser = v, r, 2);
            Part("Çamurluk kabartma", 2600, "flr", () => c.flares, v => c.flares = v, r, 0);
            Part("Kaput ızgarası", 1100, "vnt", () => c.vents, v => c.vents = v, r, 1);
            Part("Cam bandı", 150, "str", () => c.strip, v => c.strip = v, r, 1);
            Pick("Arka kanat", new[]{"Yok", "Ördek kuyruğu", "Yarış kanadı"}, c.rear, k => c.rear = k, new[]{0, 600, 2200}, "rear", 2, true);
            Sld("Cam filmi", c.tint, 0, 1, v => $"%{v * 100:F0}", v =>
            {
                c.tint = v;
                G.vis.Apply(CarSpec.Get(c.id), c);
            }, true);
            Pick("Alt neon", new[]{"Yok", "Mavi", "Mor", "Yeşil", "Kırmızı", "Turkuaz"}, c.neon, k => c.neon = k, new[]{0, 900, 900, 900, 900, 900}, "neon", 0, true);
            Pick("Koltuk", new[]{"Fabrika", "Yarış koltuğu"}, c.seat, k => c.seat = k, new[]{0, 1200}, "seat", 5, true);
            Pick("Direksiyon", new[]{"Fabrika", "Spor, üç kollu"}, c.wheel, k => c.wheel = k, new[]{0, 600}, "whl", 5, true);
            L("İç donanım", "grup", list);
            r = E("satir sar", list);
            Part("Takla kafesi", 1800, "cage", () => c.cage, v => c.cage = v, r, 5);
            Part("Turbo saati", 350, "gau", () => c.gauge, v => c.gauge = v, r, 5);
        }

        Slider Sld(string n, float v, float a, float b, Func<float, string> f, Action<float> set, bool on, string info = null)
        {
            var k = E("", list);
            k.style.marginBottom = 8;
            k.style.marginTop = 4;
            var h = E("satir ara", k);
            L(n, "sb", h);
            var val = L(f(v), "sb", h);
            var s = new Slider(a, b)
            {value = v, focusable = false};
            k.Add(s);
            s.SetEnabled(on);
            s.RegisterValueChangedCallback(e =>
            {
                set(e.newValue);
                val.text = f(e.newValue);
            });
            if (info != null)
                L(info, "soluk", k).style.fontSize = 16;
            return s;
        }

        // ---- ayar ----

        /// Ayarın sonucu en iyi nereden görünüyorsa kamera oraya döner; -1 ise olduğu yerde kalır.
        static int AyarBakisi(int t) => t switch
        {
            <= Tn.AR => GarajKamera.Yan,
            <= Tn.PR => GarajKamera.Teker,
            Tn.Boost => GarajKamera.Motor,
            _ => -1
        };

        void TuneTab()
        {
            if (!Need())
                return;
            var c = G.Car;
            var s = CarSpec.Get(c.id);
            var pr = E("satir sar", list);
            HazirAyar("Drift ayarı", () => Drift(c), pr);
            HazirAyar("Yol ayarı", () => Road(c), pr);
            HazirAyar("Fabrikaya dön", () => c.tune = CarSave.New(s).tune, pr);
            string g = "";
            for (int i = 0; i < Tn.N; i++)
            {
                if (Tn.Defs[i].group != g)
                {
                    g = Tn.Defs[i].group;
                    L(g, "grup", list);
                }

                if (c.Unlocked(i))
                    AyarKaydirici(i, c);
                else
                    KilitliAyar(i);
            }
        }

        void HazirAyar(string ad, Action yap, VisualElement p) => B(ad, () =>
        {
            yap();
            G.Refresh();
            G.phys.engineOn = false;
            BakGerekirse(GarajKamera.Yan);
            Again();
        }, p);

        /// Açık ayar listesindeki kaydırıcılar: ayar başka yoldan değişince onlar da yerine gelsin.
        readonly Dictionary<int, Slider> kaydirici = new();

        void AyarKaydirici(int t, CarSave c)
        {
            var d = Tn.Defs[t];
            kaydirici[t] = Sld(d.title, c.tune[t], d.min, d.max, v => AyarYazi(t, v, d, c), v => AyarDegis(t, v), true, d.info);
        }

        /// Ayarı arabaya hemen uygular: araba gözünün önünde alçalır, eğri ve sayılar değişir.
        public void AyarDegis(int t, float v)
        {
            if (kaydirici.TryGetValue(t, out var kay) && !Mathf.Approximately(kay.value, v))
            {
                kay.value = v; // kaydırıcı buraya yeniden gelir
                return;
            }

            var c = G.Car;
            var m = G.vis.meta;
            c.tune[t] = v;
            G.phys.Setup(CarSpec.Get(c.id), c, G.data.real, m.axF, m.axR, m.tyreR, m.track);
            G.phys.engineOn = false;
            G.phys.rb.WakeUp();
            int b = AyarBakisi(t);
            if (b >= 0)
                BakGerekirse(b);
            Stats();
        }

        void KilitliAyar(int t)
        {
            var d = Tn.Defs[t];
            var r = E("satir ara", list);
            r.style.marginTop = 5;
            L(d.title, "soluk", r);
            L(t == Tn.Boost ? "Turbo gerekir" : Up.Defs[d.up].lv[Mathf.Clamp(d.lv, 1, 3)] + " gerekir", "soluk", r).style.fontSize = 18;
        }

        static string AyarYazi(int k, float v, Tn.Def d, CarSave c)
        {
            if (k == Tn.Boost)
                return Mathf.Lerp(.2f, c.MaxBoost, Mathf.InverseLerp(.2f, 1, v)).ToString("F2", TR) + " bar";
            string sayi = (v * d.scale).ToString("F" + d.dec, TR);
            return d.unit == "%" ? "%" + sayi : d.unit == "" ? sayi : sayi + " " + d.unit;
        }

        static void Set(CarSave c, params (int, float)[] a)
        {
            foreach (var(k, v)in a)
                if (c.Unlocked(k))
                    c.tune[k] = v;
        }

        static void Drift(CarSave c) => Set(c, (Tn.HF, -.045f), (Tn.HR, -.035f), (Tn.SF, 1.7f), (Tn.SR, 1.25f), (Tn.AF, 1.6f), (Tn.AR, 1.1f), (Tn.CF, -4.5f), (Tn.CR, -1f), (Tn.Toe, -.3f), (Tn.PF, 2.2f), (Tn.PR, 2.7f), (Tn.LockA, .92f), (Tn.LockD, .75f), (Tn.Bias, .6f), (Tn.Lock, 1));
        static void Road(CarSave c) => Set(c, (Tn.HF, -.03f), (Tn.HR, -.025f), (Tn.SF, 1.35f), (Tn.SR, 1.3f), (Tn.AF, 1.3f), (Tn.AR, .9f), (Tn.CF, -2f), (Tn.CR, -1.4f), (Tn.Toe, 0), (Tn.PF, 2.2f), (Tn.PR, 2.2f), (Tn.LockA, .35f), (Tn.LockD, .2f), (Tn.Bias, .64f), (Tn.Lock, .85f));
    }
}
