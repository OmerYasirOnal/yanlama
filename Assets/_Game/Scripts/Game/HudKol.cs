using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Yanlama
{
    /// Oyun koluyla arayüz: garaj, mola, yardım ve tur özeti. Kol kullanılınca beyaz çerçeve ve tuş satırı çıkar, fare oynayınca gizlenir.
    /// LB RB sekme, yön tuşları ya da sol çubuk gezer ve kaydırır, A seçer, B kapatır, Y bakış, X drift alanı, menü tuşu SÜR.
    public partial class Hud
    {
        const float IlkBekleme = .36f, Tekrar = .11f, AyniSira = 14;

        VisualElement cerceve;
        Label kolSatiri;
        bool kolAcik;
        VisualElement kolEl, kolKap;
        string kolAd = "";
        int kolNo, kolTab, sonTab;
        Vector2Int kolYon;
        float kolSonraki;

        void KolUi()
        {
            kolSatiri = L("", "sb", gar);
            Abs(kolSatiri, null, null, null, 78);
            kolSatiri.AddToClassList("kolsatiri");
            kolSatiri.pickingMode = PickingMode.Ignore;
            cerceve = E("cerceve", root);
            cerceve.pickingMode = PickingMode.Ignore;
            Show(kolSatiri, false);
            Show(cerceve, false);
        }

        /// Update'ten sonra çalışır: Keys o karedeki tuşu çoktan okumuştur, aynı basış iki işe yaramaz.
        void LateUpdate()
        {
            if (!G || !G.phys || cerceve == null)
                return;
            if (tab >= 0)
                sonTab = tab;
            var p = Gamepad.current;
            var yon = p == null ? default : KolYonu(p);
            bool ac = KolIzle(p, yon);
            var kap = KolKabi();
            if (kolAcik && kap != null)
                KolBul(kap);
            else
                KolBirak();
            // Kol yeni ele alındıysa ilk yön ya da A basışı yalnız çerçeveyi gösterir.
            if (kolAcik)
            {
                if (KolAdimi(yon) && !ac && kolEl != null)
                    KolGez(kap, yon);
                KolTuslari(p, ac);
            }

            KolCiz();
        }

        static Vector2Int KolYonu(Gamepad p)
        {
            var v = p.leftStick.ReadValue();
            if (v.magnitude < .5f)
                v = p.dpad.ReadValue();
            if (v.magnitude < .5f)
                return default;
            return Mathf.Abs(v.x) > Mathf.Abs(v.y) ? new((int)Mathf.Sign(v.x), 0) : new(0, (int)Mathf.Sign(v.y));
        }

        /// En son hangisi kullanıldı: kol mu, fare ve klavye mi. Kol yeni ele alındıysa true döner.
        bool KolIzle(Gamepad p, Vector2Int yon)
        {
            var m = Mouse.current;
            var k = Keyboard.current;
            bool fare = m != null && (m.delta.ReadValue().sqrMagnitude > 4 || m.leftButton.wasPressedThisFrame) || k != null && k.anyKey.wasPressedThisFrame;
            bool kol = p != null && (yon != default || p.buttonSouth.wasPressedThisFrame || p.buttonEast.wasPressedThisFrame || p.buttonNorth.wasPressedThisFrame
                || p.buttonWest.wasPressedThisFrame || p.startButton.wasPressedThisFrame
                || p.leftShoulder.wasPressedThisFrame || p.rightShoulder.wasPressedThisFrame || p.rightStick.ReadValue().sqrMagnitude > .1f || p.rightTrigger.ReadValue() > .3f);
            bool once = kolAcik;
            if (kol)
                kolAcik = true;
            else if (fare || p == null)
                kolAcik = false;
            return kolAcik && !once;
        }

        VisualElement KolKabi()
        {
            if (HelpOpen)
                return help;
            if (!G.inGarage)
                return G.paused ? pau : null;
            if (OzetAcik)
                return ozet;
            return tab >= 0 ? list : null;
        }

        bool OzetAcik => ozet.style.display == DisplayStyle.Flex;

        /// Basılı tutulan yön önce bir kez, kısa bir beklemeden sonra art arda işler.
        bool KolAdimi(Vector2Int yon)
        {
            float t = Time.unscaledTime;
            bool yeni = yon != kolYon;
            kolYon = yon;
            if (yon == default || !yeni && t < kolSonraki)
                return false;
            kolSonraki = t + (yeni ? IlkBekleme : Tekrar);
            return true;
        }

        // ---- gezilen öğeler ----

        static bool Gorunur(VisualElement e)
        {
            for (; e != null; e = e.parent)
                if (e.resolvedStyle.display == DisplayStyle.None)
                    return false;
            return true;
        }

        /// Kap içindeki düğmeler, kaydırıcılar ve parça kartları. Karttaki fiyat düğmesi ayrı gezilmez, kartın kendisi basar.
        static List<VisualElement> KolOgeleri(VisualElement kap)
        {
            var l = kap.Query<VisualElement>().Where(e =>
                e.ClassListContains("tikla")
                || e is Slider && e.parent is not Scroller
                || e is Button && !e.ClassListContains("kartdugme")).ToList();
            l.RemoveAll(e => !e.enabledInHierarchy || !Gorunur(e));
            return l;
        }

        /// Liste her basışta yeniden kurulur; öğe adından tanınır. Fiyat ve kilo eki değişebildiği için ada girmez.
        static string KolAdi(VisualElement e)
        {
            string s = e is Button b ? b.text : (e is Slider ? e.parent : e).Q<Label>()?.text ?? "";
            int i = s.IndexOf("  ", StringComparison.Ordinal);
            return i < 0 ? s : s[..i];
        }

        void KolBul(VisualElement kap)
        {
            bool yer = kap != kolKap || kap == list && kolTab != tab;
            if (!yer && kolEl?.panel != null && Gorunur(kolEl))
                return;
            var l = KolOgeleri(kap);
            kolKap = kap;
            kolTab = tab;
            if (l.Count == 0)
            {
                kolEl = null;
                return;
            }

            // yeni açılan yerde seçili karttan, yoksa baştan başlar
            int no = yer ? Mathf.Max(0, l.FindIndex(e => e.ClassListContains("kart-secili"))) : Mathf.Min(kolNo, l.Count - 1);
            if (!yer && KolAdi(l[no]) != kolAd)
            {
                int en = -1;
                for (int i = 0; i < l.Count; i++)
                    if (KolAdi(l[i]) == kolAd && (en < 0 || Mathf.Abs(i - no) < Mathf.Abs(en - no)))
                        en = i;
                if (en >= 0)
                    no = en;
            }

            KolSec(l, no);
        }

        void KolSec(List<VisualElement> l, int no)
        {
            FareGibi<PointerLeaveEvent>(kolEl);
            kolEl = l[no];
            kolNo = no;
            kolAd = KolAdi(kolEl);
            FareGibi<PointerEnterEvent>(kolEl);
        }

        void KolBirak()
        {
            if (kolEl == null)
                return;
            FareGibi<PointerLeaveEvent>(kolEl);
            kolEl = null;
            kolKap = null;
        }

        /// Fare üstüne gelmiş ya da çekilmiş gibi: kartta takılınca olacak hâl görünür.
        static void FareGibi<T>(VisualElement e) where T : PointerEventBase<T>, new()
        {
            if (e?.panel == null)
                return;
            using var o = PointerEventBase<T>.GetPooled();
            o.target = e;
            e.SendEvent(o);
        }

        void KolGez(VisualElement kap, Vector2Int yon)
        {
            if (yon.x != 0 && kolEl is Slider s)
            {
                s.value += yon.x * (s.highValue - s.lowValue) / 40;
                return;
            }

            var l = KolOgeleri(kap);
            var a = kolEl.worldBound.center;
            int en = -1;
            Vector2 enF = default;
            for (int i = 0; i < l.Count; i++)
            {
                var d = l[i].worldBound.center - a;
                if (l[i] == kolEl || float.IsNaN(d.x))
                    continue;
                // ekranda y aşağı doğru büyür
                var f = yon.x != 0 ? new Vector2(d.x * yon.x, Mathf.Abs(d.y)) : new Vector2(-d.y * yon.y, Mathf.Abs(d.x));
                if (yon.x != 0 ? f.x <= 1 || f.y > AyniSira : f.x <= AyniSira)
                    continue;
                if (en < 0 || f.x < enF.x - AyniSira || f.x < enF.x + AyniSira && f.y < enF.y)
                    (en, enF) = (i, f);
            }

            if (en < 0)
                return;
            KolSec(l, en);
            var sv = kolEl.GetFirstAncestorOfType<ScrollView>();
            if (sv == null)
                return;
            if (en == 0)
                sv.scrollOffset = Vector2.zero;
            else
                sv.ScrollTo(kolEl);
        }

        // ---- tuşlar ----

        void KolTuslari(Gamepad p, bool ac)
        {
            bool bekle = OzetAcik && Time.unscaledTime - ozetAcik < .4f;
            if (p.buttonSouth.wasPressedThisFrame && !ac && !bekle)
                KolBas();
            else if (p.buttonEast.wasPressedThisFrame && !bekle)
                KolKapat();
            else if (G.inGarage && !HelpOpen && !bekle)
            {
                if (p.rightShoulder.wasPressedThisFrame)
                    KolSekme(1);
                else if (p.leftShoulder.wasPressedThisFrame)
                    KolSekme(-1);
                else if (p.buttonNorth.wasPressedThisFrame && !OzetAcik)
                    Bak((bakis + 1) % Bakislar.Length);
                else if (p.buttonWest.wasPressedThisFrame)
                    Cik(true);
                else if (p.startButton.wasPressedThisFrame)
                    Cik(false);
            }
        }

        void KolSekme(int yon)
        {
            SekmeTikla(tab < 0 ? sonTab : (tab + yon + Tabs.Length) % Tabs.Length);
        }

        void KolBas()
        {
            if (kolEl is Button b)
                Bas(b);
            else if (kolEl?.userData is Action a)
                a();
        }

        static void Bas(Button b)
        {
            using var e = NavigationSubmitEvent.GetPooled();
            e.target = b;
            b.SendEvent(e);
        }

        void KolKapat()
        {
            if (HelpOpen)
                Help(false);
            else if (!G.inGarage)
            {
                if (G.paused)
                    G.Pause(false);
            }
            else if (OzetAcik)
                OzetKapat();
            else if (tab >= 0)
                Tab(-1);
        }

        // ---- çizim ----

        void KolCiz()
        {
            bool var = kolAcik && kolEl?.panel != null;
            // kaydırıcıda adı ve değeri de çerçevenin içinde kalır
            var r = !var ? default : kolEl is Slider ? kolEl.parent.worldBound : kolEl.worldBound;
            var &= !float.IsNaN(r.width) && r.width > 1;
            // Listeden taşan öğenin çerçevesi panelin dışına çıkmasın
            var sv = var ? kolEl.GetFirstAncestorOfType<ScrollView>() : null;
            if (sv != null)
            {
                var g = sv.contentViewport.worldBound;
                float ust = Mathf.Max(r.yMin, g.yMin), alt = Mathf.Min(r.yMax, g.yMax);
                var &= alt - ust > 6;
                r = Rect.MinMaxRect(r.xMin, ust, r.xMax, alt);
            }

            Show(cerceve, var);
            if (var)
            {
                var a = root.WorldToLocal(r.min);
                var b = root.WorldToLocal(r.max);
                cerceve.style.left = a.x - 4;
                cerceve.style.top = a.y - 4;
                cerceve.style.width = b.x - a.x + 8;
                cerceve.style.height = b.y - a.y + 8;
            }

            bool satir = kolAcik && G.inGarage && !HelpOpen && !OzetAcik;
            Show(kolSatiri, satir);
            if (!satir)
                return;
            string sec = kolEl == null ? "" : kolEl is Slider ? "◄ ►  ayarla     " : tab == Parcalar && secParca >= 0 && kolEl.ClassListContains("kart-secili") ? "A  al     " : "A  seç     ";
            kolSatiri.text = $"LB RB  sekme     {sec}{(tab >= 0 ? "B  kapat     " : "")}Y  bakış     X  drift alanı     Menü  SÜR";
            float w = kolSatiri.resolvedStyle.width, bw = bakisSerit.resolvedStyle.width;
            if (w > 1 && bw > 1)
                kolSatiri.style.left = bakisSerit.resolvedStyle.left + (bw - w) / 2;
        }
    }
}
