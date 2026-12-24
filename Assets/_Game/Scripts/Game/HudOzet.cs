using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Yanlama
{
    /// Tur özeti: garaja dönünce ne kazanıldığı ve sırada ne olduğu. Arabanın altında durur, herhangi bir tuş kapatır.
    public partial class Hud
    {
        VisualElement ozet;
        Label ozetPara, ozetSatir, ozetHedef;
        Button ozetTak;
        bool turda;
        int turPara, turEnIyi, turRekor, turAdet;
        float turYol, oncekiBankT, ozetAcik;

        void OzetUi()
        {
            ozet = E("panel ozet", gar);
            L("Bu tur", "soluk", ozet);
            ozetPara = L("", "kara", ozet);
            ozetPara.style.fontSize = 72;
            ozetSatir = L("", "sb", ozet);
            ozetHedef = L("", "sb", ozet);
            ozetHedef.style.marginTop = 6;
            var r = E("satir", ozet);
            r.style.marginTop = 10;
            ozetTak = B("", OzetTakTikla, r, "al");
            B("Garaja geç", OzetKapat, r);
            Show(ozet, false);
        }

        /// Sürüşe çıkışı, her yeni kazancı ve dönüşü yakalar. Sayılar yalnız ekran içindir, kayda girmez.
        void TurIzle()
        {
            if (!G.inGarage && !turda)
            {
                turda = true;
                turPara = G.data.money;
                turYol = G.Car.odo;
                turRekor = G.Car.bestDrift;
                turEnIyi = turAdet = 0;
                paraGoster = G.data.money;
                ucus = 1;
                oncekiBankT = G.bankT;
                OzetKapat();
            }

            if (!turda)
                return;
            if (G.bankT > oncekiBankT && G.bankT > 0)
            {
                turAdet++;
                turEnIyi = Mathf.Max(turEnIyi, G.lastBank > 0 ? Mathf.RoundToInt(G.lastBank) : 0);
                ParaUcusuBaslat(G.lastMoney);
            }

            oncekiBankT = G.bankT;
            if (G.inGarage)
            {
                turda = false;
                OzetAc();
            }
        }

        void OzetAc()
        {
            int kazanc = G.data.money - turPara;
            float km = (G.Car.odo - turYol) / 1000;
            if (kazanc <= 0)
                return;
            ozetPara.text = "+" + M(kazanc);
            string iyi = turEnIyi > 0 ? $"En iyi yanlama {turEnIyi.ToString("N0", TR)} puan{(turEnIyi > turRekor ? ", yeni rekor" : "")}     " : "";
            ozetSatir.text = iyi + km.ToString("N1", TR) + " km";
            int h = Ekonomi.Hedef(G.Car);
            Show(ozetHedef, h >= 0);
            Show(ozetTak, false);
            if (h >= 0)
            {
                int k = G.Car.Kademe(h) + 1, f = Ekonomi.ParcaFiyati(h, k);
                string ad = Up.Defs[h].KisaAd(k);
                bool tamam = G.data.money >= f;
                ozetHedef.text = tamam ? $"Paran yetti: {ad}, {Kazanc(h, Simdi(), Takilinca(h, k))}" : $"Sırada: {ad}, {M(f - G.data.money)} kaldı";
                ozetHedef.style.color = tamam ? Sicak : Soguk;
                Show(ozetTak, tamam);
                ozetTak.text = $"Tak  {M(f)}";
            }

            Show(ozet, true);
            Show(bakisSerit, false);
            ozetAcik = Time.unscaledTime;
        }

        void OzetTakTikla()
        {
            int h = Ekonomi.Hedef(G.Car);
            OzetKapat();
            if (h < 0)
                return;
            Tab(Parcalar);
            ParcaAl(h, G.Car.Kademe(h) + 1, Ekonomi.ParcaFiyati(h, G.Car.Kademe(h) + 1));
        }

        void OzetKapat()
        {
            Show(ozet, false);
            Show(bakisSerit, true);
        }

        /// Dönüş tuşu basılıyken hemen kapanmasın diye kısa bir bekleme var.
        void OzetTus()
        {
            if (ozet.style.display == DisplayStyle.None || Time.unscaledTime - ozetAcik < .4f)
                return;
            var k = Keyboard.current;
            var p = Gamepad.current;
            if ((k != null && k.anyKey.wasPressedThisFrame) || (p != null && (p.buttonSouth.wasPressedThisFrame || p.buttonEast.wasPressedThisFrame)))
                OzetKapat();
        }
    }
}
