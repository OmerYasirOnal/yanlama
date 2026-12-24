using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Yanlama
{
    /// Aracın görünen yüzü: parçalar, boya, jant, gösterge ibreleri, farlar.
    public class CarVisual : MonoBehaviour
    {
        [Serializable]
        public class Meta
        {
            public string title;
            public float axF, axR, tyreR, track, archR;
            public float[] eye;
        }

        public string id;
        public Meta meta;
        public Vector3[] bulbs, exhausts;
        public Vector3 tail, plateR;
        public Mesh[] rims;
        public Mesh disc, caliper;
        public Material[][] dummy;
        public Material[] rimMats0, rimMats1, rimMats2, rimMats3, discMats, calMats;
        public Material tyreMat, crackMat;
        public Mesh chassisHull, cabinHull;
        public float length, width, roof;
        [NonSerialized]
        public CarSave save;
        [NonSerialized]
        public CarSpec spec;
        [NonSerialized]
        public CarPhysics phys;
        public Dictionary<string, Transform> P = new();
        readonly Dictionary<string, Material> inst = new();
        Transform[] hub = new Transform[4], spin = new Transform[4];
        Transform steer, steerS, nR, nS, nF, nT, nB, shifter, hand, mirror;
        Quaternion qSteer, qShift, qHand;
        Light[] head, brakeL;
        float farYol = 14;      // farın önündeki açıklık, metre
        Light[] neonL;
        float aR, aS, aT, aB;
        Vector3 shiftV;
        public Vector3 Eye => new(meta.eye[0], meta.eye[1], meta.eye[2]);
        public bool lights, highBeam, hazard;
        /// Kırılan far: 0 sol, 1 sağ.
        public readonly bool[] headOff = new bool[2];
        /// Ezilen burnun ya da arkanın ittiği tekerin yerinden kayması (metre, arabanın ekseninde).
        public readonly Vector3[] tekerKay = new Vector3[4];
        readonly Vector3[] hubYer = new Vector3[4];
        bool built;
        public static readonly string[] RimNames = {"Sac jant", "Yıldız", "Örgü", "Altı kol"};
        public static readonly string[] Finish = {"Metalik", "Düz", "Mat", "İnci", "Krom"};
        public static readonly Color[] Neon = {Color.black, new(.1f, .35f, 1), new(.75f, .08f, 1), new(.05f, 1, .35f), new(1, .08f, .08f), new(.1f, 1, 1)};
        public Transform Hub(int i) => hub[i];
        public Material Mat(string n) => inst.TryGetValue(n, out var m) ? m : null;
        void Cache()
        {
            if (built)
                return;
            built = true;
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t == transform)
                    continue;
                var n = t.name;
                var p = t.parent;
                while (p != transform)
                {
                    n = p.name + "/" + n;
                    p = p.parent;
                }

                P[n] = t;
            }

            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
                r.sharedMaterials = Inst(r.sharedMaterials);
            steer = P["interior/steer"];
            steerS = P["interior/steer_sport"];
            qSteer = Quaternion.Euler(22, 0, 0);
            nR = P["interior/needle_rpm"];
            nS = P["interior/needle_speed"];
            nF = P["interior/needle_fuel"];
            nT = P["interior/needle_temp"];
            nB = P["interior/boost/needle_boost"];
            shifter = P["interior/shifter"];
            hand = P["interior/handbrake"];
            mirror = P["interior/mirror_in"];
            for (int i = 0; i < 4; i++)
            {
                hub[i] = new GameObject("teker" + i).transform;
                hub[i].SetParent(transform, false);
                spin[i] = new GameObject("donen").transform;
                spin[i].SetParent(hub[i], false);
            }

            head = new Light[2];
            for (int i = 0; i < 2; i++)
            {
                var g = new GameObject("far");
                g.transform.SetParent(transform, false);
                var b = bulbs[0];
                g.transform.localPosition = new Vector3((i == 0 ? -1 : 1) * b.x, b.y, b.z + .06f);
                g.transform.localRotation = Quaternion.Euler(2.2f, i == 0 ? -1.5f : 1.5f, 0);
                var l = g.AddComponent<Light>();
                l.type = LightType.Spot;
                var h = g.AddHDLight(LightType.Spot);
                l.spotAngle = FarDeseni.Koni;
                h.innerSpotPercent = 90;
                h.SetCookie(FarDeseni.Doku);
                l.lightUnit = LightUnit.Candela;
                l.intensity = FarDeseni.Tepe;
                l.range = 75;
                l.color = new Color(1, .91f, .76f);
                l.shadows = i == 0 ? LightShadows.Soft : LightShadows.None;
                h.shapeRadius = .05f;
                h.volumetricDimmer = .6f;
                l.enabled = false;
                head[i] = l;
            }

            brakeL = new Light[1];
            {
                var g = new GameObject("stop");
                g.transform.SetParent(transform, false);
                g.transform.localPosition = new Vector3(0, tail.y, tail.z - .25f);
                g.transform.localRotation = Quaternion.Euler(12, 180, 0);
                var l = g.AddComponent<Light>();
                l.type = LightType.Spot;
                var h = g.AddHDLight(LightType.Spot);
                l.spotAngle = 150;
                l.lightUnit = LightUnit.Candela;
                l.range = 9;
                l.color = new Color(1, .07f, .04f);
                l.shadows = LightShadows.None;
                h.volumetricDimmer = .4f;
                l.enabled = false;
                brakeL[0] = l;
            }

            // Neon: marşpiyellerin altında aşağı bakan dört geniş koni. Tabanın altında durduğu için yalnız yolu boyar.
            neonL = new Light[4];
            for (int i = 0; i < 4; i++)
            {
                var g = new GameObject("neon");
                g.transform.SetParent(transform, false);
                g.transform.localPosition = new Vector3(i % 2 == 0 ? -.72f : .72f, .15f, i < 2 ? .62f : -.62f);
                g.transform.localRotation = Quaternion.Euler(90, 0, 0);
                var l = g.AddComponent<Light>();
                l.type = LightType.Spot;
                var h = g.AddHDLight(LightType.Spot);
                l.spotAngle = 172;
                h.innerSpotPercent = 85;
                l.lightUnit = LightUnit.Candela;
                l.intensity = 7;
                l.range = 2.2f;
                l.shadows = LightShadows.None;
                h.shapeRadius = .08f;
                h.affectsVolumetric = false;
                l.enabled = false;
                neonL[i] = l;
            }
        }

        Material[] Inst(Material[] a)
        {
            var o = new Material[a.Length];
            for (int i = 0; i < a.Length; i++)
            {
                var m = a[i];
                if (!m)
                    continue;
                var n = m.name;
                if (n is "paint" or "kit" or "rim" or "rimlip" or "caliper" or "glass" or "bulb_head" or "bulb_head_l" or "tail_red" or "tail_white" or "tail_amber" or "neon" or "radio" or "valvecover" || n.StartsWith("gauge"))
                {
                    if (!inst.TryGetValue(n, out var q))
                    {
                        q = new Material(m)
                        {name = n};
                        inst[n] = q;
                    }

                    o[i] = q;
                }
                else
                    o[i] = m;
            }

            return o;
        }

        void On(string n, bool v)
        {
            if (P.TryGetValue(n, out var t))
                t.gameObject.SetActive(v);
        }

        public void Apply(CarSpec s, CarSave c)
        {
            Cache();
            save = c;
            spec = s;
            phys = GetComponent<CarPhysics>();
            var live = Live.From(s, c);
            On("kit_lip", c.lip);
            On("kit_skirt", c.skirt);
            On("kit_diffuser", c.diffuser);
            On("kit_flares_f", c.flares);
            On("kit_flares_r", c.flares);
            On("hood/kit_vents", c.vents);
            On("kit_sunstrip", c.strip);
            On("kit_ducktail", c.rear == 1);
            On("kit_wing", c.rear == 2);
            On("kit_neon", c.neon > 0);
            On("kit_turbo", c.up[Up.Turbo] > 0 || s.turbo);
            On("engine_na", !(c.up[Up.Turbo] > 0 || s.turbo));
            On("interior/steer", c.wheel == 0);
            On("interior/steer_sport", c.wheel == 1);
            On("interior/seats", c.seat == 0);
            On("interior/seats_sport", c.seat == 1);
            On("interior/rearseat", c.up[Up.Weight] == 0 && !c.cage);
            On("interior/cage", c.cage);
            On("interior/boost", c.gauge && c.HasTurbo);
            SetPaint(c.paint, c.finish);
            var rm = Mat("rim");
            if (rm)
            {
                rm.SetColor("_BaseColor", c.rimCol);
                rm.SetFloat("_Metallic", c.rimCol.maxColorComponent < .15f ? .3f : .92f);
            }

            var gl = Mat("glass");
            if (gl)
            {
                var k = Color.Lerp(new Color(.05f, .07f, .06f), new Color(.008f, .008f, .01f), c.tint);
                k.a = Mathf.Lerp(.10f, .90f, c.tint);
                gl.SetColor("_BaseColor", k);
            }

            var ws = P["body/glass_ws"].GetComponent<MeshRenderer>();
            if (!clearGlass && gl)
            {
                clearGlass = new Material(gl)
                {name = "glass_on"};
                var k = new Color(.05f, .07f, .06f, .08f);
                clearGlass.SetColor("_BaseColor", k);
            }

            if (ws.sharedMaterial == gl)
                ws.sharedMaterial = clearGlass;
            var ne = Mat("neon");
            if (ne)
                ne.SetColor("_EmissiveColor", Neon[c.neon].linear * 1200);
            foreach (var l in neonL)
            {
                l.enabled = c.neon > 0;
                l.color = Neon[c.neon];
            }

            Wheels(s, c, live);
        }

        Material clearGlass;
        public void SetPaint(Color c, int f)
        {
            var m = Mat("paint");
            if (!m)
                return;
            m.SetColor("_BaseColor", c);
            (float me, float sm, float co, float n) = f switch
            {
                0 => (.45f, .70f, 1f, .16f),
                1 => (0f, .62f, 1f, 0f),
                2 => (.12f, .36f, 0f, .04f),
                3 => (.62f, .74f, 1f, .30f),
                _ => (1f, .955f, 0f, 0f)};
            m.SetFloat("_Metallic", me);
            m.SetFloat("_Smoothness", sm);
            m.SetFloat("_CoatMask", co);
            m.SetFloat("_NormalScale", n);
            m.SetFloat("_MetallicRemapMax", me);
        }

        void Wheels(CarSpec s, CarSave c, Live l)
        {
            var rm = c.rim switch
            {
                0 => rimMats0,
                1 => rimMats1,
                2 => rimMats2,
                _ => rimMats3
            };
            for (int i = 0; i < 4; i++)
            {
                bool f = i < 2, left = i % 2 == 0;
                float tw = f ? l.tyreWF : l.tyreWR, poke = c.flares ? .035f : 0;
                hubYer[i] = new Vector3((left ? -1 : 1) * (meta.track + poke), meta.tyreR, f ? meta.axF : meta.axR);
                hub[i].localPosition = hubYer[i] + tekerKay[i];
                foreach (Transform t in hub[i])
                    if (t != spin[i])
                        Kill(t.gameObject);
                foreach (Transform t in spin[i])
                    Kill(t.gameObject);
                spin[i].localRotation = Quaternion.identity;
                GameObject Add(Transform p, Mesh m, Material[] ms, Vector3 sc)
                {
                    var g = new GameObject(m.name);
                    g.transform.SetParent(p, false);
                    g.transform.localScale = sc;
                    g.transform.localRotation = Quaternion.Euler(0, left ? 180 : 0, 0);
                    g.AddComponent<MeshFilter>().sharedMesh = m;
                    g.AddComponent<MeshRenderer>().sharedMaterials = Inst(ms);
                    return g;
                }

                Add(spin[i], rims[c.rim], rm, new Vector3(tw * .98f, c.rimR, c.rimR));
                Add(spin[i], TyreMesh.Get(c.rimR, meta.tyreR, tw, tw * .98f), new[]{tyreMat}, Vector3.one);
                float ds = (.82f + .05f * c.up[Up.Brakes]) * Mathf.Min(1.1f, c.rimR / .19f);
                Add(spin[i], disc, discMats, new Vector3(1, ds, ds));
                var cg = Add(hub[i], caliper, calMats, new Vector3(1, ds, ds));
                cg.name = "kaliper";
            }
        }

        static void Kill(GameObject g)
        {
            g.SetActive(false);
            g.transform.SetParent(null);
            if (Application.isPlaying)
                Destroy(g);
            else
                DestroyImmediate(g);
        }

        static void Em(Material m, Color c, float n)
        {
            if (m)
                m.SetColor("_EmissiveColor", c.linear * n);
        }

        public void SetLights(bool brk, bool rev, float dt)
        {
            bool night = lights;
            float hz = hazard && Time.time % .8f < .4f ? 1 : 0;
            float bulb = night ? highBeam ? 90000 : 42000 : 0;
            Em(Mat("bulb_head_l"), new Color(1, .93f, .80f), headOff[0] ? 0 : bulb);
            Em(Mat("bulb_head"), new Color(1, .93f, .80f), headOff[1] ? 0 : bulb);
            Em(Mat("tail_red"), new Color(1, .06f, .03f), brk ? 5200 : night ? 700 : 0);
            Em(Mat("tail_white"), Color.white, rev ? 2600 : 0);
            Em(Mat("tail_amber"), new Color(1, .5f, .05f), hz * 4000);
            if (!clr)
            {
                clr = true;
            }

            if (night)
            {   // Duvarın ya da ağacın dibinde far kısılır: göz yakına alışır, yüzey bembeyaz yanmaz
                float acik = 14;
                var o = transform.TransformPoint(new Vector3(0, bulbs[0].y, bulbs[0].z - .4f));
                if (Physics.SphereCast(o, .3f, transform.forward, out var k, 14, ~((1 << 9) | (1 << 8) | (1 << 5) | (1 << 2)), QueryTriggerInteraction.Ignore))
                    acik = k.distance;
                farYol = Mathf.Lerp(farYol, acik, 1 - Mathf.Exp(-dt * 6));
            }

            float kis = Mathf.Clamp(130 * (farYol + .4f) * (farYol + .4f) / FarDeseni.Tepe, .01f, 1);
            for (int i = 0; i < 2; i++)
            {
                var h = head[i];
                h.enabled = night && !headOff[i];
                h.intensity = FarDeseni.Tepe * kis * (highBeam ? 2 : 1);
                h.transform.localRotation = Quaternion.Euler(highBeam ? -1.6f : .3f, h.transform.localPosition.x < 0 ? -1.5f : 1.5f, 0);
            }

            brakeL[0].enabled = brk || night;
            brakeL[0].intensity = brk ? 60 : 8;
            foreach (var kv in inst)
                if (kv.Key.StartsWith("gauge"))
                    kv.Value.SetColor("_EmissiveColor", new Color(1, .93f, .82f) * (night ? 14 : 160));
            Em(Mat("radio"), Color.white, night ? 20 : 200);
        }

        bool clr;
        public void Tick(float dt)
        {
            if (!phys || phys.live == null)
                return;
            float br = phys.inBrk;
            bool rev = phys.gear < 0;
            SetLights((rev ? phys.inThr : br) > .05f && phys.real != null, rev, dt);
            for (int i = 0; i < 4; i++)
            {
                var w = phys.W[i];
                var p = hub[i].localPosition;
                p.y = Mathf.Lerp(p.y, w.y, 1 - Mathf.Exp(-dt * 60));
                p.x = hubYer[i].x + tekerKay[i].x;
                p.z = hubYer[i].z + tekerKay[i].z;
                hub[i].localPosition = p;
                float cam = (w.front ? phys.live.camF : phys.live.camR) * (w.left ? 1 : -1);
                hub[i].localRotation = Quaternion.Euler(0, w.steer, 0) * Quaternion.Euler(0, 0, cam + (w.left ? -1 : 1) * w.bent * .6f);
                ang[i] = Mathf.Repeat(ang[i] + w.omega * Mathf.Rad2Deg * dt, 360);
                spin[i].localRotation = Quaternion.Euler(ang[i], 0, 0);
            }

            float sw = -phys.steerDeg * Mathf.Lerp(15f, 11f, phys.live.maxSteer / 60);
            steer.localRotation = steerS.localRotation = qSteer * Quaternion.Euler(0, 0, sw);
            steerWheel = sw;
            int k = Array.IndexOf(CarSpec.All, spec);
            float rm = k == 1 ? 9000 : 8000, sm = k == 0 ? 220 : 260;
            aR = Mathf.Lerp(aR, phys.rpm / rm, 1 - Mathf.Exp(-dt * 18));
            aS = Mathf.Lerp(aS, Mathf.Abs(phys.speed) * 3.6f / sm, 1 - Mathf.Exp(-dt * 9));
            aT = Mathf.InverseLerp(40, 130, phys.engineHeat);
            aB = Mathf.Lerp(aB, phys.boost / 2f, 1 - Mathf.Exp(-dt * 14));
            static Quaternion N(float v, float r = 130) => Quaternion.Euler(0, 0, -Mathf.Lerp(-r, r, Mathf.Clamp01(v)));
            nR.localRotation = Tilt(nR) * N(aR);
            nS.localRotation = Tilt(nS) * N(aS);
            nF.localRotation = Tilt(nF) * N(.72f, 60);
            nT.localRotation = Tilt(nT) * N(aT, 60);
            nB.localRotation = N(aB);
            var sv = phys.shifting ? Vector3.zero : GearPos(phys.gear);
            shiftV = Vector3.Lerp(shiftV, sv, 1 - Mathf.Exp(-dt * 16));
            shifter.localRotation = Quaternion.Euler(shiftV.x, 0, shiftV.z);
            hand.localRotation = Quaternion.Slerp(hand.localRotation, Quaternion.Euler(phys.inHand > .3f ? -24 : 0, 0, 0), 1 - Mathf.Exp(-dt * 18));
        }

        readonly float[] ang = new float[4];
        public float steerWheel;
        static Quaternion Tilt(Transform t) => Quaternion.identity;
        static Vector3 GearPos(int g) => g switch
        {
            0 => Vector3.zero,
            -1 => new Vector3(-11, 0, -11),
            1 => new Vector3(11, 0, 8),
            2 => new Vector3(-11, 0, 8),
            3 => new Vector3(11, 0, 0),
            4 => new Vector3(-11, 0, 0),
            _ => new Vector3(11, 0, -9)};
        void OnDestroy()
        {
            foreach (var m in inst.Values)
                if (m)
                {
                    if (Application.isPlaying)
                        Destroy(m);
                    else
                        DestroyImmediate(m);
                }
        }
    }
}
