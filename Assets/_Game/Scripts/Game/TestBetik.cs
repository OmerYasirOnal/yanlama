using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Yanlama
{
    /// Deneme betiği: uygulamayı yeniden derlemeden istenen arabayı, saati, yeri ve açıyı çeker ya da ölçer.
    /// Kullanım: tools/dene.sh betik.txt klasör. Satır başına bir komut, # sonrası yorumdur.
    ///
    ///   araba poyraz [mod]          atmaca, poyraz ya da lodos; "mod" bütün modifiye parçalarını takar
    ///   garaj | sehir | pist        yere geç (sehir ve pist arabayı başlangıç noktasına koyar)
    ///   saat 0..3                   öğle, ikindi, gün batımı, gece
    ///   kalite 0..2                 Akıcı, Dengeli, En iyi
    ///   duzey 0..2                  Kolay, Dengeli, Simülasyon
    ///   sekme 0..4 / odak 0..5      garaj ekranının sekmesi / garaj kamerasının baktığı yer
    ///   tikla Satın al              ekranda görünen, yazısı böyle başlayan ilk düğmeye basar
    ///   uzerine Turbo               fareyi bu yazının üstüne getirmiş gibi yapar
    ///   tamirhane 0 -0.05           garaj ayarı (Tn sırası), kaydırıcıyla aynı yoldan
    ///   para 1500 / parca 1 2       cepteki para / parçanın kademesi (Up sırası)
    ///   kamera 0..4                 oyunun kendi kameraları
    ///   bak x y z  hx hy hz [açı]   arabaya göre kamera yeri ve bakılan nokta (metre; z ileri, x sağ), arabayla gider
    ///   dunya x y z yön eğim [açı]  dünyada sabit kamera; y yerine +1.6 yazılırsa zeminden yükseklik
    ///   isinla x y z yön            arabayı bir yere koy; +.3 zeminden yükseklik
    ///   hiz 15 [3]                  arabaya ileri (ve istenirse sağa) hız ver (m/s)
    ///   sur gaz fren direksiyon [el]   sabit kumanda (0..1, direksiyon -1..1)
    ///   yol 13                      cadde ve çevre yolunda hiç bitmeyen tur, en çok bu hızla (m/s)
    ///   dur                         el freni
    ///   far 0|1 / arayuz 0|1        farlar / göstergeler
    ///   bekle 1.5                   oyun saniyesi
    ///   cek ad                      ekran görüntüsü: ad.jpg
    ///   film ad | film dur          saniyede 30 kare video; oyun zamanı sabit adımla akar, dene.sh kareleri ad.mp4 yapar
    ///   olc ad 3                    kare süreleri: ortalama, en kötü yüzde 1, işlemci ve ekran kartı
    ///   yaz ad                      arabanın o anki hız, açı, devir, vites, konum değerleri
    ///   ayar sis 0                  tek bir görüntü ayarını dener (adları Goruntu.cs içinde, Render.Ayar)
    ///   onar                        hasarı sıfırla
    public class TestBetik
    {
        readonly AutoTest t;
        string film;
        static Game G => Game.I;

        public TestBetik(AutoTest t) => this.t = t;

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        static int I(string s) => int.Parse(s, CultureInfo.InvariantCulture);

        public IEnumerator Run(string file)
        {
            foreach (var raw in File.ReadAllLines(file))
            {
                var line = raw.Split('#')[0].Trim();
                if (line == "")
                    continue;

                IEnumerator wait = null;
                try
                {
                    wait = Do(line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
                }
                catch (Exception e)
                {
                    t.Log($"HATA '{line}': {e.Message}");
                }

                if (wait != null)
                    yield return wait;
            }
        }

        IEnumerator Do(string[] a)
        {
            switch (a[0])
            {
                case "araba":
                    Araba(a[1], a.Length > 2 && a[2] == "mod");
                    return Kare(2);
                case "garaj":
                    G.cams.ozel = null;
                    G.ToGarage();
                    return Kare(2);
                case "sehir":
                    G.ToCity();
                    return Kare(2);
                case "pist":
                    G.ToCity(true);
                    return Kare(2);
                case "saat":
                    G.SetTod(I(a[1]));
                    return Kare(2);
                case "kalite":
                    G.Quality(I(a[1]));
                    return Kare(2);
                case "duzey":
                    G.data.real = Realism.Preset(I(a[1]));
                    G.phys.real = G.data.real;
                    return null;
                case "sekme":
                    G.ui.SendMessage("Tab", I(a[1]));
                    return Kare(2);
                case "tikla":
                    Tikla(string.Join(" ", a.Skip(1)));
                    return Kare(2);
                case "uzerine":
                    Uzerine(string.Join(" ", a.Skip(1)));
                    return Kare(2);
                case "tamirhane":
                    G.ui.AyarDegis(I(a[1]), F(a[2]));
                    return null;
                case "para":
                    G.data.money = I(a[1]);
                    return null;
                case "parca":
                    G.Car.up[I(a[1])] = I(a[2]);
                    G.Refresh();
                    return null;
                case "odak":
                    G.cams.Focus(I(a[1]));
                    return null;
                case "kamera":
                    G.cams.ozel = null;
                    G.cams.mode = I(a[1]);
                    return null;
                case "bak":
                    Bak(V(a, 1), V(a, 4), a.Length > 7 ? F(a[7]) : 45);
                    return null;
                case "dunya":
                    Dunya(Yer(a), Quaternion.Euler(F(a[5]), F(a[4]), 0), a.Length > 6 ? F(a[6]) : 60);
                    return null;
                case "isinla":
                    G.phys.Teleport(Yer(a), Quaternion.Euler(0, F(a[4]), 0));
                    return null;
                case "hiz":
                    Hiz(F(a[1]));
                    if (a.Length > 2)
                        G.phys.rb.linearVelocity += G.phys.transform.right * F(a[2]);
                    return null;
                case "sur":
                    Sur(F(a[1]), F(a[2]), F(a[3]), a.Length > 4 ? F(a[4]) : 0);
                    return null;
                case "yol":
                    Yol(F(a[1]));
                    return null;
                case "dur":
                    Sur(0, 0, 0, 1);
                    return null;
                case "far":
                    G.vis.lights = a[1] == "1";
                    return null;
                case "arayuz":
                    G.ui.doc.rootVisualElement.style.display = a[1] == "1" ? DisplayStyle.Flex : DisplayStyle.None;
                    return null;
                case "bekle":
                    return Bekle(F(a[1]));
                case "cek":
                    return t.Shot(a[1]);
                case "film":
                    FilmeAl(a[1] == "dur" ? null : a[1]);
                    return null;
                case "olc":
                    return Olc(a[1], F(a[2]));
                case "yaz":
                    Yaz(a.Length > 1 ? a[1] : "");
                    return null;
                case "ayar":
                    Render.Ayar(a[1], F(a[2]));
                    return Kare(2);
                case "onar":
                    G.dmg.Repair();
                    return null;
                default:
                    throw new Exception("bilinmeyen komut");
            }
        }

        static void Tikla(string yazi)
        {
            static bool Gorunur(VisualElement e)
            {
                for (; e != null; e = e.parent)
                    if (e.resolvedStyle.display == DisplayStyle.None)
                        return false;
                return true;
            }

            var b = G.ui.doc.rootVisualElement.Query<Button>().ToList().Find(q => q.text.StartsWith(yazi) && Gorunur(q));
            if (b == null)
                throw new Exception("ekranda böyle bir düğme yok");
            using var e = NavigationSubmitEvent.GetPooled();
            e.target = b;
            b.SendEvent(e);
        }

        /// Fareyi yazının üstüne getirmiş gibi: yazıya ve onu saran kartlara "fare girdi" olayı yollar
        static void Uzerine(string yazi)
        {
            var b = G.ui.doc.rootVisualElement.Query<TextElement>().ToList().Find(q => q.text.StartsWith(yazi) && q.worldBound.width > 1);
            if (b == null)
                throw new Exception("ekranda böyle bir yazı yok");
            for (VisualElement v = b; v != null; v = v.parent)
            {
                using var e = PointerEnterEvent.GetPooled();
                e.target = v;
                v.SendEvent(e);
            }
        }

        static Vector3 V(string[] a, int i) => new(F(a[i]), F(a[i + 1]), F(a[i + 2]));

        /// "x y z" konumu; y artı işaretiyle yazılmışsa o noktadaki en alçak yüzeye (yol, kaldırım) eklenir
        static Vector3 Yer(string[] a)
        {
            var p = V(a, 1);
            if (!a[2].StartsWith("+"))
                return p;

            float zemin = 1e9f;
            foreach (var h in Physics.RaycastAll(new Vector3(p.x, 60, p.z), Vector3.down, 100, 1, QueryTriggerInteraction.Ignore))
                zemin = Mathf.Min(zemin, h.point.y);
            if (zemin > 1e8f)
                throw new Exception("bu noktada zemin yok");

            p.y += zemin;
            return p;
        }

        static IEnumerator Bekle(float s)
        {
            yield return new WaitForSeconds(s);
        }

        static IEnumerator Kare(int n)
        {
            for (int i = 0; i < n; i++)
                yield return null;
        }

        static void Araba(string id, bool mod)
        {
            var yer = G.phys.transform.position;
            var yon = G.phys.transform.rotation;
            if (G.data.cars.All(c => c.id != id))
                throw new Exception("böyle bir araba yok");

            G.data.cars.RemoveAll(c => c.id == id);
            G.data.cars.Add(CarSave.New(CarSpec.Get(id)));
            G.data.car = id;
            G.Car.owned = true;
            if (mod)
                AutoTest.Mod(G.Car);
            G.Spawn();
            if (!G.inGarage)
            {
                G.phys.rb.isKinematic = false;
                G.phys.engineOn = true;
                G.phys.Teleport(yer + Vector3.up * .1f, yon);
            }
        }

        static void Bak(Vector3 yer, Vector3 hedef, float aci)
        {
            G.cams.ozel = cam =>
            {
                var c = G.vis.transform;
                var p = c.TransformPoint(yer);
                cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(c.TransformPoint(hedef) - p));
                cam.fieldOfView = aci;
                cam.nearClipPlane = .035f;
            };
        }

        static void Dunya(Vector3 p, Quaternion q, float aci)
        {
            G.cams.ozel = cam =>
            {
                cam.transform.SetPositionAndRotation(p, q);
                cam.fieldOfView = aci;
                cam.nearClipPlane = .1f;
            };
        }

        static void Hiz(float v)
        {
            var c = G.phys;
            c.rb.linearVelocity = c.transform.forward * v;
            foreach (var w in c.W)
                w.omega = v / c.tyreRadius;
            c.gear = v > 20 ? 3 : 2;
        }

        static void Sur(float gaz, float fren, float dir, float el)
        {
            Keys.auto = (c, dt) =>
            {
                c.inThr = gaz;
                c.inBrk = fren;
                c.inSteer = dir;
                c.inHand = el;
            };
        }

        static void Yol(float v)
        {
            Keys.auto = (c, dt) => TestYol.Sur(c, v);
        }

        void Yaz(string ad)
        {
            var c = G.phys;
            t.Log($"{ad}: hız {c.speed * 3.6f:F0} km/sa, kayma açısı {c.driftAngle:F0}, devir {c.rpm:F0}, vites {c.gear}, turbo {c.boost:F2} bar, yanal {c.latG:F2} g, boyuna {c.longG:F2} g, yer {c.transform.position}, yön {c.transform.eulerAngles.y:F0}, puan {G.drift:F0} x{G.combo:F1}, hasar {G.dmg.Total:F2}");
        }

        void FilmeAl(string ad)
        {
            film = ad;
            Time.captureFramerate = ad == null ? 0 : 30;
            if (ad != null)
                t.StartCoroutine(Kareler(ad));
        }

        IEnumerator Kareler(string ad)
        {
            for (int i = 1; film == ad; i++)
                yield return t.Shot($"{ad}_{i:D4}");
        }

        IEnumerator Olc(string ad, float s)
        {
            var kare = new List<float>();
            var ft = new FrameTiming[1];
            double cpu = 0, gpu = 0;
            int n = 0;
            float bitis = Time.unscaledTime + s;
            while (Time.unscaledTime < bitis)
            {
                yield return null;
                kare.Add(Time.unscaledDeltaTime * 1000);
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, ft) > 0)
                {
                    cpu += ft[0].cpuMainThreadFrameTime;
                    gpu += ft[0].gpuFrameTime;
                    n++;
                }
            }

            kare.Sort();
            float ort = kare.Average(), kotu = kare[Mathf.Min(kare.Count - 1, kare.Count * 99 / 100)];
            string sure = n > 0 ? $", işlemci {cpu / n:F1} ms, ekran kartı {gpu / n:F1} ms" : "";
            t.Log($"{ad}: ortalama {1000 / ort:F0} kare/sn ({ort:F1} ms), en kötü %1 {kotu:F1} ms, en uzun {kare[^1]:F0} ms{sure}, {Screen.width}x{Screen.height} %{Render.percent:F0}, kalite {G.data.quality}");
        }
    }
}
