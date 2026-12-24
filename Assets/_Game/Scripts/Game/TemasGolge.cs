using UnityEngine;

namespace Yanlama
{
    /// Garajda arabanın altındaki temas gölgesi: gövdenin altında yumuşak, tekerlerin altında koyu.
    /// Tavan ışıkları gölgesizdir, araba bu yüzden havada duruyormuş gibi görünürdü. Araba alçaldıkça gölge koyulaşır ve toplanır.
    public class TemasGolge : MonoBehaviour
    {
        const float Yari = 2.4f, En = 1.1f, Yumusak = .5f;

        public Material mat;
        readonly MeshRenderer[] g = new MeshRenderer[5];
        Texture2D doku;
        Mesh kare;

        void Awake()
        {
            doku = Doku();
            kare = new Mesh
            {
                name = "temas",
                vertices = new Vector3[]{new(-1, 0, -1), new(-1, 0, 1), new(1, 0, 1), new(1, 0, -1)},
                uv = new Vector2[]{new(0, 0), new(0, 1), new(1, 1), new(1, 0)},
                triangles = new[]{0, 1, 2, 0, 2, 3}
            };
            kare.RecalculateNormals();
            for (int i = 0; i < g.Length; i++)
            {
                var o = new GameObject("temas");
                o.transform.SetParent(transform, false);
                o.AddComponent<MeshFilter>().sharedMesh = kare;
                g[i] = o.AddComponent<MeshRenderer>();
                g[i].material = mat;
                g[i].material.SetTexture("_UnlitColorMap", doku);
                g[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        void OnDestroy()
        {
            Destroy(doku);
            Destroy(kare);
            foreach (var r in g)
                if (r)
                    Destroy(r.sharedMaterial);
        }

        /// Kenarı yumuşayan, köşesi yuvarlak dikdörtgen; ölçüler metre oranında.
        static Texture2D Doku()
        {
            const int W = 64, H = 128;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true, true){wrapMode = TextureWrapMode.Clamp};
            var p = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Abs((x + .5f) / W * 2 - 1) * En - (En - Yumusak));
                    float dy = Mathf.Max(0, Mathf.Abs((y + .5f) / H * 2 - 1) * Yari - (Yari - Yumusak));
                    float a = 1 - Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / (Yumusak * .97f));
                    p[y * W + x] = new Color32(255, 255, 255, (byte)(255 * a * a * (3 - 2 * a)));
                }

            t.SetPixels32(p);
            t.Apply(true, true);
            return t;
        }

        void LateUpdate()
        {
            var o = Game.I;
            if (!o || !o.vis || !o.phys)
                return;
            var t = o.vis.transform;
            float zemin = transform.position.y, alcak = Mathf.InverseLerp(.02f, -.09f, t.position.y - zemin);
            var duz = Quaternion.Euler(0, t.eulerAngles.y, 0);
            var yer = new Vector3(t.position.x, zemin, t.position.z);
            float tasma = Mathf.Lerp(.24f, .12f, alcak);
            Koy(0, yer, duz, o.vis.width * .5f + tasma, o.vis.length * .5f + tasma, Mathf.Lerp(.80f, .93f, alcak));
            var m = o.vis.meta;
            for (int i = 0; i < 4; i++)
                Koy(i + 1, yer + duz * new Vector3((i % 2 == 0 ? -1 : 1) * m.track, .001f, i < 2 ? m.axF : m.axR), duz, .19f, .27f, .95f);
        }

        void Koy(int i, Vector3 p, Quaternion q, float en, float boy, float koyu)
        {
            g[i].transform.SetPositionAndRotation(p + Vector3.up * .007f, q);
            g[i].transform.localScale = new Vector3(en, 1, boy);
            g[i].sharedMaterial.SetColor("_UnlitColor", new Color(.012f, .012f, .014f, koyu));
        }
    }
}
