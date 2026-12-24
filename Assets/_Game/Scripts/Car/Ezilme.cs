using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Mathematics;

namespace Yanlama
{
    /// Bir çarpmanın sacı nasıl götürdüğü. Çarpan yüzey arabaya "derinlik" kadar girer, önündeki her şey o yüzeye yaslanıp ezilme
    /// bölgesine sıkışır. Yer değiştirme yalnız noktanın konumuna bağlıdır: üst üste duran kaporta, astar ve motor birlikte gider, sac yırtılmaz.
    public struct Ezilme
    {
        public float3 p, d, lat;                         // değme noktası, arabanın içine doğru yön, yatayda ona dik yön
        public float depth, zone, wl, wr, hi, roof, sd;  // derinlik, sıkışan boy, engelin sola ve sağa genişliği, tepesi, bel hattı üstünün payı

        public float Weight(float3 q)
        {
            float u = math.dot(q - p, lat);
            float w = 1 - math.smoothstep(0, .34f, math.max(u - wr, -u - wl));
            w *= 1 - math.smoothstep(hi, hi + .30f, q.y);
            return w * math.lerp(1, roof, math.smoothstep(.86f, 1.12f, q.y));
        }

        static float Ridge(float3 q)
        {
            float v = noise.snoise(q);
            return 1 - 2 * math.sqrt(v * v + .006f);
        }

        public float3 Map(float3 q)
        {
            float s = math.dot(q - p, d);
            if (s >= zone)
                return q;
            float w = Weight(q);
            if (w <= 0)
                return q;
            float3 flat = q - d * s;                     // girinti yüzey boyunca hafif dalgalı, derinlik boyunca düzgün
            float D = depth * w * (1 + .14f * noise.snoise(flat * 2.3f + sd));
            float k = D / zone, m0 = math.lerp(1, .45f, math.saturate(k * 3)), t = math.saturate(s / zone), t2 = t * t, t3 = t2 * t;
            float s1 = s < 0 ? D + m0 * s : zone * ((2 * t3 - 3 * t2 + 1) * k + (t3 - 2 * t2 + t) * m0 + 3 * t2 - 2 * t3 + t3 - t2);
            float3 r = q + d * (s1 - s);
            // az ve iri kıvrım: sıkışan sac dışarı doğru katlanır, kaput ortasından yukarı kırılır
            float env = math.sin(math.PI * t);
            env *= env;
            float3 e = new float3(q.x / .8f, (q.y - .55f) / .3f, 0);
            e -= d * math.dot(e, d);
            e /= math.length(e) + .25f;
            float fold = .70f * math.asin(.93f * math.sin(7.5f * t + 1.1f * noise.snoise(flat * 1.2f - sd)));
            r += e * (fold * env * math.min(.06f, .15f * depth) * w);
            r.y += env * .30f * depth * w * math.abs(d.z) * math.smoothstep(.50f, .80f, q.y) * (1 - math.smoothstep(.98f, 1.15f, q.y));
            // Kırım çizgileri: iri ve az. Sıkışmış konumdan hesaplanır ki üst üste binen katmanlar birbirinin içinden geçmesin.
            float am = math.min(depth, .5f) * w * (1 - math.smoothstep(.35f, 1, t));
            if (am > .001f)
            {
                float k1 = Ridge((flat + d * s1) * 1.7f + sd);
                float k2 = Ridge(flat * 1.5f - sd) + .3f * Ridge(flat * 3.4f + sd);
                r += e * ((.050f * k1 + .030f * k2) * am) + d * (.085f * math.max(k2, -.2f) * am);
            }

            return r;
        }
    }

    public struct PN
    {
        public float3 v, n;
    }

    [BurstCompile(FloatMode = FloatMode.Fast)]
    struct EzJob : IJobParallelFor
    {
        public NativeArray<PN> v;
        [NativeDisableContainerSafetyRestriction]
        public NativeArray<float> a;    // boya sıyrığı, köşe başına 0..1 (boyasız parçada boş)
        public Ezilme h;
        public float4x4 m, im;

        public void Execute(int i)
        {
            var o = v[i];
            float3 q = math.transform(m, o.v);
            float s = math.dot(q - h.p, h.d);
            if (s >= h.zone)
                return;
            float w = h.Weight(q);
            if (w <= 0)
                return;
            const float e = .012f;
            float3 r = h.Map(q), n = math.rotate(m, o.n);
            float3 x = (h.Map(q + new float3(e, 0, 0)) - r) / e, y = (h.Map(q + new float3(0, e, 0)) - r) / e, z = (h.Map(q + new float3(0, 0, e)) - r) / e;
            float3 nn = math.cross(y, z) * n.x + math.cross(z, x) * n.y + math.cross(x, y) * n.z;
            if (a.Length > 0)
            {
                float t = math.min(h.depth, .10f);
                a[i] = math.max(a[i], w * (1 - math.smoothstep(t, t + .05f, s)) * math.smoothstep(.25f, .65f, -math.dot(n, h.d)) * math.saturate(.35f + h.depth * 4));
            }

            o.v = math.transform(im, r);
            o.n = math.normalizesafe(math.rotate(im, nn), o.n);
            v[i] = o;
        }
    }

    public struct Siyrik
    {
        public float3 v, n;
        public float4 c;
        public float2 uv;
    }

    /// Sıyrık olan boya üçgenlerini, sacın bir milim üstünde duran ince örtüye toplar.
    [BurstCompile]
    struct SiyrikJob : IJob
    {
        [ReadOnly] public NativeArray<PN> v;
        [ReadOnly] public NativeArray<float> a;
        [ReadOnly] public NativeArray<float2> uv;
        [ReadOnly] public NativeArray<int> tri;
        public NativeArray<int> map;
        public NativeArray<Siyrik> ov;
        public NativeArray<int> oi, count;

        int V(int i)
        {
            if (map[i] > 0)
                return map[i] - 1;
            var q = v[i];
            int k = count[0]++;
            ov[k] = new Siyrik{v = q.v + q.n * .0012f, n = q.n, c = new float4(1, 1, 1, a[i]), uv = uv[i] * 1.6f};
            map[i] = k + 1;
            return k;
        }

        public void Execute()
        {
            for (int i = 0; i < v.Length; i++)
                map[i] = 0;
            count[0] = count[1] = 0;
            for (int i = 0; i + 2 < tri.Length; i += 3)
            {
                int x = tri[i], y = tri[i + 1], z = tri[i + 2];
                if (a[x] + a[y] + a[z] < .04f)
                    continue;
                if (count[0] + 3 > ov.Length || count[1] + 3 > oi.Length)
                    return;
                oi[count[1]++] = V(x);
                oi[count[1]++] = V(y);
                oi[count[1]++] = V(z);
            }
        }
    }
}
