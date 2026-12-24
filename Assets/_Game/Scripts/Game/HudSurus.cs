using UnityEngine;
using UnityEngine.UIElements;

namespace Yanlama
{
    /// Sürüş göstergeleri: devir saati, hız, para ve hedef, yanlama puanı, harita, lastikler.
    public partial class Hud
    {
        const float UcusSuresi = .65f;
        static readonly Color Soguk = new(.96f, .96f, .94f), Sicak = new(1, .55f, .12f), Kirmizi = new(1, .3f, .22f);

        Gauge gauge;
        VisualElement saat, koltuk, map, tyres, hedefDolu, hedefKutu, puanKutu, zincir, zincirDolu;
        Label gear, spd, gearK, spdK, money, hedefYazi, dScore, dInfo, dPara, ucan, trip, warn;
        Label abs, tcs, lim, eng;
        readonly VisualElement[] ty = new VisualElement[4];

        float paraGoster = -1, oncekiPuan, vurus, yandi, ucus = 1, slow;
        int oncekiKat = 1;

        void SurusUi()
        {
            hud = E("", root);
            hud.style.flexGrow = 1;
            SaatUi();
            ParaUi();
            PuanUi();
            HaritaUi();
            LastikUi();
            trip = L("", "sb zemin", hud);
            Abs(trip, null, 24, 26);
            trip.style.fontSize = 20;
            foreach (var e in hud.Query().ToList())
                e.pickingMode = PickingMode.Ignore;
        }

        void SaatUi()
        {
            saat = E("", hud);
            Abs(saat, null, null, 26, 20);
            gauge = new Gauge();
            saat.Add(gauge);
            gear = L("1", "kara golge", saat);
            Abs(gear, 0, 84, 0);
            gear.style.fontSize = 96;
            gear.style.unityTextAlign = TextAnchor.MiddleCenter;
            spd = L("0", "kalin golge", saat);
            Abs(spd, 120, 226);
            spd.style.width = 130;
            spd.style.fontSize = 66;
            spd.style.unityTextAlign = TextAnchor.MiddleRight;
            Abs(L("km/sa", "soluk", saat), 256, 264);
            var isik = E("satir", saat);
            Abs(isik, 34, 306);
            abs = L("ABS", "isaret sb", isik);
            tcs = L("ÇEKİŞ", "isaret sb", isik);
            lim = L("KESİCİ", "isaret sb", isik);
            eng = L("MOTOR", "isaret sb", isik);

            // Sürücü koltuğunda arabanın kendi saatleri var: yalnız vites ve hız, küçük bir kutuda.
            koltuk = E("satir koltuk", hud);
            Abs(koltuk, null, null, 30, 26);
            gearK = L("1", "kara", koltuk);
            gearK.style.fontSize = 50;
            gearK.style.minWidth = 34;
            spdK = L("0", "kalin", koltuk);
            spdK.style.fontSize = 46;
            spdK.style.width = 84;
            spdK.style.unityTextAlign = TextAnchor.MiddleRight;
            L("km/sa", "soluk", koltuk).style.marginLeft = 7;
        }

        void ParaUi()
        {
            var k = E("zemin", hud);
            Abs(k, 20, 16);
            money = L("", "kalin golge", k);
            money.style.fontSize = 52;
            hedefKutu = E("", k);
            hedefKutu.style.width = 330;
            hedefYazi = L("", "sb golge", hedefKutu);
            hedefYazi.style.fontSize = 24;
            var c = E("cubuk", hedefKutu);
            c.style.height = 8;
            c.style.marginTop = 5;
            hedefDolu = E("cubuk-ic", c);
            hedefDolu.style.height = 8;
        }

        void PuanUi()
        {
            var orta = E("", hud);
            Abs(orta, 0, 16, 0);
            orta.style.alignItems = Align.Center;
            puanKutu = E("zemin", orta);
            puanKutu.style.alignItems = Align.Center;
            dScore = L("", "kara puan", puanKutu);
            var r = E("satir", puanKutu);
            r.style.marginTop = -10;
            dPara = L("", "kalin golge", r);
            dPara.style.fontSize = 44;
            dPara.style.marginRight = 22;
            dInfo = L("", "kalin golge", r);
            dInfo.style.fontSize = 32;
            zincir = E("cubuk", puanKutu);
            zincir.style.width = 220;
            zincir.style.marginTop = 6;
            zincirDolu = E("cubuk-ic", zincir);
            warn = L("", "kalin zemin", orta);
            warn.style.fontSize = 28;
            warn.style.marginTop = 6;
            warn.style.color = Kirmizi;

            ucan = L("", "kalin golge", hud);
            Abs(ucan, 0, 0);
            ucan.style.fontSize = 48;
        }

        void HaritaUi()
        {
            var mp = E("harita", hud);
            Abs(mp, 30, null, null, 26);
            map = E("", mp);
            Abs(map);
            map.style.width = map.style.height = 1250;
            map.style.backgroundImage = Resources.Load<Texture2D>("UI/harita");
            map.style.opacity = .92f;
            var ok = new VisualElement();
            mp.Add(ok);
            Abs(ok, 93, 91);
            ok.style.width = 24;
            ok.style.height = 28;
            ok.generateVisualContent += OkCiz;
        }

        static void OkCiz(MeshGenerationContext c)
        {
            var p = c.painter2D;
            p.fillColor = Color.white;
            p.strokeColor = new Color(.05f, .05f, .06f);
            p.lineWidth = 2;
            p.BeginPath();
            p.MoveTo(new Vector2(12, 1));
            p.LineTo(new Vector2(22, 26));
            p.LineTo(new Vector2(12, 20));
            p.LineTo(new Vector2(2, 26));
            p.ClosePath();
            p.Fill();
            p.Stroke();
        }

        void LastikUi()
        {
            tyres = E("", hud);
            Abs(tyres, 262, null, null, 34);
            tyres.style.width = 92;
            tyres.style.height = 128;
            for (int i = 0; i < 4; i++)
            {
                ty[i] = E("lastik", tyres);
                Abs(ty[i], i % 2 == 0 ? 8 : 56, i < 2 ? 0 : 74);
            }
        }

        /// Lastik ısısı: soğuk mavi, iyi yeşil, aşırı kırmızı.
        static Color Heat(float t)
        {
            Color mavi = new(.25f, .5f, 1f), yesil = new(.3f, .85f, .4f), sari = new(1, .75f, .2f), kizil = new(1, .15f, .1f);
            if (t < 60)
                return Color.Lerp(mavi, yesil, t / 60);
            if (t < 100)
                return Color.Lerp(yesil, sari, (t - 60) / 40);
            return Color.Lerp(sari, kizil, (t - 100) / 50);
        }

        void Update()
        {
            if (!G || !G.phys)
                return;
            toast.text = G.toastT > 0 ? G.toast : "";
            Show(toast, toast.text != "");
            if (G.inGarage)
            {
                OzetTus();
                return;
            }

            TurIzle();
            SaatTazele(G.phys);
            PuanTazele(Time.deltaTime);
            HaritaTazele(G.phys);
            if ((slow -= Time.deltaTime) > 0)
                return;
            slow = .25f;
            trip.text = $"{G.env.presets[G.data.tod].title}   {(G.Car.odo / 1000).ToString("N1", TR)} km   F1 tuşlar";
            warn.text = G.phys.engineHeat > 112 ? "Motor kaynıyor, yavaşla" : !G.phys.engineOn ? "Motor stop etti (I)" : "";
            Show(warn, warn.text != "");
            HedefTazele();
        }

        void SaatTazele(CarPhysics p)
        {
            var l = p.live;
            bool ic = G.cams.mode == 3;
            Show(saat, !ic);
            Show(koltuk, ic);
            gear.text = gearK.text = p.shifting ? "·" : p.gear < 0 ? "R" : p.gear == 0 ? "N" : p.gear.ToString();
            spd.text = spdK.text = Mathf.RoundToInt(Mathf.Abs(p.speed) * 3.6f).ToString();
            gauge.rpm = Mathf.Lerp(gauge.rpm, p.rpm, 1 - Mathf.Exp(-Time.deltaTime * 25));
            gauge.red = l.redline;
            gauge.max = l.redline > 7800 ? 9000 : 8000;
            gauge.boost = p.boost;
            gauge.bmax = l.boostMax;
            if (!ic)
                gauge.MarkDirtyRepaint();
            abs.EnableInClassList("yan", p.absOn);
            tcs.EnableInClassList("yan", p.tcsOn);
            lim.EnableInClassList("yan", p.limiterCut);
            eng.EnableInClassList("yan", !p.engineOn || p.engineHeat > 106 || p.engineHp < .8f);
        }

        /// Puan çarpan dahil yazılır, altında o an cebe girecek para büyür. Yanlama bitince para cüzdana uçar, çarpınca kızarıp söner.
        void PuanTazele(float dt)
        {
            float puan = G.drift * G.combo;
            bool var_ = G.drift > 5;
            if (oncekiPuan > 5 && !var_ && ucus >= 1)
                yandi = 1;
            if (var_)
            {
                yandi = 0;
                int kat = Mathf.FloorToInt(G.combo * 2);
                if (kat > oncekiKat)
                    vurus = 1;
                oncekiKat = kat;
                dScore.text = Mathf.RoundToInt(puan).ToString("N0", TR);
                dPara.text = "+" + M(Ekonomi.Para(puan));
                dInfo.text = $"x{G.combo.ToString("F1", TR)}   " + (G.comboT < Ekonomi.ZincirSuresi - .1f ? "" : G.zincir.Eskidi ? "yön değiştir" : $"{Mathf.Abs(G.phys.driftAngle):F0}°");
                zincirDolu.style.width = Length.Percent(Mathf.Clamp01(G.comboT / Ekonomi.ZincirSuresi) * 100);
            }
            else
                oncekiKat = 2;

            oncekiPuan = var_ ? puan : 0;
            vurus = Mathf.MoveTowards(vurus, 0, dt * 4);
            yandi = Mathf.MoveTowards(yandi, 0, dt * 1.3f);
            bool goster = var_ || yandi > 0;
            Gizle(puanKutu, goster);
            puanKutu.style.opacity = var_ ? 1 : yandi;
            Gizle(dScore, goster);
            Gizle(dPara, var_);
            Gizle(dInfo, var_);
            Gizle(zincir, var_);
            float boy = 1 + vurus * .22f;
            dScore.style.scale = new Scale(new Vector3(boy, boy, 1));
            dScore.style.color = var_ ? Color.Lerp(Soguk, Sicak, (G.combo - 1) / 2) : Kirmizi;
            ParaUcur(dt);
        }

        static void Gizle(VisualElement e, bool gorunur) => e.style.visibility = gorunur ? Visibility.Visible : Visibility.Hidden;

        /// Yeni kazanç: yazı ortadan cüzdana uçar, varınca para sayarak artar.
        void ParaUcur(float dt)
        {
            if (ucus < 1)
            {
                ucus = Mathf.Min(1, ucus + dt / UcusSuresi);
                float bekle = Mathf.InverseLerp(.35f, 1, ucus), k = bekle * bekle * (3 - 2 * bekle);
                float w = hud.resolvedStyle.width;
                ucan.style.left = Mathf.Lerp(w * .5f - 70, 40, k);
                ucan.style.top = Mathf.Lerp(116, 26, k);
                ucan.style.opacity = 1 - Mathf.InverseLerp(.9f, 1, ucus) * .9f;
            }

            Gizle(ucan, ucus < 1);
            if (paraGoster < 0)
                paraGoster = G.data.money;
            if (ucus >= 1)
                paraGoster = Mathf.MoveTowards(paraGoster, G.data.money, dt * Mathf.Max(60, Mathf.Abs(G.data.money - paraGoster) * 7));
            money.text = M(Mathf.Round(paraGoster));
        }

        void ParaUcusuBaslat(int para)
        {
            ucus = 0;
            ucan.text = "+" + M(para);
        }

        void HaritaTazele(CarPhysics p)
        {
            var pos = p.transform.position;
            const float K = 1250 / 520f;
            float yaw = p.transform.eulerAngles.y;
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
        }

        void HedefTazele()
        {
            int h = Ekonomi.Hedef(G.Car);
            Show(hedefKutu, h >= 0);
            if (h < 0)
                return;
            HedefYaz(h, hedefYazi, hedefDolu, "Garajda tak (Tab): ", Sicak);
        }

        /// Hedef parçayı ve ona kalan yolu yazar; garaj kartı da kullanır.
        void HedefYaz(int h, Label yazi, VisualElement dolu, string hazir, Color hazirRenk)
        {
            int k = G.Car.Kademe(h) + 1, f = Ekonomi.ParcaFiyati(h, k);
            string ad = Up.Defs[h].KisaAd(k);
            bool tamam = G.data.money >= f;
            yazi.text = tamam ? hazir + ad : $"{ad}   {M(f - G.data.money)} kaldı";
            yazi.style.color = tamam ? hazirRenk : Soguk;
            dolu.style.width = Length.Percent(Mathf.Clamp01(G.data.money / (float)f) * 100);
        }
    }
}
