using System;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Yanlama.EditorTools
{
    /// Fiziği sahnede oynatmadan hızlı sürme denemesi (düz zemin, sessiz).
    public static class PhysTest
    {
        static CarPhysics car;
        static float T;
        static void Run(float sec, Action<float> input, Action<float> each = null)
        {
            float t = 0;
            float dt = Time.fixedDeltaTime;
            while (t < sec)
            {
                input?.Invoke(t);
                car.Step();
                Physics.Simulate(dt);
                t += dt;
                T += dt;
                each?.Invoke(t);
            }
        }

        public static CarPhysics Spawn(string id, Vector3 at, Action<CarSave> mod = null, int level = 1)
        {
            var g = Object.Instantiate(Resources.Load<GameObject>("Cars/" + id));
            g.hideFlags = HideFlags.DontSave;
            var v = g.GetComponent<CarVisual>();
            var s = CarSpec.Get(id);
            var c = CarSave.New(s);
            mod?.Invoke(c);
            car = g.GetComponent<CarPhysics>();
            g.GetComponent<Rigidbody>().isKinematic = false;
            car.Setup(s, c, Realism.Preset(level), v.meta.axF, v.meta.axR, v.meta.tyreR, v.meta.track);
            car.Teleport(at, Quaternion.identity);
            return car;
        }

        public static string All(string ids = "atmaca,poyraz,lodos", bool full = true, int lv = 1)
        {
            var old = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            Time.fixedDeltaTime = .005f;
            var fl = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fl.name = "zemin_yol";
            fl.transform.position = new Vector3(0, 499.5f, 0);
            fl.transform.localScale = new Vector3(6000, 1, 6000);
            Physics.SyncTransforms();
            var o = new StringBuilder();
            try
            {
                foreach (var id in ids.Split(','))
                {
                    o.Append(One(id, false, lv));
                    if (full)
                        o.Append(One(id, true, lv));
                }
            }
            finally
            {
                Object.DestroyImmediate(fl);
                Physics.simulationMode = old;
            }

            return o.ToString();
        }

        static string One(string id, bool tuned, int lv)
        {
            var o = new StringBuilder();
            var at = new Vector3(0, 500.02f, 0);
            var c = Spawn(id, at, s =>
            {
                if (tuned)
                {
                    for (int i = 0; i < Up.N; i++)
                        s.up[i] = 3;
                    s.up[Up.Turbo] = 2;
                    s.tune[Tn.Boost] = 1;
                    s.tune[Tn.LockA] = .9f;
                    s.tune[Tn.LockD] = .6f;
                }
            }, lv);
            var pk = c.live.Peak();
            o.Append($"\n{id}{(tuned ? " TAM" : "")} {c.live.mass:F0}kg {pk.hp:F0}hp@{pk.hpRpm:F0} {pk.nm:F0}Nm@{pk.nmRpm:F0} | ");
            Run(1.5f, t =>
            {
            });
            o.Append($"durma y={c.transform.position.y - 500:F3} eğim={c.transform.eulerAngles.x:F2} rpm={c.rpm:F0} v={c.speed:F3} Fz={c.W[0].fz:F0}/{c.W[2].fz:F0} | ");
            float t60 = 0, t100 = 0, t200 = 0, vmax = 0;
            int gmax = 0;
            float slipMax = 0;
            bool bad = false;
            Run(tuned ? 32 : 45, t =>
            {
                c.inThr = 1;
            }, t =>
            {
                float k = c.speed * 3.6f;
                if (t60 == 0 && k > 60)
                    t60 = t;
                if (t100 == 0 && k > 100)
                    t100 = t;
                if (t200 == 0 && k > 200)
                    t200 = t;
                vmax = Mathf.Max(vmax, k);
                gmax = Mathf.Max(gmax, c.gear);
                slipMax = Mathf.Max(slipMax, c.W[2].slip);
                if (float.IsNaN(k))
                    bad = true;
            });
            o.Append($"0-60 {t60:F1} 0-100 {t100:F1} 0-200 {t200:F1} son {vmax:F0}km/s vites {gmax} patinaj {slipMax:F1} yanal {c.transform.position.x:F1}m {(bad ? "NaN!" : "")} | ");
            // 100'den fren
            c.Teleport(at, Quaternion.identity);
            c.inThr = 0;
            c.rb.linearVelocity = Vector3.forward * 27.8f;
            foreach (var w in c.W)
                w.omega = 27.8f / c.tyreRadius;
            c.gear = 3;
            Run(.4f, t =>
            {
            });
            float z0 = c.transform.position.z, v0 = c.speed, st = 0;
            Run(7, t =>
            {
                c.inBrk = 1;
            }, t =>
            {
                if (st == 0 && c.speed < .4f)
                    st = c.transform.position.z - z0;
            });
            o.Append($"fren {st * Mathf.Pow(27.8f / v0, 2):F1}m | ");
            c.inBrk = 0;
            // sabit daire: yanal g
            c.Teleport(at, Quaternion.identity);
            float g = 0, rl = 0;
            Run(14, t =>
            {
                c.inThr = c.speed < 17 ? .45f : .05f;
                c.inSteer = Mathf.Clamp01(t * .09f);
            }, t =>
            {
                g = Mathf.Max(g, Mathf.Abs(c.latG));
                rl = Mathf.Max(rl, Mathf.Abs(Mathf.DeltaAngle(0, c.transform.eulerAngles.z)));
            });
            o.Append($"yanal {g:F2}g yatma {rl:F1}° | ");
            // yanlama: 60 km/s, direksiyon + el freni, sonra gazla tut
            c.Teleport(at, Quaternion.identity);
            c.gear = 2;
            c.rb.linearVelocity = Vector3.forward * 17;
            foreach (var w in c.W)
                w.omega = 17 / c.tyreRadius;
            c.inSteer = 0;
            float maxA = 0, hold = 0, sum = 0;
            Run(7, t =>
            {
                c.inHand = t is> .3f and < .75f ? 1 : 0;
                c.inThr = t > .7f ? Mathf.Clamp01(.95f - Mathf.Max(0, Mathf.Abs(c.driftAngle) - 32) * .035f) : .2f;
                c.inSteer = t < 1.1f ? .9f : Mathf.Abs(c.driftAngle) < 24 ? .55f : 0;
            }, t =>
            {
                float a = Mathf.Abs(c.driftAngle);
                maxA = Mathf.Max(maxA, a);
                if (t > 1 && a > 14 && a < 75 && c.speed > 4)
                {
                    hold += Time.fixedDeltaTime;
                    sum += a * Time.fixedDeltaTime;
                }
            });
            o.Append($"yanlama tepe {maxA:F0}° süre {hold:F1}s ort {(hold > 0 ? sum / hold : 0):F0}° hız {c.speed * 3.6f:F0}");
            c.inThr = c.inSteer = c.inHand = 0;
            Object.DestroyImmediate(c.gameObject);
            return o.ToString();
        }
    }
}
