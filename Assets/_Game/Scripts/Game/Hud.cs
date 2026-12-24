using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Yanlama
{
    /// Bütün arayüz. Bu dosyada ortak parçalar, sürüş göstergeleri, oyun ayarları, mola ve yardım; garaj ekranı HudGaraj.cs içinde.
    public partial class Hud : MonoBehaviour
    {
        public UIDocument doc;
        VisualElement root, hud, gar, pau, help, map, dot;
        Gauge gauge;
        Label gear, spd, money, dScore, dInfo, bank, toast, next, abs, tcs, lim, eng, trip, warn;
        VisualElement nextBar, tyres;
        readonly VisualElement[] ty = new VisualElement[4];
        static readonly CultureInfo TR = new("tr-TR");
        Game G => Game.I;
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
            {
                secParca = -1;
                BakisSec(GarajKamera.Genel);
                Tab(tab);
            }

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
