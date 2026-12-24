using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace Yanlama
{
    [Serializable]
    public struct Hit
    {
        public Vector3 p, d;
        public float depth, r;
        public int seed;
        public float zone, wl, wr, hi, dv;    // ezilme bölgesi, engelin eni ve tepesi, hız kaybı (Ezilme.cs)
    }

    /// Çarpma hasarı: sac gerçekten göçer, parçalar gevşer ve kopar, cam çatlar, mekanik bozulur.
    public class CarDamage : MonoBehaviour
    {
        class Part
        {
            public string n;
            public Transform t;
            public MeshFilter f;
            public Mesh src, inst;
            public NativeArray<PN> v;
            public NativeArray<float> a;          // boya sıyrığı
            public NativeArray<float2> uv;
            public NativeArray<int> tri;          // yalnız boyalı üçgenler
            public float4x4 m, im;                // arabaya göre yeri, durduğu hâliyle
            public Mesh over;
            public GameObject overGo;
            public bool scratch, drop;
            public Hit last;
            public Bounds b;
            public Vector3 pos0;
            public Quaternion rot0;
            public float hp, dmg;
            public int stage;
            public float ang, angV;
            public bool glass;
            public MeshRenderer r;
            public Material[] mats0;
            public Rigidbody loose, loose2;
        }

        readonly List<Part> parts = new();
        CarVisual vis;
        CarPhysics phys;
        CarSave save;
        public Action<Vector3, Vector3, float> onImpact;
        public Action<Vector3> onGlass;
        float cool, geri, geriT;    // geri: çarpma sonrası izin verilen geri tepme hızı
        Vector3 geriD;
        int warm;
        MeshCollider hullA, hullB;
        Mesh hullMA, hullMB;
        readonly List<Vector3> hullV = new(32);
        Vector3 shift;
        bool hullDirty;
        readonly bool[] lensOff = new bool[2];
        Material scrMat;
        JobHandle job;
        bool busy, busyLive;
        int busyFrame;
        Hit busyHit;
        readonly List<Hit> bekle = new(8);    // önceki darbenin hesabı sürerken gelenler
        const int OV = 60000;
        NativeArray<int> ovMap, ovIdx, ovCount;
        NativeArray<Siyrik> ovV;
        NativeArray<float> none;
        static readonly bool Olc = Array.IndexOf(Environment.GetCommandLineArgs(), "-otodeneme") >= 0;
        static readonly VertexAttributeDescriptor[] Layout = {new(VertexAttribute.Position), new(VertexAttribute.Normal), new(VertexAttribute.Tangent, VertexAttributeFormat.Float32, 4, 1), new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2, 1)};
        static readonly VertexAttributeDescriptor[] OvLayout = {new(VertexAttribute.Position), new(VertexAttribute.Normal), new(VertexAttribute.Color, VertexAttributeFormat.Float32, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2)};
        const MeshUpdateFlags Quick = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
        public float Total { get; private set; }

        public bool enabledDmg = true;
        static readonly (string, float)[] Hp = {("body", 1e9f), ("body/lens", .55f), ("body/glass_ws", .60f), ("body/glass_rw", .5f), ("body/glass_ql", .4f), ("body/glass_qr", .4f), ("hood", 1.5f), ("hood/kit_vents", 1e9f), ("trunk", 1.7f), ("bumper_f", 1.05f), ("bumper_r", 1.15f), ("door_fl", 1.9f), ("door_fr", 1.9f), ("door_rl", 1.9f), ("door_rr", 1.9f), ("door_fl/glass", .5f), ("door_fr/glass", .5f), ("door_rl/glass", .5f), ("door_rr/glass", .5f), ("kit_lip", .5f), ("kit_skirt", .9f), ("kit_diffuser", .5f), ("kit_flares_f", 1.3f), ("kit_flares_r", 1.3f), ("kit_wing", .8f), ("kit_ducktail", 1.2f), ("engine", 1e9f), ("engine_na", 1e9f), ("kit_turbo", 1e9f), ("interior/kapi", 1e9f), ("interior", 1e9f), ("interior/seats", 1e9f), ("interior/seats_sport", 1e9f), ("interior/rearseat", 1e9f)};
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
                q.m = transform.worldToLocalMatrix * t.localToWorldMatrix;
                q.im = math.inverse(q.m);
                parts.Add(q);
            }

            hullMA = Hull(ref hullA, v.chassisHull);
            hullMB = Hull(ref hullB, v.cabinHull);
            scrMat = Resources.Load<Material>("Fx/siyrik");
            none = new NativeArray<float>(0, Allocator.Persistent);
            ovCount = new NativeArray<int>(2, Allocator.Persistent);
            ovV = new NativeArray<Siyrik>(OV, Allocator.Persistent);
            ovIdx = new NativeArray<int>(OV * 3, Allocator.Persistent);
            int big = 0;
            foreach (var q in parts)
                big = Mathf.Max(big, q.src.vertexCount);
            ovMap = new NativeArray<int>(big, Allocator.Persistent);
            warm = 0;
            Isin();
            Total = s.dmg[3];
            if (s.hits != null)
                foreach (var h in s.hits)
                {
                    Apply(h, false);
                    Finish();
                }
        }

        /// Çarpma kodunu bir kez boşa çalıştırır; ilk çarpmada takılma olmasın.
        void Isin()
        {
            Tarif(transform.position + transform.forward * 2, -transform.forward, 5, out var h);
            var bos = new NativeArray<PN>(1, Allocator.TempJob);
            var e = Of(h);
            bos[0] = new PN{v = e.Map(e.p), n = -e.d};
            new EzJob{v = bos, a = none, h = e, m = float4x4.identity, im = float4x4.identity}.Schedule(1, 1).Complete();
            bos.Dispose();
        }

        /// Çarpışma gövdesinin değişebilen kopyası.
        Mesh Hull(ref MeshCollider c, Mesh src)
        {
            foreach (var k in GetComponents<MeshCollider>())
                if (k.sharedMesh == src)
                    c = k;
            var m = Instantiate(src);
            m.MarkDynamic();
            return m;
        }

        /// Parçanın ezilebilen kopyası. Konum ve normal ayrı akışta durur: çarpma anında yalnız onlar, dönüşümsüz yazılır.
        void Own(Part p)
        {
            if (p.inst)
                return;
            int c = p.src.vertexCount;
            p.inst = Instantiate(p.src);
            p.inst.name = p.src.name;
            p.v = new NativeArray<PN>(c, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            p.uv = new NativeArray<float2>(c, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            var tu = new NativeArray<TU>(c, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            var a = new NativeArray<Vector3>(c, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            var b = new NativeArray<Vector3>(c, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            var g = new NativeArray<Vector4>(c, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            using (var d = Mesh.AcquireReadOnlyMeshData(p.src))
            {
                d[0].GetVertices(a);
                d[0].GetNormals(b);
                d[0].GetTangents(g);
                d[0].GetUVs(0, p.uv.Reinterpret<Vector2>());
            }

            new Paket{a = a.Reinterpret<float3>(), b = b.Reinterpret<float3>(), g = g.Reinterpret<float4>(), uv = p.uv, v = p.v, tu = tu}.Run();
            p.inst.SetVertexBufferParams(c, Layout);
            p.inst.SetVertexBufferData(p.v, 0, 0, c, 0, Quick);
            p.inst.SetVertexBufferData(tu, 0, 0, c, 1, Quick);
            var bb = p.b;
            bb.Expand(1.2f);
            p.inst.bounds = bb;
            p.inst.UploadMeshData(true);    // işlemcide yalnız p.v durur, ağın ikinci kopyası atılır
            p.f.sharedMesh = p.inst;
            int s = Array.FindIndex(p.mats0, m => m && m.name == "paint");
            if (s < 0)
                return;
            int st = p.src.GetSubMesh(s).indexStart, n = p.src.GetSubMesh(s).indexCount;
            if (p.src.lodCount > 1)
            {
                var l = p.src.GetLod(s, 0);
                (st, n) = ((int)l.indexStart, (int)l.indexCount);
            }

            p.a = new NativeArray<float>(c, Allocator.Persistent);
            p.tri = new NativeArray<int>(n, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            using var ix = Mesh.AcquireReadOnlyMeshData(p.src);
            if (ix[0].indexFormat == IndexFormat.UInt32)
                p.tri.CopyFrom(ix[0].GetIndexData<int>().GetSubArray(st, n));
            else
            {
                var u = ix[0].GetIndexData<ushort>();
                for (int i = 0; i < n; i++)
                    p.tri[i] = u[st + i];
            }
        }

        struct TU
        {
            public float4 g;
            public float2 uv;
        }

        [Unity.Burst.BurstCompile]
        struct Paket : IJob
        {
            [ReadOnly] public NativeArray<float3> a, b;
            [ReadOnly] public NativeArray<float4> g;
            [ReadOnly] public NativeArray<float2> uv;
            public NativeArray<PN> v;
            public NativeArray<TU> tu;
            public void Execute()
            {
                for (int i = 0; i < v.Length; i++)
                {
                    v[i] = new PN{v = a[i], n = b[i]};
                    tu[i] = new TU{g = g[i], uv = uv[i]};
                }
            }
        }

        void Clear()
        {
            job.Complete();
            busy = false;
            bekle.Clear();
            foreach (var p in parts)
            {
                if (p.t)
                {
                    p.f.sharedMesh = p.src;
                    p.r.sharedMaterials = p.mats0;
                    p.r.forceMeshLod = -1;
                    p.t.localPosition = p.pos0;
                    p.t.localRotation = p.rot0;
                    if (p.stage >= 2)
                        p.r.enabled = true;
                    foreach (Transform c in p.t)
                        if (p.stage >= 2)
                            c.gameObject.SetActive(true);
                }

                Kill(p.inst);
                Kill(p.over);
                Kill(p.overGo);
                if (p.v.IsCreated)
                {
                    p.v.Dispose();
                    p.uv.Dispose();
                }

                if (p.a.IsCreated)
                {
                    p.a.Dispose();
                    p.tri.Dispose();
                }

                if (p.loose)
                    Destroy(p.loose.gameObject);
                if (p.loose2)
                    Destroy(p.loose2.gameObject);
            }

            parts.Clear();
            if (hullA)
                hullA.sharedMesh = vis.chassisHull;
            if (hullB)
                hullB.sharedMesh = vis.cabinHull;
            Kill(hullMA);
            Kill(hullMB);
            hullDirty = lensOff[0] = lensOff[1] = false;
            shift = default;
            if (vis)
                Array.Clear(vis.tekerKay, 0, 4);
            if (!ovV.IsCreated)
                return;
            none.Dispose();
            ovCount.Dispose();
            ovV.Dispose();
            ovIdx.Dispose();
            ovMap.Dispose();
        }

        static void Kill(UnityEngine.Object o)
        {
            if (!o)
                return;
            if (Application.isPlaying)
                Destroy(o);
            else
                DestroyImmediate(o);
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
            v.headOff[0] = v.headOff[1] = false;
            p.engineHp = 1;
            p.coolHp = 1;
            p.steerBias = 0;
            p.engineHeat = 72;
            Bind(v, p, s);
            v.Apply(v.spec, s);
        }

        public int RepairCost() => save == null ? 0 : Ekonomi.Tamir(save);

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
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            if (!Tarif(p, n, dv, out var h))
                return;
            save.hits.Add(h);
            if (save.hits.Count > 60)
                save.hits.RemoveAt(0);
            Apply(h, true);
            Mechanical(h, dv);
            if (!c.rigidbody && dv > 4 && Mathf.Abs(h.d.y) < .5f)
            {
                geriD = transform.TransformDirection(h.d);
                geri = Mathf.Min(1.5f, .07f * dv);
                geriT = .15f;
            }

            if (Olc)
                Debug.Log($"HASAR dv {dv:F1} derinlik {h.depth:F2} bölge {h.zone:F2} en {h.wl:F1}/{h.wr:F1} tepe {h.hi:F2} yön {h.d} süre {Ms(t0):F2} ms");
        }

        /// Çarpmayı ezilmeye çevirir: derinlik hızdan, sınırlar arabanın kendisinden (teker ve yolcu bölmesi yerinde kalır), engelin eni ışınlarla.
        bool Tarif(Vector3 p, Vector3 n, float dv, out Hit h)
        {
            Vector3 lp = transform.InverseTransformPoint(p), d = transform.InverseTransformDirection(n);
            lp.y = Mathf.Clamp(lp.y, .30f, vis.roof);
            float depth = Mathf.Min(.80f, .0195f * Mathf.Pow(dv, 1.15f)), zone;
            bool ust = Mathf.Abs(d.y) > .7f;
            if (!ust)
                d = new Vector3(d.x, 0, d.z).normalized;
            if (ust)
            {
                depth = Mathf.Min(depth, .16f);
                zone = .42f;
            }
            else if (Mathf.Abs(d.z) > .35f)
            {
                bool on = d.z < 0;
                float az = Mathf.Abs(d.z), z = Mathf.Abs(lp.z), ax = Mathf.Abs(on ? vis.meta.axF : vis.meta.axR), room = (z - ax + (on ? .34f : .10f)) / az;
                depth = Mathf.Min(depth, Mathf.Max(.012f, (z - ax - vis.meta.tyreR + .08f) / az), .58f * Mathf.Max(.25f, room));
                zone = Mathf.Clamp(room, .25f, Mathf.Max(.30f, 2.6f * depth));
            }
            else
            {
                depth = Mathf.Min(depth, .36f, Mathf.Max(.03f, Mathf.Abs(lp.x) - .46f));
                zone = Mathf.Clamp(2.4f * depth, .28f, .70f);
            }

            float wl = 9, wr = 9, hi = 9;
            if (!ust)
            {
                var lat = Vector3.Cross(Vector3.up, d);
                wl = Reach(p, n, -transform.TransformDirection(lat));
                wr = Reach(p, n, transform.TransformDirection(lat));
                float up = Reach(p, n, transform.up);
                hi = up > 2 ? 9 : lp.y + up;
            }

            h = new Hit{p = lp, d = d, depth = depth, r = zone, seed = Random.Range(0, 1000), zone = zone, wl = wl, wr = wr, hi = hi, dv = dv};
            return depth > .006f;
        }

        /// Çarpılan yüzey bu yönde nereye kadar sürüyor (direk .1, duvar 9)?
        float Reach(Vector3 p, Vector3 n, Vector3 dir)
        {
            float w = .10f;
            for (int i = 0; i < 3; i++)
            {
                float o = .32f + i * .36f;
                if (!Physics.Raycast(p + dir * o + n * .8f, -n, out var k, 1.15f, ~((1 << 9) | (1 << 5) | (1 << 2)), QueryTriggerInteraction.Ignore) || k.distance < .35f)
                    return w;
                w = o;
            }

            return 9;
        }

        static Ezilme Of(Hit h)
        {
            var d = (float3)h.d;
            bool eski = h.zone <= 0;    // eski kayıtlardaki darbeler: yarıçapı kadar geniş bir göçük
            bool yan = math.abs(h.d.z) < .35f && math.abs(h.d.y) < .7f;
            return new Ezilme{p = h.p, d = d, lat = math.normalizesafe(math.cross(new float3(0, 1, 0), d), new float3(1, 0, 0)), depth = eski ? math.min(h.depth, .3f) : h.depth, zone = eski ? .75f : h.zone, wl = eski ? h.r * .5f : h.wl, wr = eski ? h.r * .5f : h.wr, hi = eski ? h.p.y + .3f : h.hi, roof = yan ? .30f : 1, sd = h.seed};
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

        /// Ezilmeyi arka planda başlatır; sonuç bir sonraki karede Finish ile ekrana gelir.
        /// Çarpan yüzey tekere kadar girdiyse tekeri de önüne katar: geriye ve biraz içe kayar, burundan taşmaz.
        void TekerIt(Ezilme e)
        {
            if (Mathf.Abs(e.d.z) < .35f)
                return;
            float r = vis.meta.tyreR;
            for (int i = 0; i < 4; i++)
            {
                bool on = i < 2;
                if (on != e.d.z < 0)
                    continue;
                float yan = i % 2 == 0 ? -1 : 1;
                var t = new float3(yan * vis.meta.track, r, on ? vis.meta.axF : vis.meta.axR) + (float3)vis.tekerKay[i];
                float bosluk = math.dot(t - e.p, e.d) - r;
                float it = Mathf.Min(e.depth * e.Weight(t) + .05f - bosluk, .17f);
                if (it <= 0)
                    continue;
                var k = vis.tekerKay[i] + new Vector3(0, 0, e.d.z * it);
                k.z = Mathf.Clamp(k.z, -.17f, .17f);
                k.x = -yan * Mathf.Abs(k.z) * .25f;
                vis.tekerKay[i] = k;
            }
        }

        void Apply(Hit h, bool live)
        {
            if (busy && live && (bekle.Count > 0 || !job.IsCompleted))
            {
                bekle.Add(h);
                return;
            }

            Finish();
            var e = Of(h);
            TekerIt(e);
            JobHandle all = default;
            foreach (var q in parts)
            {
                q.last.depth = 0;
                if (q.stage >= 2 || !q.t.gameObject.activeInHierarchy)
                    continue;
                float3 cp = math.transform(q.m, q.b.ClosestPoint(math.transform(q.im, e.p)));
                float move = math.distance(e.Map(cp), cp);
                if (move < .002f && !Near(q, e))
                    continue;
                Own(q);
                all = JobHandle.CombineDependencies(all, new EzJob{v = q.v, a = q.a.IsCreated ? q.a : none, h = e, m = q.m, im = q.im}.Schedule(q.v.Length, 1024));
                q.last = h;
                q.dmg += move * 3.5f;
            }

            JobHandle.ScheduleBatchedJobs();
            job = all;
            busy = true;
            busyLive = live;
            busyFrame = Time.frameCount;
            busyHit = h;
            Kisalt(hullMA, e, live);
            Kisalt(hullMB, e, false);
            hullDirty = true;
        }

        void Finish()
        {
            if (!busy)
                return;
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            job.Complete();
            busy = false;
            var h = busyHit;
            bool live = busyLive;
            var e = Of(h);
            for (int i = 0; i < 2; i++)
            {
                float3 b = vis.bulbs[0];
                b.x *= i == 0 ? -1 : 1;
                if (math.distance(e.Map(b), b) < .15f)
                    continue;
                vis.headOff[i] |= phys.real == null || phys.real.mechDamage;
                LensOff(i, live);
            }

            foreach (var q in parts)
            {
                if (q.last.depth <= 0)
                    continue;
                using (var gb = q.inst.GetVertexBuffer(0))
                    gb.SetData(q.v);
                q.r.forceMeshLod = 0;    // seyreltilmiş ağın köşesi kıvrıma yetmez, arkadaki parça sacı deler
                q.scratch |= q.a.IsCreated;
                Stage(q, live, h);
            }

            // 50 km/sa üstünde burnunu ya da arkasını vuran arabanın ön camı çatlar
            if (h.dv > 13.5f && Mathf.Abs(h.d.z) > .35f)
                foreach (var q in parts)
                    if (q.n == "body/glass_ws" && q.stage == 0)
                        Crack(q, live);
            if (Olc && live)
                Debug.Log($"HASAR bitiş {Ms(t0):F2} ms");
        }

        static double Ms(long t0) => (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;

        /// Kırılan farın camı düşer: o yanın köşeleri tek noktaya toplanır, arkasındaki yuva görünür.
        void LensOff(int side, bool live)
        {
            if (lensOff[side])
                return;
            lensOff[side] = true;
            foreach (var q in parts)
            {
                if (q.n != "body/lens" || q.last.depth <= 0)
                    continue;
                var v = q.v;
                for (int i = 0; i < v.Length; i++)
                    if (v[i].v.x < 0 == (side == 0))
                        v[i] = new PN{v = new float3(side == 0 ? -.5f : .5f, .5f, 0), n = v[i].n};
            }

            if (live)
                onGlass?.Invoke(transform.TransformPoint(new Vector3((side == 0 ? -1 : 1) * vis.bulbs[0].x, vis.bulbs[0].y, vis.bulbs[0].z)));
        }

        static bool Near(Part q, Ezilme e)
        {
            // kutunun darbeye en yakın köşesi bölgenin içinde mi?
            float s = math.dot(math.transform(q.m, q.b.center) - e.p, e.d) - math.dot(math.abs(math.rotate(q.im, e.d)), q.b.extents);
            if (s > e.zone)
                return false;
            float u = math.dot(math.transform(q.m, q.b.center) - e.p, e.lat), x = math.dot(math.abs(math.rotate(q.im, e.lat)), q.b.extents) + .34f;
            return u - x < e.wr && u + x > -e.wl;
        }

        /// Çarpışma gövdesi de sac kadar kısalır, araba aradaki boşluk kadar ilerler: burun duvara değer durur.
        void Kisalt(Mesh m, Ezilme e, bool live)
        {
            m.GetVertices(hullV);
            float a = float.MaxValue, b = float.MaxValue, D = e.depth * (e.wl + e.wr > 2 ? .97f : .85f);
            for (int i = 0; i < hullV.Count; i++)
            {
                float3 q = hullV[i];
                float s = math.dot(q - e.p, e.d), u = math.dot(q - e.p, e.lat);
                a = math.min(a, s);
                if (s < D && u < e.wr + 1.1f && -u < e.wl + 1.1f)
                {
                    q += e.d * (D - s);
                    s = D;
                }

                b = math.min(b, s);
                hullV[i] = q;
            }

            m.SetVertices(hullV);
            if (live && math.abs(e.d.y) < .5f)
                shift -= (Vector3)e.d * math.clamp(b - math.max(a, -.03f), 0, e.depth);
        }

        void FixedUpdate()
        {
            // ezilen sac enerjiyi yutar: araba duvardan lastik gibi sekmez
            if (geriT > 0)
            {
                geriT -= Time.fixedDeltaTime;
                float u = Vector3.Dot(phys.rb.linearVelocity, geriD) - geri;
                if (u > 0)
                    phys.rb.linearVelocity -= geriD * u;
            }

            if (!hullDirty || !hullA)
                return;
            hullDirty = false;
            hullA.sharedMesh = hullMA;
            hullB.sharedMesh = hullMB;
            phys.rb.position += transform.TransformDirection(shift);
            shift = default;
        }

        /// Ezilen boyanın üstüne sıyrık örtüsü. Çarpma karesinden sonra, kare başına bir parça.
        void Scratch(Part q)
        {
            q.scratch = false;
            if (!scrMat)
                return;
            new SiyrikJob{v = q.v, a = q.a, uv = q.uv, tri = q.tri, map = ovMap, ov = ovV, oi = ovIdx, count = ovCount}.Run();
            int nv = ovCount[0], ni = ovCount[1];
            if (ni == 0)
                return;
            if (!q.over)
            {
                q.over = new Mesh{name = "siyrik", indexFormat = IndexFormat.UInt32};
                q.overGo = new GameObject("siyrik");
                q.overGo.transform.SetParent(q.t, false);
                q.overGo.layer = q.t.gameObject.layer;
                q.overGo.AddComponent<MeshFilter>().sharedMesh = q.over;
                var r = q.overGo.AddComponent<MeshRenderer>();
                r.sharedMaterial = scrMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            q.over.SetVertexBufferParams(nv, OvLayout);
            q.over.SetVertexBufferData(ovV, 0, 0, nv, 0, Quick);
            q.over.SetIndexBufferParams(ni, IndexFormat.UInt32);
            q.over.SetIndexBufferData(ovIdx, 0, 0, ni, Quick);
            q.over.subMeshCount = 1;
            q.over.SetSubMesh(0, new SubMeshDescriptor(0, ni), Quick);
            q.over.bounds = q.inst.bounds;
        }

        void Crack(Part q, bool live)
        {
            q.stage = 1;
            var m = new List<Material>(q.r.sharedMaterials)
            {vis.crackMat};
            q.r.sharedMaterials = m.ToArray();
            if (live)
                onGlass?.Invoke(q.r.bounds.center);
        }

        void Stage(Part q, bool live, Hit h)
        {
            if (q.glass)
            {
                if (q.stage == 0 && q.dmg > q.hp * .5f)
                    Crack(q, live);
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
                if (live)
                    q.drop = true;
                else
                    Detach(q, false, h);
            }
        }

        /// Parçanın kopan eşi; yan -1 ya da 1 ise yalnız o yandaki yarısı.
        Rigidbody Kopar(Part q, Hit h, int yan)
        {
            var g = Instantiate(q.t.gameObject, q.t.position, q.t.rotation);
            g.name = "kopuk_" + q.n;
            foreach (var t in g.GetComponentsInChildren<Transform>())
                t.gameObject.layer = 8;
            var b = q.b;
            if (yan != 0)
            {
                var m = Yarisi(q, yan);
                g.GetComponent<MeshFilter>().sharedMesh = m;
                g.AddComponent<AgSil>().ag = m;
                b = m.bounds;
            }

            var bc = g.AddComponent<BoxCollider>();
            bc.center = b.center;
            bc.size = Vector3.Max(b.size * .8f, Vector3.one * .06f);
            var rb = g.AddComponent<Rigidbody>();
            rb.mass = q.n.StartsWith("kit") ? 4 : 12;
            var yer = q.t.TransformPoint(b.center);
            rb.linearVelocity = phys.rb.GetPointVelocity(yer) * .8f + transform.TransformDirection(h.d + Vector3.right * yan) * 1.5f + Vector3.up * 1.2f;
            rb.angularVelocity = Random.insideUnitSphere * 5 - transform.forward * (yan * 4);   // dışa devrilir, ayakta kalmaz
            return rb;
        }

        static Mesh Yarisi(Part q, int yan)
        {
            var ag = q.src;
            var m = Instantiate(ag);
            var v = ag.vertices;
            if (q.inst)
            {
                var nn = new Vector3[v.Length];
                for (int i = 0; i < v.Length; i++)
                    (v[i], nn[i]) = (q.v[i].v, q.v[i].n);
                m.vertices = v;
                m.normals = nn;
            }

            var b = new Bounds();
            bool ilk = true;
            for (int s = 0; s < ag.subMeshCount; s++)
            {
                var t = ag.GetTriangles(s);
                var y = new List<int>(t.Length / 2);
                for (int i = 0; i < t.Length; i += 3)
                {
                    if (v[t[i]].x * yan < 0)
                        continue;
                    for (int j = 0; j < 3; j++)
                    {
                        y.Add(t[i + j]);
                        if (ilk)
                            b = new Bounds(v[t[i + j]], Vector3.zero);
                        ilk = false;
                        b.Encapsulate(v[t[i + j]]);
                    }
                }

                m.SetTriangles(y, s, false);
            }

            m.bounds = b;
            return m;
        }

        void Detach(Part q, bool live, Hit h)
        { // parça kopup yola düşer
            if (live && Application.isPlaying)
            {
                // İki yandaki dodik ve marşpiyel aynı ağda durur: ayrı ayrı düşsünler
                bool cift = q.n.StartsWith("kit_flares") || q.n == "kit_skirt";
                q.loose = Kopar(q, h, cift ? -1 : 0);
                if (cift)
                    q.loose2 = Kopar(q, h, 1);
            }

            q.r.enabled = false;
            foreach (Transform c in q.t)
                c.gameObject.SetActive(false);
        }

        /// Çarpma karesine sığmayan işler, kare başına bir tane: kopan parça, sıyrık örtüsü, sonraki çarpmaya hazırlık.
        void Later()
        {
            foreach (var q in parts)
                if (q.drop)
                {
                    q.drop = false;
                    Detach(q, true, q.last);
                    return;
                }

            foreach (var q in parts)
                if (q.scratch)
                {
                    Scratch(q);
                    return;
                }

            while (enabledDmg && warm < parts.Count)
            {
                var q = parts[warm++];
                if (q.inst || !q.t.gameObject.activeInHierarchy)
                    continue;
                Own(q);
                return;
            }
        }

        void Update()
        {
            cool -= Time.deltaTime;
            float dt = Mathf.Min(Time.deltaTime, .03f);
            if (phys == null)
                return;
            float v = Mathf.Abs(phys.speed);
            if (busy)
            {
                if (Time.frameCount > busyFrame + 4 || job.IsCompleted && Time.frameCount > busyFrame)
                    Finish();
            }
            else if (bekle.Count > 0)
            {
                var h = bekle[0];
                bekle.RemoveAt(0);
                Apply(h, true);
            }
            else
                Later();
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
