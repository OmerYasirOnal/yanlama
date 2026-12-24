using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Yanlama
{
    /// Bütün arayüz. Bu dosyada ortak parçalar, oyun ayarları, mola ve yardım; garaj ekranı HudGaraj.cs, sürüş göstergeleri HudSurus.cs,
    /// tur özeti HudOzet.cs içinde.
    public partial class Hud : MonoBehaviour
    {
        public UIDocument doc;
        VisualElement root, hud, gar, pau, help;
        Label toast;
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
            SurusUi();
            GarageUi();
            OzetUi();
            PauseUi();
            HelpUi();
            KolUi();
            var alt = Abs(E("", root), 0, null, 0, 244);
            alt.style.alignItems = Align.Center;
            alt.pickingMode = PickingMode.Ignore;
            toast = L("", "kalin zemin", alt);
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
            TurIzle();
            if (G.inGarage)
            {
                secParca = -1;
                BakisSec(GarajKamera.Genel);
                Tab(tab);
            }

            if (G.paused)
                PauseFill();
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

        /// Sürüş düzeyi ve ne getirdiği: ayarlarda ve tuş penceresinde aynı satır.
        void DuzeySec(VisualElement p, Action ag)
        {
            var r = G.data.real;
            Rows(p, "Gerçekçilik", Realism.Names, r.level, k =>
            {
                G.data.real = Realism.Preset(k);
                G.phys.real = G.data.real;
                G.Save();
            }, ag);
            L(r.level switch
            {
                0 => "Bol tutunma, çekiş kontrolü, otomatik vites. El freniyle yanlar.",
                1 => "Gerçek tutunma. Yanlarken ters direksiyonu araba senin yerine yapar.",
                _ => "Yardım yok. Düz vites, lastik ısısı, motor stop edebilir."
            }, "soluk", p);
        }

        void OptTab(VisualElement p)
        {
            Action ag = p == list ? Again : PauseFill;
            DuzeySec(p, ag);
            var r = G.data.real;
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

            L("Oyun kolu da çalışır: tetikler gaz ve fren, A el freni, X B vites, Y kamera. Garajda LB RB sekme, A seç, B kapat, menü tuşu SÜR.", "soluk", p).style.marginTop = 8;
            helpDuzey = E("", p);
            tarif = L("", "sb", p);
            tarif.style.whiteSpace = WhiteSpace.Normal;
            tarif.style.marginTop = 8;
            var b = B("Anladım", () => Help(false), p, "secili");
            b.style.alignSelf = Align.FlexEnd;
            b.style.marginTop = 10;
            Show(help, false);
        }

        Label tarif;
        VisualElement helpDuzey;

        /// Yanlama tarifi sürüş düzeyine göre değişir: yardım açıkken ters direksiyonu araba yapar.
        public void Help(bool v)
        {
            helpDuzey.Clear();
            if (v)
                DuzeySec(helpDuzey, () =>
                {
                    Help(true);
                    if (G.paused)
                        PauseFill();
                    else if (G.inGarage)
                        Again();
                });
            tarif.text = (G.data.real.counter
                ? "Yanlamak için: dönerken gazı ve yön tuşunu birlikte basılı tut. Kopmazsa Boşluk tuşuna kısa bas. Öbür yana geçmek için ters yöne bas."
                : "Yanlamak için: ikinci viteste viraja gir, Boşluk tuşuna kısa bas, gazı aç ve direksiyonu kaydığın yöne çevir.")
                + " İlk denemeler için garajdaki Drift alanı rahattır.";
            Show(help, v);
        }

    }
}
