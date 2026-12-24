using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Yanlama
{
    /// Lastik dumanı, toz, kıvılcım, egzoz alevi, buhar ve asfalttaki lastik izleri.
    public class CarFx : MonoBehaviour
    {
        public CarPhysics phys;
        public CarVisual vis;
        ParticleSystem smoke, dust, spark, flame, steam;
        float[] acc = new float[4];
        Light flash;
        Transform[] alev;
        float flashT, steamA;
        static Material M(string n) => Resources.Load<Material>("Fx/" + n);
        const int MAX = 3000;
        Mesh skid;
        Vector3[] sv = new Vector3[MAX * 2];
        Vector3[] sn = new Vector3[MAX * 2];
        Vector2[] su = new Vector2[MAX * 2];
        Color[] sc = new Color[MAX * 2];
        int[] st = new int[MAX * 6];
        int head;
        readonly int[] last = {-1, -1, -1, -1};
        readonly Vector3[] lp = new Vector3[4];
        readonly Vector3[] ld = new Vector3[4];     // son parçanın yönü
        readonly float[] dist = new float[4];
        bool dirty;
        GameObject skidGo;
        public float smokeScale = 1;
        readonly ParticleSystem.Particle[] near = new ParticleSystem.Particle[700];
        Transform cam;
        ParticleSystem PS(string n, string mat, int max, bool stretch = false)
        {
            var g = new GameObject(n);
            g.transform.SetParent(transform.parent, false);
            var p = g.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = p.main;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.maxParticles = max;
            m.playOnAwake = false;
            m.loop = true;
            m.startSpeed = 0;
            var e = p.emission;
            e.enabled = false;
            var s = p.shape;
            s.enabled = false;
            var r = g.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = M(mat);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.maxParticleSize = 4;
            if (stretch)
            {
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = .035f;
                r.lengthScale = 1.2f;
            }

            p.Play();
            return p;
        }

        static void Fade(ParticleSystem p, AnimationCurve size, float a0)
        {
            var s = p.sizeOverLifetime;
            s.enabled = true;
            s.size = new ParticleSystem.MinMaxCurve(1, size);
            var c = p.colorOverLifetime;
            c.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[]{new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1)}, new[]{new GradientAlphaKey(0, 0), new GradientAlphaKey(a0, .08f), new GradientAlphaKey(a0 * .55f, .45f), new GradientAlphaKey(0, 1)});
            c.color = g;
            var ro = p.rotationOverLifetime;
            ro.enabled = true;
            ro.z = new ParticleSystem.MinMaxCurve(-.5f, .5f);
        }

        public void Init(CarPhysics p, CarVisual v)
        {
            phys = p;
            vis = v;
            smoke = PS("duman", "duman", near.Length);
            smoke.GetComponent<ParticleSystemRenderer>().maxParticleSize = 1.1f;
            Fade(smoke, new AnimationCurve(new Keyframe(0, .16f, 0, 2.4f), new Keyframe(.3f, .62f), new Keyframe(1, 1)), .56f);
            var li = smoke.limitVelocityOverLifetime;
            li.enabled = true;
            li.limit = 1.2f;
            li.dampen = .10f;
            dust = PS("toz", "duman", 300);
            Fade(dust, new AnimationCurve(new Keyframe(0, .3f), new Keyframe(1, 1)), .30f);
            steam = PS("buhar", "duman", 200);
            Fade(steam, new AnimationCurve(new Keyframe(0, .25f), new Keyframe(1, 1)), .45f);
            spark = PS("kivilcim", "kivilcim", 400, true);
            var sm = spark.main;
            sm.gravityModifier = 1.3f;
            var co = spark.collision;
            co.enabled = true;
            co.type = ParticleSystemCollisionType.World;
            co.bounce = .4f;
            co.dampen = .3f;
            co.collidesWith = 1;
            flame = PS("alev", "alev_parilti", 60);
            Fade(flame, new AnimationCurve(new Keyframe(0, .4f), new Keyframe(1, 1)), 1);
            var fg = new GameObject("alev_isik");
            fg.transform.SetParent(transform, false);
            fg.transform.localPosition = v.exhausts[0] + Vector3.back * .2f;
            flash = fg.AddComponent<Light>();
            flash.type = LightType.Point;
            fg.AddHDLight(LightType.Point);
            flash.lightUnit = UnityEngine.Rendering.LightUnit.Lumen;
            flash.intensity = 4000;
            flash.range = 6;
            flash.color = new Color(1, .55f, .2f);
            flash.enabled = false;
            alev = new Transform[v.exhausts.Length];
            for (int i = 0; i < alev.Length; i++)
                alev[i] = AlevYap(v.exhausts[i]);
            skidGo = new GameObject("izler");
            skidGo.transform.SetParent(transform.parent, false);
            skid = new Mesh{name = "izler", indexFormat = UnityEngine.Rendering.IndexFormat.UInt16};
            skid.MarkDynamic();
            skidGo.AddComponent<MeshFilter>().sharedMesh = skid;
            var mr = skidGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = M("iz");
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            p.onBackfire += Backfire;
        }

        public void Clear()
        {
            smoke.Clear();
            dust.Clear();
            head = 0;
            System.Array.Clear(st, 0, st.Length);
            System.Array.Clear(sc, 0, sc.Length);
            for (int i = 0; i < 4; i++)
                last[i] = -1;
            skid.Clear();
        }

        void OnDestroy()
        {
            foreach (var p in new[]{smoke, dust, spark, flame, steam})
                if (p)
                    Destroy(p.gameObject);
            if (skidGo)
                Destroy(skidGo);
            if (skid)
                Destroy(skid);
        }

        static Mesh alevAg;

        /// Egzoz ağzından geriye uzanan alev dili: eksen çevresinde üç çapraz kart, her açıdan dolu görünür.
        Transform AlevYap(Vector3 yer)
        {
            if (!alevAg)
            {
                var v = new Vector3[12];
                var uv = new Vector2[12];
                var t = new int[18];
                for (int i = 0; i < 3; i++)
                {
                    var yan = Quaternion.Euler(0, 0, 60 * i) * Vector3.right * .5f;
                    int k = i * 4;
                    (v[k], v[k + 1], v[k + 2], v[k + 3]) = (-yan, yan, yan + Vector3.back, -yan + Vector3.back);
                    (uv[k], uv[k + 1], uv[k + 2], uv[k + 3]) = (new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
                    int[] q = {0, 1, 2, 0, 2, 3};
                    for (int j = 0; j < 6; j++)
                        t[i * 6 + j] = k + q[j];
                }

                alevAg = new Mesh{name = "alev", vertices = v, uv = uv, triangles = t};
                alevAg.RecalculateNormals();
                alevAg.RecalculateBounds();
            }

            var g = new GameObject("alev_dili");
            g.transform.SetParent(transform, false);
            g.transform.localPosition = yer + Vector3.back * .04f;
            g.AddComponent<MeshFilter>().sharedMesh = alevAg;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = M("alev");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.SetActive(false);
            return g.transform;
        }

        public void Backfire()
        {
            foreach (var e in vis.exhausts)
                for (int i = 0; i < 2; i++)
                    flame.Emit(new ParticleSystem.EmitParams{position = transform.TransformPoint(e + Vector3.back * (.08f + i * .12f)), velocity = phys.rb.linearVelocity - transform.forward, startSize = Random.Range(.26f, .40f), startLifetime = Random.Range(.08f, .13f), rotation = Random.Range(0, 360f)}, 1);
            flash.intensity = Env.I && Env.I.Night ? 90 : 4000;    // gece göz karanlığa alışık, aynı ışık her yeri yakar
            flash.enabled = true;
            flashT = .11f;
        }

        /// Alev her karede boy ve genişlik değiştirir, sönerken kısalır.
        void AlevOynat()
        {
            bool yan = flashT > 0;
            float s = Mathf.Clamp01(flashT / .06f);
            foreach (var a in alev)
            {
                if (a.gameObject.activeSelf != yan)
                    a.gameObject.SetActive(yan);
                if (!yan)
                    continue;
                float en = Random.Range(.13f, .19f) * Mathf.Lerp(.6f, 1, s);
                a.localScale = new Vector3(en, en, Random.Range(.36f, .58f) * Mathf.Lerp(.35f, 1, s));
                a.localRotation = Quaternion.Euler(0, 0, Random.Range(0, 60f));
            }
        }

        public void Impact(Vector3 p, Vector3 n, float dv)
        {
            int c = Mathf.Clamp((int)(dv * 7), 3, 60);
            var v = phys.rb.GetPointVelocity(p);
            for (int i = 0; i < c; i++)
                spark.Emit(new ParticleSystem.EmitParams{position = p, velocity = v * Random.Range(.1f, .7f) + n * Random.Range(.5f, 3) + Random.insideUnitSphere * (1 + dv * .5f), startSize = Random.Range(.010f, .022f), startLifetime = Random.Range(.25f, .9f)}, 1);
            if (dv > 3)
                for (int i = 0; i < 6; i++)
                    dust.Emit(new ParticleSystem.EmitParams{position = p + Random.insideUnitSphere * .3f, velocity = Random.insideUnitSphere, startSize = 1.4f, startLifetime = 1.2f, startColor = new Color(.7f, .68f, .64f, .6f)}, 1);
        }

        public void Glass(Vector3 p)
        {
            for (int i = 0; i < 70; i++)
                dust.Emit(new ParticleSystem.EmitParams{position = p + Random.insideUnitSphere * .4f, velocity = phys.rb.linearVelocity * .8f + Random.insideUnitSphere * 2.4f, startSize = Random.Range(.012f, .03f), startLifetime = Random.Range(.4f, 1), startColor = new Color(.85f, .95f, 1, 1)}, 1);
        }

        /// Kameraya 3 metreden yakın dumanın ömrü hızla biter, yani solar; ekranı kapatmaz.
        void FadeNear(float dt)
        {
            if (smoke.particleCount == 0)
                return;
            if (!cam)
            {
                if (!Camera.main)
                    return;
                cam = Camera.main.transform;
            }

            var c = cam.position;
            int n = smoke.GetParticles(near);
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                float d = (near[i].position - c).sqrMagnitude;
                if (d > 9)
                    continue;
                near[i].remainingLifetime -= dt * Mathf.Lerp(9, 1, d / 9);
                any = true;
            }

            if (any)
                smoke.SetParticles(near, n);
        }

        void LateUpdate()
        {
            if (phys == null || phys.live == null)
                return;
            float dt = Time.deltaTime;
            // Dururken patinajda duman arabanın üstüne yığılır: hız düştükçe daha seyrek, küçük ve saydam çıkar.
            float flow = Mathf.Lerp(.32f, 1, Mathf.InverseLerp(1.5f, 9, phys.rb.linearVelocity.magnitude));
            FadeNear(dt);
            if (flashT > 0 && (flashT -= dt) <= 0)
                flash.enabled = false;
            AlevOynat();
            for (int i = 0; i < 4; i++)
            {
                var w = phys.W[i];
                if (w == null)
                    continue;
                bool soft = w.rough > .5f;
                float sp = Mathf.Sqrt(w.spin * w.spin + w.vy * w.vy), f = w.ground ? Mathf.Clamp01((w.slipPower - 5500) / 42000) * Mathf.Clamp01(sp / 3) : 0;
                if (f > .02f)
                {
                    acc[i] += dt * Mathf.Lerp(18, 76, f) * smokeScale * (soft ? 1 : flow);
                    while (acc[i] > 1)
                    {
                        acc[i]--;
                        var ps = soft ? dust : smoke;
                        float g = soft ? .5f : Mathf.Lerp(.78f, .95f, Random.value);
                        ps.Emit(new ParticleSystem.EmitParams{position = w.cp + Random.insideUnitSphere * .10f + Vector3.up * .08f, velocity = phys.rb.linearVelocity * .22f - w.fwd * Mathf.Clamp(w.spin * .10f, -3, 3) + Random.insideUnitSphere * .7f + Vector3.up * Random.Range(.25f, .9f), startSize = Mathf.Lerp(1.3f, 3.4f, f * flow) * Random.Range(.8f, 1.2f), startLifetime = Mathf.Lerp(1.0f, 3.1f, f * flow) * Random.Range(.8f, 1.2f), rotation = Random.Range(0, 360f), startColor = soft ? new Color(.55f, .46f, .34f, .7f) : new Color(g, g * .965f, g * .915f, Mathf.Lerp(.35f, .95f, f) * Mathf.Lerp(.6f, 1, flow))}, 1);
                    }
                }

                Skid(i, w, sp, soft);
            }

            if (dirty)
            {
                dirty = false;
                skid.SetVertices(sv);
                skid.SetNormals(sn);
                skid.SetUVs(0, su);
                skid.SetColors(sc);
                skid.SetTriangles(st, 0, false);
                skid.bounds = new Bounds(Vector3.zero, Vector3.one * 2000);
            }

            if (phys.engineHeat > 104)
            {
                steamA += dt * Mathf.InverseLerp(104, 125, phys.engineHeat) * 26;
                while (steamA > 1)
                {
                    steamA--;
                    steam.Emit(new ParticleSystem.EmitParams{position = transform.TransformPoint(new Vector3(Random.Range(-.45f, .45f), .85f, vis.length * .5f - .55f)), velocity = phys.rb.linearVelocity * .55f + Vector3.up * Random.Range(.8f, 1.8f), startSize = Random.Range(.6f, 1.4f), startLifetime = Random.Range(.8f, 1.8f), rotation = Random.Range(0, 360f), startColor = new Color(.9f, .9f, .92f, .6f)}, 1);
                }
            }
        }

        void Skid(int i, CarPhysics.Wheel w, float sp, bool soft)
        {
            float a = w.ground ? Mathf.Clamp01((w.slipPower - 3200) / 11000) * Mathf.Clamp01(sp / 1.6f) * (soft ? .6f : .95f) : 0;
            if (a < .04f)
            {
                last[i] = -1;
                return;
            }

            var p = w.cp + w.n * .017f + phys.rb.linearVelocity * 0;
            if (last[i] >= 0)
            {   // düzde uzun, dönüşte kısa parça
                var g = p - lp[i];
                float m = g.magnitude;
                if (m < .06f || m < .34f && Vector3.Angle(g, ld[i]) < 4)
                    return;
            }

            var dir = last[i] >= 0 ? (p - lp[i]) : phys.rb.GetPointVelocity(w.cp);
            if (dir.sqrMagnitude < 1e-4f)
                return;
            if (last[i] >= 0 && dir.sqrMagnitude > 9)
                last[i] = -1;
            dist[i] += dir.magnitude;
            dir.Normalize();
            float en = (w.front ? phys.live.tyreWF : phys.live.tyreWR) * .46f;
            var side = Vector3.Cross(w.n, dir) * en;
            if (last[i] >= 0)
            {   // ek yeri iki parçanın ortalama yönüne bakar: köşe kırılmaz
                var orta = Vector3.Cross(w.n, (dir + ld[i]).normalized) * en;
                sv[last[i] * 2] = lp[i] - orta;
                sv[last[i] * 2 + 1] = lp[i] + orta;
            }

            ld[i] = dir;
            int k = head;
            head = (head + 1) % MAX;
            int nx = head * 6;
            for (int q = 0; q < 6; q++)
                st[nx + q] = 0;
            int v = k * 2;
            sv[v] = p - side;
            sv[v + 1] = p + side;
            sn[v] = sn[v + 1] = w.n;
            su[v] = new Vector2(0, dist[i] * .8f);
            su[v + 1] = new Vector2(1, dist[i] * .8f);
            sc[v] = sc[v + 1] = new Color(1, 1, 1, a);
            int t = k * 6;
            if (last[i] >= 0)
            {
                int u = last[i] * 2;
                st[t] = u;
                st[t + 1] = v;
                st[t + 2] = u + 1;
                st[t + 3] = u + 1;
                st[t + 4] = v;
                st[t + 5] = v + 1;
            }
            else
                for (int q = 0; q < 6; q++)
                    st[t + q] = 0;
            last[i] = k;
            lp[i] = p;
            dirty = true;
        }
    }
}
