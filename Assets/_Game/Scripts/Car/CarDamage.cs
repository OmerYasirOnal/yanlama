using System;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Yanlama
{
    [Serializable]
    public struct Hit
    {
        public Vector3 p, d;
        public float depth, r;
        public int seed;
    }

    /// Çarpma hasarı: sac gerçekten göçer, parçalar gevşer ve kopar, cam çatlar, mekanik bozulur.
    public class CarDamage : MonoBehaviour
    {
        [BurstCompile(FloatMode = FloatMode.Fast)]
        struct Dent : IJobParallelFor
        {
            public NativeArray<float3> v, n;
            [ReadOnly]
            public NativeArray<float3> o;
            public float3 p, d;
            public float depth, r, sd, cap;
            public float4x4 m;
            public float3x3 im;
            float G(float3 q)
            {
                float l = math.distance(q, p) / r;
                if (l >= 1)
                    return 0;
                float w = 1 - l * l;
                w *= w;
                float nz = noise.snoise(q * 5.2f + sd) * .55f + noise.snoise(q * 13f - sd) * .26f;
                return depth * w * (1 + nz * math.saturate(w * 2.2f));
            }

            public void Execute(int i)
            {
                float3 q = math.transform(m, v[i]);
                if (math.distancesq(q, p) > r * r)
                    return;
                float g = G(q);
                const float e = .004f;
                var gr = new float3(G(q + new float3(e, 0, 0)) - g, G(q + new float3(0, e, 0)) - g, G(q + new float3(0, 0, e)) - g) / e;
                gr = math.clamp(gr, -1.6f, 1.6f);
                float3 ld = math.mul(im, d);
                float3 nv = v[i] + ld * g;
                float3 df = nv - o[i];
                float L = math.length(df);
                if (L > cap)
                    nv = o[i] + df * (cap / L);
                v[i] = nv;
                float3 nn = n[i], lg = math.mul(im, gr);
                nn -= lg * (math.dot(ld, nn) / math.max(.35f, 1 + math.dot(ld, lg)));
                n[i] = math.normalizesafe(nn, n[i]);
            }
        }

        class Part
        {
            public string n;
            public Transform t;
            public MeshFilter f;
            public Mesh src, inst;
            public NativeArray<float3> o, v, nn;
            public Bounds b;
            public Vector3 pos0;
            public Quaternion rot0;
            public float hp, dmg;
            public int stage;
            public float ang, angV;
            public bool glass;
            public MeshRenderer r;
            public Material[] mats0;
            public Rigidbody loose;
        }

        readonly List<Part> parts = new();
        CarVisual vis;
        CarPhysics phys;
        CarSave save;
        public Action<Vector3, Vector3, float> onImpact;
        public Action<Vector3> onGlass;
        float cool;
        public float Total { get; private set; }

        public bool enabledDmg = true;
        static readonly (string, float)[] Hp = {("body", 1e9f), ("body/lens", .55f), ("body/glass_ws", .60f), ("body/glass_rw", .5f), ("body/glass_ql", .4f), ("body/glass_qr", .4f), ("hood", 1.5f), ("hood/kit_vents", 1e9f), ("trunk", 1.7f), ("bumper_f", 1.05f), ("bumper_r", 1.15f), ("door_fl", 1.9f), ("door_fr", 1.9f), ("door_rl", 1.9f), ("door_rr", 1.9f), ("door_fl/glass", .5f), ("door_fr/glass", .5f), ("door_rl/glass", .5f), ("door_rr/glass", .5f), ("kit_lip", .5f), ("kit_skirt", .9f), ("kit_diffuser", .5f), ("kit_flares_f", 1.3f), ("kit_flares_r", 1.3f), ("kit_wing", .8f), ("kit_ducktail", 1.2f)};
        public void Bind(CarVisual v, CarPhysics p, CarSave s)
        {
            Clear();
            vis = v;
            phys = p;
            save = s;
            foreach (var(n, hp)in Hp)
            {
                if (!v.P.TryGetValue(n, out var t))
                    continue;
                var f = t.GetComponent<MeshFilter>();
                if (!f)
                    continue;
                var q = new Part{n = n, t = t, f = f, src = f.sharedMesh, b = f.sharedMesh.bounds, pos0 = t.localPosition, rot0 = t.localRotation, hp = hp, glass = n.Contains("glass"), r = t.GetComponent<MeshRenderer>()};
                q.mats0 = q.r.sharedMaterials;
                parts.Add(q);
            }

            Total = s.dmg[3];
            if (s.hits != null)
                foreach (var h in s.hits)
                    Apply(h, false);
        }

        void Own(Part p)
        {
            if (p.inst)
                return;
            p.inst = Instantiate(p.src);
            p.inst.name = p.src.name;
            p.inst.MarkDynamic();
            p.f.sharedMesh = p.inst;
            using var a = Mesh.AcquireReadOnlyMeshData(p.src);
            int c = p.src.vertexCount;
            p.o = new NativeArray<float3>(c, Allocator.Persistent);
            p.v = new NativeArray<float3>(c, Allocator.Persistent);
            p.nn = new NativeArray<float3>(c, Allocator.Persistent);
            a[0].GetVertices(p.o.Reinterpret<Vector3>());
            a[0].GetNormals(p.nn.Reinterpret<Vector3>());
            p.v.CopyFrom(p.o);
        }

        void Clear()
        {
            foreach (var p in parts)
            {
                if (p.t)
                {
                    p.f.sharedMesh = p.src;
                    p.r.sharedMaterials = p.mats0;
                    p.t.localPosition = p.pos0;
                    p.t.localRotation = p.rot0;
                    if (p.stage >= 2)
                        p.r.enabled = true;
                    foreach (Transform c in p.t)
                        if (p.stage >= 2)
                            c.gameObject.SetActive(true);
                }

                if (p.inst)
                {
                    if (Application.isPlaying)
                        Destroy(p.inst);
                    else
                        DestroyImmediate(p.inst);
                }

                if (p.o.IsCreated)
                {
                    p.o.Dispose();
                    p.v.Dispose();
                    p.nn.Dispose();
                }

                if (p.loose)
                    Destroy(p.loose.gameObject);
            }

            parts.Clear();
        }

        void OnDestroy() => Clear();
        public void Repair()
        {
            var v = vis;
            var p = phys;
            var s = save;
            Array.Clear(s.dmg, 0, 4);
            s.hits.Clear();
            Total = 0;
            Clear();
            foreach (var w in p.W)
                if (w != null)
                    w.bent = 0;
            v.headBroken = false;
            p.engineHp = 1;
            p.coolHp = 1;
            p.steerBias = 0;
            p.engineHeat = 72;
            Bind(v, p, s);
            v.Apply(v.spec, s);
        }

        public int RepairCost() => save == null ? 0 : Mathf.RoundToInt((save.dmg[3] * 900 + save.dmg[0] * 3500 + save.dmg[2] * 1200 + Mathf.Abs(save.dmg[1]) * 400) * (1 + CarSpec.Get(save.id).price / 60000f) / 10) * 10;
        void OnCollisionEnter(Collision c) => Col(c);
        void OnCollisionStay(Collision c)
        {
            if (cool <= 0)
                Col(c);
        }

        void Col(Collision c)
        {
            if (phys == null || phys.live == null || c.contactCount == 0)
                return;
            float dv = c.impulse.magnitude / phys.live.mass;
            if (c.rigidbody && c.rigidbody.mass < 40)
                dv *= .55f;
            Vector3 p = default, n = default;
            for (int i = 0; i < c.contactCount; i++)
            {
                var k = c.GetContact(i);
                p += k.point;
                n += k.normal;
            }

            p /= c.contactCount;
            n.Normalize();
            if (dv > .4f)
                onImpact?.Invoke(p, n, dv);
            if (dv < 1.1f || !enabledDmg)
                return;
            cool = .12f;
            var lp = transform.InverseTransformPoint(p);
            var ld = transform.InverseTransformDirection(n);
            lp.y = Mathf.Clamp(lp.y, .30f, vis.roof);
            var h = new Hit{p = lp, d = ld, depth = Mathf.Min(.42f, .012f * dv + .0021f * dv * dv), r = Mathf.Clamp(.34f + dv * .055f, .38f, 1.15f), seed = Random.Range(0, 1000)};
            save.hits.Add(h);
            if (save.hits.Count > 60)
                save.hits.RemoveAt(0);
            Apply(h, true);
            Mechanical(h, dv);
        }

        void Mechanical(Hit h, float dv)
        {
            save.dmg[3] = Total = Mathf.Min(9, Total + h.depth * 3);
            if (!phys.real.mechDamage)
                return;
            float half = vis.length * .5f;
            if (h.p.z > half - .9f && Mathf.Abs(h.d.z) > .5f)
            {
                save.dmg[2] = Mathf.Min(.9f, save.dmg[2] + Mathf.Max(0, dv - 4) * .035f);
                save.dmg[0] = Mathf.Min(.75f, save.dmg[0] + Mathf.Max(0, dv - 7) * .025f);
                phys.coolHp = 1 - save.dmg[2];
                phys.engineHp = Mathf.Min(phys.engineHp, 1 - save.dmg[0]);
                if (dv > 6)
                    vis.headBroken = true;
            }

            for (int i = 0; i < 4; i++)
            {
                var w = phys.W[i];
                float d = Vector2.Distance(new Vector2(w.mount.x, w.mount.z), new Vector2(h.p.x, h.p.z));
                if (d < .75f && dv > 4)
                {
                    w.bent = Mathf.Clamp(w.bent + (dv - 4) * .35f * (w.left ? 1 : -1) * Random.Range(-.4f, 1f), -5, 5);
                    if (w.front)
                    {
                        phys.steerBias = Mathf.Clamp(phys.steerBias + Random.Range(-.35f, .35f) * (dv - 4), -4, 4);
                        save.dmg[1] = phys.steerBias;
                    }
                }
            }
        }

        void Apply(Hit h, bool live)
        {
            JobHandle all = default;
            var done = new List<Part>();
            foreach (var q in parts)
            {
                if (q.stage >= 2 || !q.t.gameObject.activeInHierarchy)
                    continue;
                var root = transform.worldToLocalMatrix * q.t.localToWorldMatrix;
                var b = q.b;
                var lp = root.inverse.MultiplyPoint3x4(h.p);
                if ((b.ClosestPoint(lp) - lp).sqrMagnitude > h.r * h.r)
                    continue;
                Own(q);
                var im = root.inverse;
                all = JobHandle.CombineDependencies(all, new Dent{v = q.v, n = q.nn, o = q.o, p = h.p, d = h.d, depth = h.depth, r = h.r, sd = h.seed, cap = q.n.StartsWith("body") ? .34f : .30f, m = root, im = new float3x3((Vector3)im.GetColumn(0), (Vector3)im.GetColumn(1), (Vector3)im.GetColumn(2))}.Schedule(q.v.Length, 2048));
                done.Add(q);
            }

            JobHandle.ScheduleBatchedJobs();
            all.Complete();
            foreach (var q in done)
            {
                q.inst.SetVertices(q.v);
                q.inst.SetNormals(q.nn);
                q.inst.RecalculateBounds();
                var root = transform.worldToLocalMatrix * q.t.localToWorldMatrix;
                float near = Vector3.Distance(root.inverse.MultiplyPoint3x4(h.p), q.b.ClosestPoint(root.inverse.MultiplyPoint3x4(h.p)));
                float k = Mathf.Clamp01(1 - near / h.r) * h.depth * 7;
                q.dmg += k;
                Stage(q, live, h);
            }
        }

        void Stage(Part q, bool live, Hit h)
        {
            if (q.glass)
            {
                if (q.stage == 0 && q.dmg > q.hp * .5f)
                {
                    q.stage = 1;
                    var m = new List<Material>(q.r.sharedMaterials)
                    {vis.crackMat};
                    q.r.sharedMaterials = m.ToArray();
                    if (live)
                        onGlass?.Invoke(q.r.bounds.center);
                }

                if (q.stage == 1 && q.dmg > q.hp * 1.7f)
                {
                    q.stage = 2;
                    q.r.enabled = false;
                    if (live)
                        onGlass?.Invoke(q.r.bounds.center);
                }

                return;
            }

            if (q.n is "body" or "body/lens" || q.hp > 1e8f)
                return;
            if (q.stage == 0 && q.dmg > q.hp * .6f)
            {
                q.stage = 1;
                q.angV = 60;
            }

            if (q.stage == 1 && q.dmg > q.hp * 1.35f && q.n is not ("hood" or "trunk") || q.dmg > q.hp * 2.3f)
            {
                q.stage = 2;
                Detach(q, live, h);
            }
        }

        void Detach(Part q, bool live, Hit h)
        { // parça kopup yola düşer
            if (live && Application.isPlaying)
            {
                var g = Instantiate(q.t.gameObject, q.t.position, q.t.rotation);
                g.name = "kopuk_" + q.n;
                foreach (var t in g.GetComponentsInChildren<Transform>())
                    t.gameObject.layer = 8;
                var bc = g.AddComponent<BoxCollider>();
                bc.center = q.b.center;
                bc.size = Vector3.Max(q.b.size * .8f, Vector3.one * .06f);
                var rb = g.AddComponent<Rigidbody>();
                rb.mass = q.n.StartsWith("kit") ? 4 : 12;
                rb.linearVelocity = phys.rb.GetPointVelocity(q.t.position) * .8f + transform.TransformDirection(h.d) * 1.5f + Vector3.up * 1.2f;
                rb.angularVelocity = Random.insideUnitSphere * 5;
                q.loose = rb;
            }

            q.r.enabled = false;
            foreach (Transform c in q.t)
                c.gameObject.SetActive(false);
        }

        void Update()
        {
            cool -= Time.deltaTime;
            float dt = Mathf.Min(Time.deltaTime, .03f);
            if (phys == null)
                return;
            float v = Mathf.Abs(phys.speed);
            foreach (var q in parts)
            {
                if (q.stage != 1 || q.glass)
                    continue;
                float target, amp;
                Vector3 ax;
                switch (q.n)
                {
                    case "hood":
                        target = v > 14 ? Mathf.Min(38, v * .9f) : 7;
                        ax = Vector3.left;
                        amp = 1;
                        break;
                    case "trunk":
                        target = 9;
                        ax = Vector3.right;
                        amp = 1;
                        break;
                    case "bumper_f":
                    case "bumper_r":
                    case "kit_lip":
                    case "kit_diffuser":
                        target = 5;
                        ax = Vector3.forward;
                        amp = .7f;
                        break;
                    case "door_fl":
                    case "door_rl":
                        target = Mathf.Clamp(6 + phys.latG * 24, 0, 48);
                        ax = Vector3.up;
                        amp = 1;
                        break;
                    case "door_fr":
                    case "door_rr":
                        target = Mathf.Clamp(6 - phys.latG * 24, 0, 48);
                        ax = Vector3.down;
                        amp = 1;
                        break;
                    default:
                        continue;
                }

                q.angV += ((target - q.ang) * 90 - q.angV * 5 + Mathf.Sin(Time.time * 31 + q.hp) * v * 9 * amp) * dt;
                q.ang = Mathf.Clamp(q.ang + q.angV * dt, -1, 60);
                q.t.localRotation = q.rot0 * Quaternion.AngleAxis(q.ang, ax);
            }
        }
    }
}
