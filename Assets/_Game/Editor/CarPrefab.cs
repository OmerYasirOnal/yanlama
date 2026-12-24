using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Yanlama.EditorTools
{
    /// Örgü dosyalarından oynanabilir araç prefab'ları üretir.
    public static class CarPrefab
    {
        const string Dir = "Assets/_Game/Resources/Cars/";
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static Mesh Hull(string n, params Vector3[] half)
        {
            var v = half.Concat(half.Select(p => V(-p.x, p.y, p.z))).ToArray();
            var t = new List<int>();
            for (int i = 0; i < v.Length - 2; i++)
            {
                t.Add(i);
                t.Add(i + 1);
                t.Add(i + 2);
            }

            var m = new Mesh{name = n, vertices = v, triangles = t.ToArray()};
            m.RecalculateBounds();
            return m;
        }

        public static string Build()
        {
            Mats.Clear();
            Directory.CreateDirectory(Dir);
            var wh = YMesh.Build("wheels", Mats.Get);
            Mesh WM(string n) => wh.transform.Find(n).GetComponent<MeshFilter>().sharedMesh;
            Material[] WR(string n) => wh.transform.Find(n).GetComponent<MeshRenderer>().sharedMaterials;
            string o = "";
            var crack = Mats.New("catlak");
            crack.SetTexture("_BaseColorMap", Mats.T("catlak_d"));
            crack.SetFloat("_SurfaceType", 1);
            crack.SetFloat("_ZWrite", 0);
            crack.SetFloat("_Smoothness", .6f);
            crack.SetTextureScale("_BaseColorMap", Vector2.one * .75f);
            crack.SetFloat("_DoubleSidedEnable", 1);
            HDMaterial.ValidateMaterial(crack);
            EditorUtility.SetDirty(crack);
            foreach (var id in new[]{"atmaca", "poyraz", "lodos"})
            {
                var g = YMesh.Build("car_" + id, Mats.Get);
                g.name = id;
                g.layer = 9;
                foreach (var t in g.GetComponentsInChildren<Transform>(true))
                    t.gameObject.layer = 9;
                var v = g.AddComponent<CarVisual>();
                v.id = id;
                v.meta = JsonUtility.FromJson<CarVisual.Meta>(AssetDatabase.LoadAssetAtPath<MeshLibrary>($"Assets/_Game/Art/Generated/car_{id}.asset").meta);
                (v.bulbs, v.exhausts, v.tail) = id switch
                {
                    "atmaca" => (new[]{V(.568f, .685f, 2.02f)}, new[]{V(-.42f, .215f, -2.14f)}, V(.72f, .70f, -2.05f)),
                    "poyraz" => (new[]{V(.51f, .58f, 2.12f)}, new[]{V(-.50f, .225f, -2.30f)}, V(.72f, .70f, -2.24f)),
                    _ => (new[]{V(.54f, .632f, 2.22f)}, new[]{V(-.46f, .225f, -2.42f), V(-.39f, .225f, -2.42f)}, V(.76f, .73f, -2.36f))};
                var b = new Bounds();
                bool first = true;
                foreach (var n in new[]{"body", "bumper_f", "bumper_r"})
                {
                    var r = g.transform.Find(n).GetComponent<MeshRenderer>().bounds;
                    if (first)
                    {
                        b = r;
                        first = false;
                    }
                    else
                        b.Encapsulate(r);
                }

                v.length = b.size.z;
                v.roof = b.max.y;
                float hw = g.transform.Find("body").GetComponent<MeshRenderer>().bounds.extents.x * .97f, zf = b.max.z - .02f, zr = b.min.z + .02f;
                v.width = hw * 2;
                v.rims = new[]{WM("rim_sac"), WM("rim_yildiz"), WM("rim_orgu"), WM("rim_alti")};
                v.rimMats0 = WR("rim_sac");
                v.rimMats1 = WR("rim_yildiz");
                v.rimMats2 = WR("rim_orgu");
                v.rimMats3 = WR("rim_alti");
                v.disc = WM("disc");
                v.discMats = WR("disc");
                v.caliper = WM("caliper");
                v.calMats = WR("caliper");
                v.tyreMat = Mats.Get("tyre");
                v.crackMat = crack;
                float belt = id == "poyraz" ? .80f : .84f;
                var h1 = Hull("govde", V(hw * .70f, .22f, zf), V(hw * .70f, .60f, zf), V(hw, .24f, zf - .42f), V(hw, .66f, zf - .42f), V(hw, .24f, zr + .32f), V(hw, .76f, zr + .32f), V(hw * .80f, .26f, zr), V(hw * .80f, .74f, zr), V(hw * .97f, belt, zr + .7f), V(hw * .97f, belt, .75f));
                float rz0 = id == "poyraz" ? .05f : .15f, rz1 = id == "poyraz" ? -.95f : -1.05f;
                var h2 = Hull("kabin", V(hw * .90f, belt, .85f), V(hw * .90f, belt, -1.45f), V(hw * .66f, v.roof - .01f, rz0), V(hw * .66f, v.roof - .01f, rz1));
                var ap = $"{Dir}{id}_hull.asset";
                AssetDatabase.DeleteAsset(ap);
                AssetDatabase.CreateAsset(h1, ap);
                AssetDatabase.AddObjectToAsset(h2, ap);
                v.chassisHull = h1;
                v.cabinHull = h2;
                var pm = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(Dir + "kaporta.asset");
                if (!pm)
                {
                    pm = new PhysicsMaterial("kaporta")
                    {dynamicFriction = .22f, staticFriction = .22f, bounciness = .06f, frictionCombine = PhysicsMaterialCombine.Minimum};
                    AssetDatabase.CreateAsset(pm, Dir + "kaporta.asset");
                }

                foreach (var h in new[]{h1, h2})
                {
                    var c = g.AddComponent<MeshCollider>();
                    c.sharedMesh = h;
                    c.convex = true;
                    c.sharedMaterial = pm;
                }

                var rb = g.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                g.AddComponent<CarPhysics>();
                PrefabUtility.SaveAsPrefabAsset(g, Dir + id + ".prefab");
                o += $"{id}: L {v.length:F2} W {v.width:F2} H {v.roof:F2}; ";
                Object.DestroyImmediate(g);
            }

            Object.DestroyImmediate(wh);
            AssetDatabase.SaveAssets();
            return o + ParkPrefab.Build();
        }
    }
}
