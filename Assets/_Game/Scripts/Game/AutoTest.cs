using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Yanlama
{
    /// Komut satırından "-otodeneme klasör" ile çalışır: oyunu kendi kendine sürer, görüntü ve kare hızı kaydeder, sessizdir.
    public class AutoTest : MonoBehaviour
    {
        string dir;
        int frames;
        float t0, worst;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Pre()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-otodeneme") < 0)
                return;

            // Denemede bilgisayardan hiç ses çıkmaz: ses, sahne yüklenmeden kesilir ve bir daha açılmaz.
            Game.Test = true;
            AudioListener.volume = 0;
            AudioListener.pause = true;
        }

        void Start()
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-otodeneme");
            if (i < 0)
            {
                enabled = false;
                return;
            }

            dir = a[i + 1];
            string plan = i + 2 < a.Length ? a[i + 2] : "hepsi";
            Directory.CreateDirectory(dir);
            StartCoroutine(Run(plan));
        }

        void Update()
        {
            frames++;
            worst = Mathf.Max(worst, Time.unscaledDeltaTime);
        }

        public void Log(string s)
        {
            File.AppendAllText(Path.Combine(dir, "rapor.txt"), s + "\n");
        }

        public IEnumerator Shot(string n)
        {
            yield return new WaitForEndOfFrame();
            var t = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(dir, n + ".jpg"), t.EncodeToJPG(88));
            Destroy(t);
        }

        IEnumerator Fps(string n, float s)
        {
            frames = 0;
            worst = 0;
            t0 = Time.unscaledTime;
            yield return new WaitForSecondsRealtime(s);
            Log($"{n}: {frames / (Time.unscaledTime - t0):F0} fps, en uzun kare {worst * 1000:F0} ms, hız {Game.I.phys.speed * 3.6f:F0}, y {Game.I.phys.transform.position}");
        }

        IEnumerator Run(string plan)
        {
            var g = Game.I;
            g.data.seenHelp = true;
            g.data.money = 200000;
            yield return new WaitForSecondsRealtime(2.5f);
            if (File.Exists(plan))
                yield return new TestBetik(this).Run(plan);
            if (plan is "hepsi" or "garaj")
            {
                yield return Shot("01_garaj");
                for (int k = 1; k < 5; k++)
                {
                    g.ui.SendMessage("Tab", k);
                    if (k == 1)
                        g.cams.Focus(4);
                    if (k == 2)
                        g.cams.Focus(1);
                    if (k == 3)
                        g.cams.Focus(3);
                    if (k == 4)
                        g.cams.Focus(5);
                    yield return new WaitForSecondsRealtime(1.3f);
                    yield return Shot($"02_garaj_{k}");
                }

                g.data.car = "poyraz";
                g.Car.owned = true;
                Mod(g.Car);
                g.Spawn();
                g.phys.engineOn = false;
                g.cams.Focus(0);
                g.ui.SendMessage("Tab", 0);
                yield return new WaitForSecondsRealtime(1.6f);
                yield return Shot("03_garaj_poyraz");
                g.cams.Focus(2);
                yield return new WaitForSecondsRealtime(1.3f);
                yield return Shot("04_garaj_arka");
                yield return Fps("garaj", 1.5f);
            }

            if (plan is "hepsi" or "sur")
            {
                g.data.car = "poyraz";
                g.Car.owned = true;
                Mod(g.Car);
                g.Spawn();
                g.data.tod = 0;
                g.ToCity();
                float t = 0;
                Keys.auto = (c, dt) =>
                {
                    t += dt;
                    c.inThr = t > .5f ? .55f : 0;
                    c.inBrk = 0;
                    c.inHand = 0;
                    c.inSteer = Path_(c);
                    if (c.speed > 13)
                        c.inThr = .12f;
                };
                for (int m = 0; m < 5; m++)
                {
                    g.cams.mode = m;
                    yield return new WaitForSecondsRealtime(1.6f);
                    yield return Shot($"1{m}_surus");
                    yield return Fps(Cams.Names[m], 1.2f);
                }

                g.cams.mode = 0;
                g.SetTod(1);
                yield return new WaitForSecondsRealtime(1.5f);
                yield return Shot("20_ikindi");
                g.SetTod(2);
                yield return new WaitForSecondsRealtime(1.5f);
                yield return Shot("21_gunbatimi");
                g.SetTod(3);
                yield return new WaitForSecondsRealtime(2f);
                yield return Shot("22_gece");
                yield return Fps("gece", 1.2f);
                g.cams.mode = 3;
                yield return new WaitForSecondsRealtime(1.5f);
                yield return Shot("23_gece_ic");
            }

            if (plan is "hepsi" or "drift")
            {
                g.data.car = "poyraz";
                g.Car.owned = true;
                Mod(g.Car);
                g.Spawn();
                g.data.tod = 1;
                g.ToCity(true);
                g.cams.mode = 0;
                float t = 0;
                Keys.auto = (c, dt) =>
                {
                    t += dt;
                    float a = Mathf.Abs(c.driftAngle);
                    c.inBrk = 0;
                    c.inHand = t > 1.9f && t < 2.35f ? 1 : 0;
                    c.inThr = t < 1.8f ? 1 : t < 2.4f ? .3f : Mathf.Clamp01(1f - Mathf.Max(0, a - 34) * .035f);
                    c.inSteer = t < 1.7f ? 0 : t < 2.6f ? .9f : a < 26 ? .6f : .1f;
                };
                yield return new WaitForSecondsRealtime(4.2f);
                yield return Shot("30_drift");
                yield return Fps("drift", 1.5f);
                yield return Shot("31_drift");
                g.cams.mode = 3;
                yield return new WaitForSecondsRealtime(1.2f);
                yield return Shot("32_drift_ic");
                Log($"drift puanı {g.drift:F0} x{g.combo:F1} açı {g.phys.driftAngle:F0} hız {g.phys.speed * 3.6f:F0}");
            }

            if (plan is "hepsi" or "carp")
            {
                g.data.car = "atmaca";
                g.Spawn();
                g.data.tod = 0;
                g.ToCity();
                g.cams.mode = 0;
                var c = g.phys;
                Keys.auto = (q, dt) =>
                {
                    q.inThr = 1;
                    q.inBrk = 0;
                    q.inSteer = 0;
                };
                var tr = g.spawn;
                c.Teleport(tr.position + Vector3.up * .15f, tr.rotation * Quaternion.Euler(0, 62, 0));
                c.rb.linearVelocity = c.transform.forward * 15;
                foreach (var w in c.W)
                    w.omega = 15 / c.tyreRadius;
                c.gear = 2;
                float m0 = worst;
                frames = 0;
                worst = 0;
                yield return new WaitForSecondsRealtime(1.6f);
                Log($"çarpma karesi {worst * 1000:F0} ms, hasar {g.dmg.Total:F2}, motor {c.engineHp:F2}, isabet {g.Car.hits.Count}");
                Keys.auto = (q, dt) =>
                {
                    q.inThr = 0;
                    q.inBrk = 0;
                    q.inHand = 1;
                };
                Keys.look = Vector2.zero;
                g.cams.enabled = false;
                var ct = g.cams.cam.transform;
                ct.position = c.transform.TransformPoint(new Vector3(2.6f, 1.5f, 3.6f));
                if (Physics.Linecast(c.transform.position + Vector3.up, ct.position, out var hh, 1))
                    ct.position = Vector3.Lerp(c.transform.position + Vector3.up, hh.point, .9f);
                ct.LookAt(c.transform.position + c.transform.forward * .8f + Vector3.up * .5f);
                yield return new WaitForSecondsRealtime(1f);
                yield return Shot("40_hasar");
                ct.position = c.transform.TransformPoint(new Vector3(-2.8f, 1.6f, 3.0f));
                ct.LookAt(c.transform.position + c.transform.forward * .8f + Vector3.up * .5f);
                yield return new WaitForSecondsRealtime(.8f);
                yield return Shot("41_hasar");
                g.cams.enabled = true;
                Log("tamir " + g.dmg.RepairCost());
                g.dmg.Repair();
            }

            Log("bitti");
            Application.Quit();
        }

        public static void Mod(CarSave c)
        {
            c.up = new[]{2, 2, 2, 2, 2, 2, 2, 1, 1, 2};
            c.lip = c.skirt = c.diffuser = c.flares = c.vents = c.strip = c.cage = c.gauge = true;
            c.rear = 2;
            c.seat = c.wheel = 1;
            c.rim = 1;
            c.rimR = .215f;
            c.neon = 2;
            c.paint = new Color(.04f, .17f, .50f);
            foreach (var(k, v)in new[]{(Tn.HF, -.045f), (Tn.HR, -.035f), (Tn.SF, 1.7f), (Tn.SR, 1.25f), (Tn.CF, -4.5f), (Tn.CR, -1f), (Tn.PR, 2.6f), (Tn.LockA, .92f), (Tn.LockD, .75f), (Tn.Boost, .8f)})
                c.tune[k] = v;
        }

        /// caddede şeridi izler
        public static float Path_(CarPhysics c)
        {
            var p = c.transform.position;
            var l = c.transform.forward;
            float best = 1e9f;
            Vector3 tgt = p + l * 12;
            Vector3[] a = {new(-90, 0, -8), new(-60, 0, -6), new(-28, 0, -2.5f), new(-19, 0, -13), new(0, 0, -15), new(19, 0, -9), new(30, 0, -2), new(60, 0, 0), new(100, 0, 0), new(150, 0, -5), new(195, 0, -16)};
            for (int i = 0; i < a.Length - 1; i++)
                for (int k = 0; k < 12; k++)
                {
                    var q = Vector3.Lerp(a[i], a[i + 1], k / 12f);
                    q.y = p.y;
                    float d = Mathf.Abs(Vector3.Distance(q, p) - 10);
                    if (Vector3.Dot(q - p, l) > 0 && d < best)
                    {
                        best = d;
                        tgt = q;
                    }
                }

            float an = Vector3.SignedAngle(l, tgt - p, Vector3.up);
            return Mathf.Clamp(an / 22, -1, 1);
        }
    }
}
