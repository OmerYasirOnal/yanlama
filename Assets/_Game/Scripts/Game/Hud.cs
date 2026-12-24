using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Yanlama
{
    /// Bütün arayüz: sürüş göstergeleri, garaj, ayarlar, duraklatma, yardım.
    public class Hud : MonoBehaviour
    {
        public UIDocument doc;
        VisualElement root, hud, gar, pau, help, map, dot, left, right;
        Gauge gauge;
        Label gear, spd, money, money2, dScore, dInfo, bank, toast, next, abs, tcs, lim, eng, trip, warn;
        VisualElement nextBar, tyres;
        ScrollView list;
        readonly VisualElement[] ty = new VisualElement[4];
        int tab;
        readonly Dictionary<int, Button> tabs = new();
        static readonly CultureInfo TR = new("tr-TR");
        Game G => Game.I;
        PowerGraph graph;
        Label stats;
        public bool HelpOpen => help != null && help.style.display == DisplayStyle.Flex;
        public bool PointerOver { get; private set; }

        static string M(float v) => v.ToString("N0", TR) + " ₺";
        static VisualElement E(string cls, VisualElement p = null)
        {
            var e = new VisualElement();
            foreach (var c in cls.Split(' '))
                if (c != "")
                    e.AddToClassList(c);
            p?.Add(e);
            return e;
        }

        static Label L(string t, string cls, VisualElement p)
        {
            var l = new Label(t);
            foreach (var c in cls.Split(' '))
                if (c != "")
                    l.AddToClassList(c);
            p.Add(l);
            return l;
        }

        static Button B(string t, Action a, VisualElement p, string cls = "")
        {
            var b = new Button(a)
            {text = t, focusable = false};
            foreach (var c in cls.Split(' '))
                if (c != "")
                    b.AddToClassList(c);
            p.Add(b);
            return b;
        }

        static void Show(VisualElement e, bool v)
        {
            if (e != null)
                e.style.display = v ? DisplayStyle.Flex : DisplayStyle.None;
        }

        static VisualElement Abs(VisualElement e, float? l = null, float? t = null, float? r = null, float? b = null)
        {
            e.style.position = Position.Absolute;
            if (l != null)
                e.style.left = l.Value;
            if (t != null)
                e.style.top = t.Value;
            if (r != null)
                e.style.right = r.Value;
            if (b != null)
                e.style.bottom = b.Value;
            return e;
        }

        void OnEnable()
        {
            doc = GetComponent<UIDocument>();
            root = doc.rootVisualElement;
            root.Clear();
            root.styleSheets.Add(Resources.Load<StyleSheet>("UI/stil"));
            root.AddToClassList("kok");
            root.pickingMode = PickingMode.Ignore;
            Hudd();
            GarageUi();
            PauseUi();
            HelpUi();
            toast = L("", "kalin golge", root);
            Abs(toast, 0, null, 0, 250);
            toast.style.unityTextAlign = TextAnchor.MiddleCenter;
            toast.style.fontSize = 30;
            toast.pickingMode = PickingMode.Ignore;
            Mode();
        }

        public void Mode()
        {
            if (hud == null || !G)
                return;
            Show(hud, !G.inGarage);
            Show(gar, G.inGarage);
            Show(pau, G.paused && !G.inGarage);
            if (G.inGarage)
                Tab(tab);
            if (G.paused)
                PauseFill();
        }

        void Hudd()
        {
            hud = E("", root);
            hud.style.flexGrow = 1;
            hud.pickingMode = PickingMode.Ignore;
            var g = E("", hud);
            Abs(g, null, null, 26, 20);
            gauge = new Gauge();
            g.Add(gauge);
            gear = L("1", "kara golge", g);
            Abs(gear, 0, 84, 0);
            gear.style.fontSize = 96;
            gear.style.unityTextAlign = TextAnchor.MiddleCenter;
            spd = L("0", "kalin golge", g);
            Abs(spd, 120, 226);
            spd.style.width = 130;
            spd.style.fontSize = 66;
            spd.style.unityTextAlign = TextAnchor.MiddleRight;
            var kh = L("km/sa", "soluk", g);
            Abs(kh, 256, 266);
            var sg = E("satir", g);
            Abs(sg, 40, 306);
            abs = L("ABS", "isaret sb", sg);
            tcs = L("ÇEKİŞ", "isaret sb", sg);
            lim = L("KESİCİ", "isaret sb", sg);
            eng = L("MOTOR", "isaret sb", sg);
            var tl = E("", hud);
            Abs(tl, 30, 24);
            money = L("", "kalin golge", tl);
            money.style.fontSize = 42;
            next = L("", "sb golge", tl);
            next.style.fontSize = 19;
            var nb = E("cubuk", tl);
            nb.style.width = 250;
            nb.style.marginTop = 4;
            nextBar = E("cubuk-ic", nb);
            var tc = E("", hud);
            Abs(tc, 0, 30, 0);
            tc.style.alignItems = Align.Center;
            tc.pickingMode = PickingMode.Ignore;
            dScore = L("", "kara golge", tc);
            dScore.style.fontSize = 84;
            dInfo = L("", "kalin golge vurgu", tc);
            dInfo.style.fontSize = 32;
            bank = L("", "kalin golge", tc);
            bank.style.fontSize = 34;
            warn = L("", "kalin golge", tc);
            warn.style.fontSize = 26;
            warn.style.color = new Color(1, .35f, .25f);
            var mp = E("", hud);
            Abs(mp, 30, null, null, 26);
            mp.style.width = mp.style.height = 210;
            mp.style.overflow = Overflow.Hidden;
            mp.style.borderTopLeftRadius = mp.style.borderTopRightRadius = mp.style.borderBottomLeftRadius = mp.style.borderBottomRightRadius = 105;
            mp.style.backgroundColor = new Color(.06f, .065f, .075f, .82f);
            map = E("", mp);
            map.style.position = Position.Absolute;
            map.style.width = map.style.height = 1250;
            map.style.backgroundImage = Resources.Load<Texture2D>("UI/harita");
            map.style.opacity = .92f;
            dot = new VisualElement();
            mp.Add(dot);
            Abs(dot, 93, 91);
            dot.style.width = 24;
            dot.style.height = 28;
            dot.generateVisualContent += c =>
            {
                var p = c.painter2D;
                p.fillColor = new Color(1, .42f, .17f);
                p.strokeColor = Color.white;
                p.lineWidth = 2;
                p.BeginPath();
                p.MoveTo(new Vector2(12, 1));
                p.LineTo(new Vector2(22, 26));
                p.LineTo(new Vector2(12, 20));
                p.LineTo(new Vector2(2, 26));
                p.ClosePath();
                p.Fill();
                p.Stroke();
            };
            tyres = E("", hud);
            Abs(tyres, 262, null, null, 34);
            tyres.style.width = 92;
            tyres.style.height = 128;
            for (int i = 0; i < 4; i++)
            {
                ty[i] = E("", tyres);
                Abs(ty[i], i % 2 == 0 ? 8 : 56, i < 2 ? 0 : 74);
                ty[i].style.width = 26;
                ty[i].style.height = 50;
                ty[i].style.borderTopLeftRadius = ty[i].style.borderTopRightRadius = ty[i].style.borderBottomLeftRadius = ty[i].style.borderBottomRightRadius = 6;
            }

            trip = L("", "soluk golge", hud);
            Abs(trip, null, 30, 34);
            foreach (var e in hud.Query().ToList())
                e.pickingMode = PickingMode.Ignore;
        }

        static readonly string[] Tabs = {"Arabalar", "Parçalar", "Görünüm", "Ayar", "Oyun"};
        void GarageUi()
        {
            gar = E("", root);
            gar.style.flexGrow = 1;
            gar.pickingMode = PickingMode.Ignore;
            left = E("panel", gar);
            Abs(left, 26, 24, null, 24);
            left.style.width = 500;
            var top = E("satir ara", left);
            L("YANLAMA", "kara", top).style.fontSize = 46;
            money2 = L("", "kalin vurgu", top);
            money2.style.fontSize = 32;
            var tb = E("satir sar", left);
            tb.style.marginTop = 8;
            tb.style.marginBottom = 8;
            for (int i = 0; i < Tabs.Length; i++)
            {
                int k = i;
                tabs[i] = B(Tabs[i], () => Tab(k), tb);
                tabs[i].style.paddingLeft = tabs[i].style.paddingRight = 13;
            }

            list = new ScrollView(ScrollViewMode.Vertical);
            left.Add(list);
            right = E("panel", gar);
            Abs(right, null, 24, 26);
            right.style.width = 350;
            stats = L("", "", right);
            stats.enableRichText = true;
            graph = new PowerGraph();
            right.Add(graph);
            var gl = L("<color=#FF6A2B>■</color> güç   <color=#9EA8B8>■</color> tork   (devir x1000)", "soluk", right);
            gl.style.fontSize = 16;
            var bt = E("satir", gar);
            Abs(bt, null, null, 26, 26);
            B("Drift alanı", () => G.ToCity(true), bt).style.fontSize = 26;
            B("SÜR", () =>
            {
                if (!G.Car.owned)
                {
                    G.Say("Önce arabayı satın al");
                    return;
                }

                G.ToCity();
            }, bt, "ana");
            foreach (var p in new[]{left, right, bt})
            {
                p.RegisterCallback<PointerEnterEvent>(_ => PointerOver = true);
                p.RegisterCallback<PointerLeaveEvent>(_ => PointerOver = false);
            }
        }

        float sc;
        void Tab(int k)
        {
            sc = k == tab ? list.scrollOffset.y : 0;
            tab = k;
            foreach (var kv in tabs)
                kv.Value.EnableInClassList("secili", kv.Key == k);
            list.Clear();
            switch (k)
            {
                case 0:
                    CarsTab();
                    break;
                case 1:
                    PartsTab();
                    break;
                case 2:
                    LookTab();
                    break;
                case 3:
                    TuneTab();
                    break;
                case 4:
                    OptTab(list);
                    break;
            }

            list.schedule.Execute(() => list.scrollOffset = new Vector2(0, sc)).StartingIn(20);
            Stats();
        }

        void Again() => Tab(tab);
        void Stats()
        {
            if (!G || !G.vis)
                return;
            money2.text = M(G.data.money);
            var c = G.Car;
            var s = CarSpec.Get(c.id);
            var l = Live.From(s, c);
            var pk = l.Peak();
            float t100 = Est(l);
            stats.text = $"<size=34><b>{s.title}</b></size>\n<color=#9EA0A4><size=18>{s.desc}</size></color>\n\n<size=44><b>{pk.hp:F0}</b></size> bg   <size=44><b>{pk.nm:F0}</b></size> Nm   <size=44><b>{l.mass:F0}</b></size> kg\n<size=20>0-100 yaklaşık {t100.ToString("F1", TR)} sn   {(l.turbo ? $"turbo {l.boostMax.ToString("F1", TR)} bar" : "atmosferik")}\n{(c.odo / 1000).ToString("N1", TR)} km   en iyi yanlama {c.bestDrift.ToString("N0", TR)}</size>";
            stats.style.whiteSpace = WhiteSpace.Normal;
            graph.Set(l);
        }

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

        void CarsTab()
        {
            foreach (var s in CarSpec.All)
            {
                var c = G.data.cars.Find(q => q.id == s.id);
                var k = E("kart", list);
                var h = E("satir ara", k);
                L(s.title, "baslik", h);
                L(c.owned ? (G.data.car == s.id ? "Seçili" : "Senin") : M(s.price), "sb vurgu", h);
                L(s.desc, "soluk", k);
                var pk = Live.From(s, c).Peak();
                L($"{pk.hp:F0} bg   {pk.nm:F0} Nm   {Live.From(s, c).mass:F0} kg   arkadan itiş", "sb", k).style.marginTop = 6;
                var r = E("satir", k);
                r.style.marginTop = 6;
                if (G.data.car != s.id)
                    B(c.owned ? "Seç" : "İncele", () =>
                    {
                        G.data.car = s.id;
                        G.Spawn();
                        G.cams.Focus(0);
                        G.phys.engineOn = false;
                        G.phys.we = 0;
                        Again();
                    }, r);
                if (!c.owned)
                    B($"Satın al  {M(s.price)}", () =>
                    {
                        if (!G.Buy(s.price, s.title))
                            return;
                        c.owned = true;
                        G.data.car = s.id;
                        G.Spawn();
                        G.phys.engineOn = false;
                        G.phys.we = 0;
                        G.Say(s.title + " artık senin");
                        G.Save();
                        Again();
                    }, r, G.data.money >= s.price ? "secili" : "");
            }

            int rc = G.dmg ? G.dmg.RepairCost() : 0;
            if (rc > 0)
            {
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
                }, k, "secili");
                if (G.data.money < rc)
                    L("Paran yetmiyorsa usta elindekine yapar.", "soluk", k);
            }
        }

        bool Need()
        {
            if (G.Car.owned)
                return true;
            L("Bu arabayı henüz almadın. Parça ve boya için önce satın al.", "soluk", list);
            return false;
        }

        void PartsTab()
        {
            if (!Need())
                return;
            for (int i = 0; i < Up.N; i++)
            {
                int u = i;
                var d = Up.Defs[i];
                int lv = G.Car.up[i];
                var k = E("kart", list);
                var h = E("satir ara", k);
                L(d.title, "baslik", h).style.fontSize = 28;
                var pips = E("satir", h);
                for (int q = 1; q <= 3; q++)
                {
                    var b = E("", pips);
                    b.style.width = 26;
                    b.style.height = 7;
                    b.style.marginLeft = 4;
                    b.style.borderTopLeftRadius = b.style.borderBottomRightRadius = 3;
                    b.style.backgroundColor = q <= lv ? new Color(1, .42f, .17f) : new Color(1, 1, 1, .16f);
                }

                L(d.info, "soluk", k);
                L("Takılı: " + d.lv[lv], "sb", k).style.marginTop = 4;
                if (lv < 3)
                {
                    int cost = d.cost[lv + 1];
                    var before = Live.From(CarSpec.Get(G.Car.id), G.Car).Peak();
                    G.Car.up[u]++;
                    var after = Live.From(CarSpec.Get(G.Car.id), G.Car).Peak();
                    G.Car.up[u]--;
                    int dh = Mathf.RoundToInt(after.hp - before.hp);
                    var b = B($"{d.lv[lv + 1]}{(dh > 0 ? $"  (+{dh} bg)" : "")}   {M(cost)}", () =>
                    {
                        if (!G.Buy(cost, d.lv[lv + 1]))
                            return;
                        G.Car.up[u]++;
                        if (u == Up.Susp && lv == 0)
                        {
                        }

                        if (u == Up.Diff)
                        {
                            G.Car.tune[Tn.LockA] = new[]{.3f, .45f, .7f, .85f}[lv + 1];
                            G.Car.tune[Tn.LockD] = new[]{.1f, .15f, .5f, .6f}[lv + 1];
                        }

                        G.Refresh();
                        G.phys.engineOn = false;
                        G.cams.Focus(u is Up.Engine or Up.Turbo or Up.Exhaust ? 4 : u is Up.Brakes or Up.Tyres or Up.Susp ? 3 : 0);
                        Again();
                    }, k, G.data.money >= cost ? "secili" : "");
                    b.style.alignSelf = Align.FlexStart;
                    b.style.marginTop = 6;
                }
            }
        }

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

        void Pick(string title, string[] n, int cur, Action<int> a, int[] cost = null, string key = null, int foc = -1)
        {
            L(title, "grup", list);
            var r = E("satir sar", list);
            for (int i = 0; i < n.Length; i++)
            {
                int k = i;
                bool own = cost == null || cost[i] == 0 || G.Owns(key + i);
                B(n[i] + (own ? "" : "  " + M(cost[i])), () =>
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
                        G.cams.Focus(foc);
                    Again();
                }, r, i == cur ? "secili" : "");
            }
        }

        void Part(string n, int cost, string key, Func<bool> get, Action<bool> set, VisualElement r, int foc)
        {
            bool own = G.Owns(key);
            B(n + (own ? "" : "  " + M(cost)), () =>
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
                G.cams.Focus(foc);
                Again();
            }, r, get() ? "secili" : "");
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
                G.cams.Focus(0);
            });
            Pick("Boya türü", CarVisual.Finish, c.finish, k => c.finish = k, new[]{0, 0, 1200, 1500, 4000}, "fin", 0);
            Pick("Jant", CarVisual.RimNames, c.rim, k =>
            {
                c.rim = k;
                if (k > 0 && c.rimR < .20f)
                    c.rimR = .20f;
            }, new[]{0, 1400, 2600, 3200}, "rim", 3);
            L("Jant rengi", "grup", list);
            Swatch(RimCols, c.rimCol, q =>
            {
                c.rimCol = q;
                G.cams.Focus(3);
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
            Pick("Arka kanat", new[]{"Yok", "Ördek kuyruğu", "Yarış kanadı"}, c.rear, k => c.rear = k, new[]{0, 600, 2200}, "rear", 2);
            Sld("Cam filmi", c.tint, 0, 1, v => $"%{v * 100:F0}", v =>
            {
                c.tint = v;
                G.vis.Apply(CarSpec.Get(c.id), c);
            }, true);
            Pick("Alt neon", new[]{"Yok", "Mavi", "Mor", "Yeşil", "Kırmızı", "Turkuaz"}, c.neon, k => c.neon = k, new[]{0, 900, 900, 900, 900, 900}, "neon", 0);
            Pick("Koltuk", new[]{"Fabrika", "Yarış koltuğu"}, c.seat, k => c.seat = k, new[]{0, 1200}, "seat", 5);
            Pick("Direksiyon", new[]{"Fabrika", "Spor, üç kollu"}, c.wheel, k => c.wheel = k, new[]{0, 600}, "whl", 5);
            L("İç donanım", "grup", list);
            r = E("satir sar", list);
            Part("Takla kafesi", 1800, "cage", () => c.cage, v => c.cage = v, r, 5);
            Part("Turbo saati", 350, "gau", () => c.gauge, v => c.gauge = v, r, 5);
            L("Bakış", "grup", list);
            r = E("satir sar", list);
            string[] fn = {"Genel", "Ön", "Arka", "Teker", "Motor", "İçerisi"};
            for (int i = 0; i < 6; i++)
            {
                int k = i;
                B(fn[i], () => G.cams.Focus(k), r);
            }
        }

        Slider Sld(string n, float v, float a, float b, Func<float, string> f, Action<float> set, bool on, string info = null)
        {
            var k = E("", list);
            k.style.marginBottom = 8;
            k.style.marginTop = 4;
            var h = E("satir ara", k);
            L(n, "sb", h);
            var val = L(f(v), "sb vurgu", h);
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

        void TuneTab()
        {
            if (!Need())
                return;
            var c = G.Car;
            var s = CarSpec.Get(c.id);
            L("Kilitli ayarlar ilgili parçayı takınca açılır.", "soluk", list);
            var pr = E("satir sar", list);
            B("Drift ayarı", () =>
            {
                Drift(c);
                G.Refresh();
                G.phys.engineOn = false;
                Again();
            }, pr);
            B("Yol ayarı", () =>
            {
                Road(c);
                G.Refresh();
                G.phys.engineOn = false;
                Again();
            }, pr);
            B("Fabrikaya dön", () =>
            {
                c.tune = CarSave.New(s).tune;
                G.Refresh();
                G.phys.engineOn = false;
                Again();
            }, pr);
            string g = "";
            for (int i = 0; i < Tn.N; i++)
            {
                int k = i;
                var d = Tn.Defs[i];
                if (d.group != g)
                {
                    g = d.group;
                    L(g, "grup", list);
                }

                bool on = c.Unlocked(i);
                string need = on ? d.info : d.up >= 0 ? (i == Tn.Boost ? "Turbo gerekir." : $"{Up.Defs[d.up].title}: {Up.Defs[d.up].lv[Mathf.Clamp(d.lv, 1, 3)]} gerekir.") : d.info;
                string F(float v) => i2(k, v, d, c);
                Sld(d.title, c.tune[i], d.min, d.max, F, v =>
                {
                    c.tune[k] = v;
                    G.phys.Setup(s, c, G.data.real, G.vis.meta.axF, G.vis.meta.axR, G.vis.meta.tyreR, G.vis.meta.track);
                    G.phys.engineOn = false;
                    if (k is Tn.HF or Tn.HR)
                        G.phys.rb.WakeUp();
                    Stats();
                }, on, need);
            }
        }

        static string i2(int k, float v, Tn.Def d, CarSave c) => k == Tn.Boost ? Mathf.Lerp(.2f, c.MaxBoost, Mathf.InverseLerp(.2f, 1, v)).ToString("F2", TR) + " bar" : (d.unit == "%" ? "%" : "") + (v * d.scale).ToString("F" + d.dec, TR) + (d.unit is "" or "%" ? "" : " " + d.unit);
        static void Set(CarSave c, params (int, float)[] a)
        {
            foreach (var(k, v)in a)
                if (c.Unlocked(k))
                    c.tune[k] = v;
        }

        static void Drift(CarSave c) => Set(c, (Tn.HF, -.045f), (Tn.HR, -.035f), (Tn.SF, 1.7f), (Tn.SR, 1.25f), (Tn.AF, 1.6f), (Tn.AR, 1.1f), (Tn.CF, -4.5f), (Tn.CR, -1f), (Tn.Toe, -.3f), (Tn.PF, 2.2f), (Tn.PR, 2.7f), (Tn.LockA, .92f), (Tn.LockD, .75f), (Tn.Bias, .6f), (Tn.Lock, 1));
        static void Road(CarSave c) => Set(c, (Tn.HF, -.03f), (Tn.HR, -.025f), (Tn.SF, 1.35f), (Tn.SR, 1.3f), (Tn.AF, 1.3f), (Tn.AR, .9f), (Tn.CF, -2f), (Tn.CR, -1.4f), (Tn.Toe, 0), (Tn.PF, 2.2f), (Tn.PR, 2.2f), (Tn.LockA, .35f), (Tn.LockD, .2f), (Tn.Bias, .64f), (Tn.Lock, .85f));
        void Rows(VisualElement p, string title, string[] n, int cur, Action<int> a, Action again)
        {
            L(title, "grup", p);
            var r = E("satir sar", p);
            for (int i = 0; i < n.Length; i++)
            {
                int k = i;
                B(n[i], () =>
                {
                    a(k);
                    again();
                }, r, i == cur ? "secili" : "");
            }
        }

        void OptTab(VisualElement p)
        {
            Action ag = p == list ? Again : PauseFill;
            var r = G.data.real;
            Rows(p, "Gerçekçilik", Realism.Names, r.level, k =>
            {
                G.data.real = Realism.Preset(k);
                G.phys.real = G.data.real;
                G.Save();
            }, ag);
            L(r.level switch
            {
                0 => "Bol tutunma, çekiş kontrolü, otomatik vites. Kaydır, eğlen.",
                1 => "Gerçek tutunma. Yanlamada direksiyon sana az yardım eder.",
                _ => "Yardım yok. Düz vites, lastik ısısı, motor stop edebilir."
            }, "soluk", p);
            var o = E("satir sar", p);
            void Tg(string n, Func<bool> g, Action<bool> s) => B(n, () =>
            {
                s(!g());
                G.phys.real = r;
                G.Save();
                ag();
            }, o, g() ? "secili" : "");
            Tg("ABS", () => r.abs, v => r.abs = v);
            Tg("Çekiş kontrolü", () => r.tcs, v => r.tcs = v);
            Tg("Ters direksiyon yardımı", () => r.counter, v => r.counter = v);
            Tg("Otomatik vites", () => r.autoGear, v => r.autoGear = v);
            Tg("Otomatik debriyaj", () => r.autoClutch, v => r.autoClutch = v);
            Tg("Lastik ısısı", () => r.tyreHeat, v => r.tyreHeat = v);
            Tg("Mekanik hasar", () => r.mechDamage, v => r.mechDamage = v);
            Tg("Motor stop eder", () => r.stall, v => r.stall = v);
            Rows(p, "Günün saati", G.env.presets.Select(q => q.title).ToArray(), G.data.tod, k =>
            {
                G.SetTod(k);
                G.Save();
            }, ag);
            Rows(p, "Görüntü", Render.Names, G.data.quality, k =>
            {
                G.Quality(k);
                G.Save();
            }, ag);
            Rows(p, "Kamera", Cams.Names, G.data.cam, k =>
            {
                G.data.cam = k;
                G.cams.mode = k;
            }, ag);
            Rows(p, "Ses", new[]{"Kapalı", "Kısık", "Orta", "Açık"}, G.data.volume < .05f ? 0 : G.data.volume < .45f ? 1 : G.data.volume < .85f ? 2 : 3, k =>
            {
                G.data.volume = new[]{0, .35f, .7f, 1f}[k];
                G.aud.volume = G.data.volume;
                G.Save();
            }, ag);
            var o2 = E("satir sar", p);
            o2.style.marginTop = 10;
            B("Dikiz aynası", () =>
            {
                G.data.mirror = !G.data.mirror;
                ag();
            }, o2, G.data.mirror ? "secili" : "");
            B("Tuşlar", () => Help(true), o2);
            B("Oyundan çık", () =>
            {
                G.Save();
                Application.Quit();
            }, o2);
        }

        ScrollView pl;
        void PauseUi()
        {
            pau = E("", root);
            Abs(pau, 0, 0, 0, 0);
            pau.style.backgroundColor = new Color(0, 0, 0, .45f);
            pau.style.alignItems = Align.Center;
            pau.style.justifyContent = Justify.Center;
            var p = E("panel", pau);
            p.style.width = 620;
            p.style.maxHeight = Length.Percent(92);
            L("Mola", "baslik", p);
            var r = E("satir", p);
            r.style.marginTop = 8;
            B("Devam", () => G.Pause(false), r, "secili");
            B("Garaja dön", () =>
            {
                AudioListener.pause = Game.Test;
                G.ToGarage();
            }, r);
            B("Arabayı düzelt", () =>
            {
                G.Pause(false);
                G.ResetCar();
            }, r);
            pl = new ScrollView();
            p.Add(pl);
            Show(pau, false);
        }

        void PauseFill()
        {
            var y = pl.scrollOffset;
            pl.Clear();
            OptTab(pl);
            pl.schedule.Execute(() => pl.scrollOffset = y).StartingIn(20);
        }

        void HelpUi()
        {
            help = E("", root);
            Abs(help, 0, 0, 0, 0);
            help.style.alignItems = Align.Center;
            help.style.justifyContent = Justify.Center;
            help.style.backgroundColor = new Color(0, 0, 0, .35f);
            var p = E("panel", help);
            p.style.width = 860;
            L("Tuşlar", "baslik", p);
            var g = E("satir sar", p);
            g.style.marginTop = 10;
            foreach (var(k, t)in new[]{("W S", "gaz, fren ve geri"), ("A D", "direksiyon"), ("Boşluk", "el freni"), ("Shift", "debriyaj"), ("E Q", "vites yukarı, aşağı"), ("C", "kamera: dışarı, içeri"), ("V", "arkaya bak"), ("Sağ tık", "etrafa bak"), ("L K", "far, uzun far"), ("F", "dörtlü"), ("T", "günün saati"), ("R", "arabayı düzelt"), ("I", "motoru çalıştır"), ("Tab", "garaj"), ("Esc", "mola, gerçekçilik"), ("F1", "bu pencere")})
            {
                var r = E("satir", g);
                r.style.width = 400;
                r.style.marginBottom = 9;
                L(k, "tus sb", r);
                L(t, "", r);
            }

            L("Oyun kolu da çalışır: tetikler gaz ve fren, A el freni, X B vites, Y kamera.", "soluk", p).style.marginTop = 8;
            L("Yanlamak için: ikinci vites, viraja gir, el frenini kısa çek, gazı aç ve direksiyonu kaydığın yöne çevir.", "soluk", p);
            var b = B("Anladım", () => Help(false), p, "secili");
            b.style.alignSelf = Align.FlexEnd;
            b.style.marginTop = 10;
            Show(help, false);
        }

        public void Help(bool v) => Show(help, v);
        static Color Heat(float t) => t < 60 ? Color.Lerp(new Color(.25f, .5f, 1f), new Color(.3f, .85f, .4f), t / 60) : t < 100 ? Color.Lerp(new Color(.3f, .85f, .4f), new Color(1, .75f, .2f), (t - 60) / 40) : Color.Lerp(new Color(1, .75f, .2f), new Color(1, .15f, .1f), (t - 100) / 50);
        int nextC = -1;
        float slow;
        void Update()
        {
            if (!G || !G.phys)
                return;
            toast.text = G.toastT > 0 ? G.toast : "";
            if (G.inGarage)
                return;
            var p = G.phys;
            var l = p.live;
            gauge.rpm = Mathf.Lerp(gauge.rpm, p.rpm, 1 - Mathf.Exp(-Time.deltaTime * 25));
            gauge.red = l.redline;
            gauge.max = l.redline > 7800 ? 9000 : 8000;
            gauge.boost = p.boost;
            gauge.bmax = l.boostMax;
            gauge.MarkDirtyRepaint();
            gear.text = p.shifting ? "·" : p.gear < 0 ? "R" : p.gear == 0 ? "N" : p.gear.ToString();
            spd.text = Mathf.RoundToInt(Mathf.Abs(p.speed) * 3.6f).ToString();
            abs.EnableInClassList("yan", p.absOn);
            tcs.EnableInClassList("yan", p.tcsOn);
            lim.EnableInClassList("yan", p.limiterCut);
            eng.EnableInClassList("yan", !p.engineOn || p.engineHeat > 106 || p.engineHp < .8f);
            if (G.drift > 5)
            {
                dScore.text = Mathf.RoundToInt(G.drift).ToString("N0", TR);
                dInfo.text = $"{Mathf.Abs(p.driftAngle):F0}°   x{G.combo.ToString("F1", TR)}";
                bank.text = "";
            }
            else
            {
                dScore.text = "";
                dInfo.text = "";
                bank.text = G.bankT > 0 ? $"{G.lastBank.ToString("N0", TR)} puan   +{M(G.lastMoney)}" : "";
            }

            var pos = p.transform.position;
            float K = 1250 / 520f, yaw = p.transform.eulerAngles.y;
            float mx = (pos.x + 260) * K, my = (260 - pos.z) * K;
            map.style.left = 105 - mx;
            map.style.top = 105 - my;
            map.style.transformOrigin = new TransformOrigin(mx, my);
            map.style.rotate = new Rotate(-yaw);
            for (int i = 0; i < 4; i++)
            {
                var c = Heat(p.W[i].temp);
                c.a = p.W[i].ground ? .9f : .3f;
                ty[i].style.backgroundColor = c;
            }

            if ((slow -= Time.deltaTime) > 0)
                return;
            slow = .25f;
            money.text = M(G.data.money);
            trip.text = $"{G.env.presets[G.data.tod].title}   {(G.Car.odo / 1000).ToString("N1", TR)} km   F1 tuşlar";
            warn.text = p.engineHeat > 112 ? "Motor kaynıyor, yavaşla" : !p.engineOn ? "Motor stop etti (I)" : "";
            int bi = -1, bc = int.MaxValue;
            for (int i = 0; i < Up.N; i++)
            {
                int lv = G.Car.up[i];
                if (lv < 3 && Up.Defs[i].cost[lv + 1] < bc)
                {
                    bc = Up.Defs[i].cost[lv + 1];
                    bi = i;
                }
            }

            if (bi >= 0)
            {
                next.text = G.data.money >= bc ? $"Alabilirsin: {Up.Defs[bi].title}, {Up.Defs[bi].lv[G.Car.up[bi] + 1]}" : $"Sıradaki: {Up.Defs[bi].title}  {M(bc)}";
                nextBar.style.width = Length.Percent(Mathf.Clamp01(G.data.money / (float)bc) * 100);
            }
        }
    }
}
