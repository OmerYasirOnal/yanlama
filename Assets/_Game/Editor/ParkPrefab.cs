using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Yanlama.EditorTools
{
    /// Kaldırım kenarına duran sade arabalar: tools/car_park.py çıktısından Resources/Cars/park_<ad>_<0..3>.prefab.
    /// Dördünün yalnız plakası ve örnek rengi ayrıdır. Yakın hâl 6-7 bin, uzak hâl 2 binden az üçgen; iki malzeme.
    /// Gövde rengi dışarıdan verilir: adında "paint" geçen malzemenin _BaseColor değeri.
    public static class ParkPrefab
    {
        const string Dir = "Assets/_Game/Resources/Cars/";
        static readonly (string id, Vector3 boy, string[] renk)[] Arabalar =
        {
            ("atmaca", new Vector3(1.61f, 1.39f, 4.27f), new[]{"DAD8D0", "B9A987", "5A1318", "8C9094"}),
            ("poyraz", new Vector3(1.71f, 1.25f, 4.49f), new[]{"8E9296", "101114", "7A0F14", "16233C"}),
            ("lodos", new Vector3(1.75f, 1.40f, 4.70f), new[]{"D8D8D6", "24272B", "8A8F95", "1C3328"})
        };

        static Material Mat(string ad, string id, Color renk, float cila)
        {
            var m = Mats.New(ad);
            m.SetColor("_BaseColor", renk);
            m.SetTexture("_BaseColorMap", Mats.T($"park_{id}_d"));
            m.SetTexture("_NormalMap", Mats.T($"park_{id}_n"));
            m.SetTexture("_MaskMap", Mats.T($"park_{id}_m"));
            m.SetFloat("_MetallicRemapMax", 1);
            m.SetFloat("_SmoothnessRemapMax", 1);
            m.SetFloat("_CoatMask", cila);
            HDMaterial.ValidateMaterial(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Boya(string id, string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return Mat($"park_{id}_paint_{hex}", id, c, .35f);
        }

        static Renderer Parca(Transform kok, string ad, Mesh mesh, Material[] mat)
        {
            var g = new GameObject(ad);
            g.transform.SetParent(kok, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterials = mat;
            return r;
        }

        static void Kutu(GameObject g, Vector3 orta, Vector3 boy)
        {
            var c = g.AddComponent<BoxCollider>();
            c.center = orta;
            c.size = boy;
        }

        public static string Build()
        {
            Directory.CreateDirectory(Dir);
            string o = "";
            foreach (var (id, boy, renkler) in Arabalar)
            {
                var parca = Mat($"park_{id}_parca", id, Color.white, 0);
                var ag = YMesh.Build("park_" + id, _ => parca, lods: false);
                Mesh M(string n) => ag.transform.Find(n).GetComponent<MeshFilter>().sharedMesh;
                for (int i = 0; i < renkler.Length; i++)
                {
                    var g = new GameObject($"park_{id}_{i}");
                    var mat = new[]{Boya(id, renkler[i]), parca};
                    var yakin = Parca(g.transform, "yakin", M($"yakin_{i}"), mat);
                    var uzak = Parca(g.transform, "uzak", M($"uzak_{i}"), mat);
                    var lod = g.AddComponent<LODGroup>();
                    lod.SetLODs(new[]{new LOD(.16f, new[]{yakin}), new LOD(.012f, new[]{uzak})});
                    lod.RecalculateBounds();
                    Kutu(g, new Vector3(0, .52f, 0), new Vector3(boy.x, .72f, boy.z));
                    Kutu(g, new Vector3(0, (.88f + boy.y) / 2, -.25f), new Vector3(boy.x * .78f, boy.y - .88f, boy.z * .46f));
                    PrefabUtility.SaveAsPrefabAsset(g, Dir + g.name + ".prefab");
                    Object.DestroyImmediate(g);
                }

                o += $"park_{id}: {M("yakin_0").triangles.Length / 3} / {M("uzak_0").triangles.Length / 3} üçgen; ";
                Object.DestroyImmediate(ag);
            }

            AssetDatabase.SaveAssets();
            return o;
        }
    }
}
