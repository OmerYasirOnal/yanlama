using System.Collections.Generic;
using UnityEngine;

namespace Yanlama
{
    /// Jant ve lastik ölçüsüne göre lastik örgüsü üretir (x: aks yönü).
    public static class TyreMesh
    {
        static readonly Dictionary<(int, int, int, int), Mesh> cache = new();
        public static Mesh Get(float rimR, float tyreR, float width, float rimW)
        {
            var key = (Mathf.RoundToInt(rimR * 1000), Mathf.RoundToInt(tyreR * 1000), Mathf.RoundToInt(width * 1000), Mathf.RoundToInt(rimW * 1000));
            if (cache.TryGetValue(key, out var c) && c)
                return c;
            float h = tyreR - rimR, hw = width * .5f, rw = rimW * .5f;
            var p = new List<Vector3>(); // x, r, v
            void A(float x, float r, float v) => p.Add(new Vector3(x, r, v));
            for (int s = 0; s < 2; s++)
            {
                float g = s == 0 ? 1 : -1;
                var side = new List<Vector3>();
                for (int i = 0; i <= 9; i++)
                {
                    float t = i / 9f;
                    float x = Mathf.Lerp(rw * .97f, hw * .90f, t) + Mathf.Sin(t * Mathf.PI) * Mathf.Min(h * .16f, .018f);
                    side.Add(new Vector3(x, rimR * .985f + (h - .014f) * t, .02f + t * .20f));
                }

                side.Add(new Vector3(hw * .885f, tyreR - .006f, .235f));
                side.Add(new Vector3(hw * .84f, tyreR - .0015f, .25f));
                if (s == 0)
                {
                    foreach (var q in side)
                        A(q.x, q.y, q.z);
                    float[] gx = {.52f, .17f, -.17f, -.52f};
                    float gw = .0045f, gd = .0075f;
                    foreach (var f in gx)
                    {
                        float x = hw * f;
                        float V(float a) => .5f - a / (hw * 1.68f) * .5f;
                        A(x + gw, tyreR, V(x + gw));
                        A(x + gw * .7f, tyreR - gd, V(x + gw));
                        A(x - gw * .7f, tyreR - gd, V(x - gw));
                        A(x - gw, tyreR, V(x - gw));
                    }
                }
                else
                {
                    side.Reverse();
                    foreach (var q in side)
                        A(-q.x, q.y, 1 - q.z);
                }
            }

            const int S = 72;
            int n = p.Count;
            var v = new Vector3[(S + 1) * n];
            var nn = new Vector3[v.Length];
            var uv = new Vector2[v.Length];
            var pn = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 a = p[Mathf.Max(0, i - 1)], b = p[Mathf.Min(n - 1, i + 1)];
                var d = (b - a).normalized;
                pn[i] = new Vector2(-d.y, d.x);
                if (pn[i].y < 0 && Mathf.Abs(p[i].x) < hw * .8f)
                    pn[i] = -pn[i];
                if (Mathf.Abs(p[i].x) >= hw * .8f && pn[i].x * p[i].x < 0)
                    pn[i] = -pn[i];
            }

            for (int s = 0; s <= S; s++)
            {
                float a = s * Mathf.PI * 2 / S, co = Mathf.Cos(a), si = Mathf.Sin(a);
                for (int i = 0; i < n; i++)
                {
                    int k = s * n + i;
                    v[k] = new Vector3(p[i].x, p[i].y * co, p[i].y * si);
                    nn[k] = new Vector3(pn[i].x, pn[i].y * co, pn[i].y * si);
                    uv[k] = new Vector2(s * 4f / S, 1 - p[i].z);
                }
            }

            var tr = new List<int>();
            for (int s = 0; s < S; s++)
                for (int i = 0; i < n - 1; i++)
                {
                    int a = s * n + i, b = a + 1, d = a + n, e = d + 1;
                    tr.Add(a);
                    tr.Add(b);
                    tr.Add(e);
                    tr.Add(a);
                    tr.Add(e);
                    tr.Add(d);
                }

            for (int t = 0; t < tr.Count; t += 3)
            {
                var g = Vector3.Cross(v[tr[t + 1]] - v[tr[t]], v[tr[t + 2]] - v[tr[t]]);
                if (Vector3.Dot(g, nn[tr[t]] + nn[tr[t + 1]] + nn[tr[t + 2]]) < 0)
                    (tr[t + 1], tr[t + 2]) = (tr[t + 2], tr[t + 1]);
            }

            var m = new Mesh{name = "lastik"};
            m.vertices = v;
            m.normals = nn;
            m.uv = uv;
            m.SetTriangles(tr, 0);
            m.RecalculateBounds();
            m.RecalculateTangents();
            cache[key] = m;
            return m;
        }
    }
}
