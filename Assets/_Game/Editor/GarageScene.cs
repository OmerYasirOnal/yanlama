using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Yanlama.EditorTools
{
    /// Garaj odası: duvarlar, ışıklar, eşyalar, renk ve pozlama hacmi.
    public static class GarageScene
    {
        static readonly List<Mesh> made = new();
        static GameObject Box(Transform p, string n, Vector3 c, Vector3 s, string mat, bool col = true, Vector3 rot = default)
        {
            var g = new GameObject(n);
            g.transform.SetParent(p, false);
            g.transform.localPosition = c;
            g.transform.localRotation = Quaternion.Euler(rot);
            var v = new List<Vector3>();
            var nn = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            var h = s / 2;
            for (int ax = 0; ax < 3; ax++)
                for (int sg = -1; sg <= 1; sg += 2)
                {
                    int a = (ax + 1) % 3, b = (ax + 2) % 3;
                    int o = v.Count;
                    for (int i = 0; i < 4; i++)
                    {
                        var q = Vector3.zero;
                        q[ax] = sg * h[ax];
                        q[a] = (i is 1 or 2 ? 1 : -1) * h[a];
                        q[b] = (i > 1 ? 1 : -1) * h[b];
                        v.Add(q);
                        var m = Vector3.zero;
                        m[ax] = sg;
                        nn.Add(m);
                        var w = q + c;
                        uv.Add(ax == 0 ? new Vector2(w.z, w.y) : ax == 1 ? new Vector2(w.x, w.z) : new Vector2(w.x, w.y));
                    }

                    if (sg > 0)
                        t.AddRange(new[]{o, o + 1, o + 2, o, o + 2, o + 3});
                    else
                        t.AddRange(new[]{o, o + 2, o + 1, o, o + 3, o + 2});
                }

            var me = new Mesh{name = n};
            me.SetVertices(v);
            me.SetNormals(nn);
            me.SetUVs(0, uv);
            me.SetTriangles(t, 0);
            me.RecalculateTangents();
            made.Add(me);
            g.AddComponent<MeshFilter>().sharedMesh = me;
            g.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get(mat);
            if (col)
                g.AddComponent<BoxCollider>().size = s;
            return g;
        }

        /// Zeminde yağ lekesi. Yer ve boy metre.
        static void Leke(Transform p, float x, float z, float boy, float yon)
        {
            var g = new GameObject("leke");
            g.transform.SetParent(p, false);
            g.transform.localPosition = new Vector3(x, .004f, z);
            g.transform.localRotation = Quaternion.Euler(0, yon, 0);
            float h = boy / 2;
            var me = new Mesh{name = "leke"};
            me.SetVertices(new Vector3[]{new(-h, 0, -h), new(-h, 0, h), new(h, 0, h), new(h, 0, -h)});
            me.SetUVs(0, new Vector2[]{new(0, 0), new(0, 1), new(1, 1), new(1, 0)});
            me.SetTriangles(new[]{0, 1, 2, 0, 2, 3}, 0);
            me.RecalculateNormals();
            me.RecalculateTangents();
            made.Add(me);
            g.AddComponent<MeshFilter>().sharedMesh = me;
            g.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get("g_leke");
        }

        static void Put(Transform p, string model, Vector3 at, float ry, float s = 1)
        {
            var a = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Prefabs/" + model + ".prefab");
            if (!a)
                a = CityScene.Model(model);
            if (!a)
                return;
            var g = Object.Instantiate(a, p, false);
            g.name = model;
            foreach (var c in g.GetComponentsInChildren<Component>())
                if (c is Prop or Rigidbody)
                    Object.DestroyImmediate(c);
            g.transform.localPosition = at;
            g.transform.localRotation = Quaternion.Euler(0, ry, 0);
            g.transform.localScale = Vector3.one * s;
            g.layer = 0;
        }

        /// Garajı sahneye kurar, ışığını ve hacmini ortama bağlar.
        public static GameObject Build(Env env)
        {
            made.Clear();
            var g = new GameObject("Garaj");
            g.transform.position = new Vector3(0, -120, 0);
            var t = g.transform;
            const float X = 9, Z = 8.5f, H = 4.4f;
            Box(t, "zemin_yol", new(0, -.1f, 0), new(X * 2, .2f, Z * 2), "g_zemin");
            var tg = new GameObject("temas_golge");
            tg.transform.SetParent(t, false);
            tg.AddComponent<TemasGolge>().mat = Mats.Get("g_temas");
            Leke(t, 1.9f, 1.4f, 1.1f, 20);
            Leke(t, -2.7f, -.8f, .8f, 140);
            Leke(t, 2.6f, -2.3f, 1.5f, 75);
            Leke(t, -1.6f, 3.4f, .6f, 250);
            Box(t, "tavan", new(0, H + .1f, 0), new(X * 2, .2f, Z * 2), "g_tavan");
            Box(t, "duvar", new(0, H / 2, -Z - .1f), new(X * 2, H, .2f), "g_duvar");
            Box(t, "duvar", new(-X - .1f, H / 2, 0), new(.2f, H, Z * 2), "g_duvar");
            Box(t, "duvar", new(X + .1f, H / 2, 0), new(.2f, H, Z * 2), "g_tugla");
            Box(t, "duvar", new(0, H / 2, Z + .1f), new(X * 2, H, .2f), "g_duvar");
            Box(t, "kepenk", new(0, 1.75f, Z - .03f), new(5.4f, 3.5f, .08f), "g_kepenk");
            foreach (var x in new[]{-2.8f, 2.8f})
                Box(t, "kasa", new(x, 1.8f, Z - .06f), new(.2f, 3.6f, .2f), "g_celik");
            Box(t, "kasa", new(0, 3.62f, Z - .1f), new(5.8f, .42f, .36f), "g_celik");
            foreach (var(c, s)in new[]{(new Vector3(0, .55f, -Z + .015f), new Vector3(X * 2, 1.1f, .03f)), (new Vector3(-X + .015f, .55f, 0), new Vector3(.03f, 1.1f, Z * 2))})
                Box(t, "bant", c, s, "g_bant", false);
            Box(t, "serit", new(0, 1.13f, -Z + .02f), new(X * 2, .06f, .04f), "g_turuncu", false);
            Box(t, "serit", new(-X + .02f, 1.13f, 0), new(.04f, .06f, Z * 2), "g_turuncu", false);
            for (int i = -1; i <= 1; i++)
            {
                Box(t, "kiris", new(0, H - .16f, i * 5f), new(X * 2, .30f, .16f), "g_celik", false);
            }

            foreach (var x in new[]{-X + .15f, X - .15f})
                for (int i = -1; i <= 1; i++)
                    Box(t, "kolon", new(x, H / 2, i * 5f), new(.26f, H, .26f), "g_celik");
            foreach (var x in new[]{-3.1f, 3.1f})
                foreach (var z in new[]{-3.6f, 0, 3.6f})
                {
                    Box(t, "armatur", new(x, 3.72f, z), new(.34f, .07f, 2.3f), "g_beyaz", false);
                    Box(t, "tup", new(x, 3.675f, z), new(.22f, .03f, 2.2f), "g_isik", false);
                    if (z == 0 || x > 0)
                    {
                    }

                    var l = new GameObject("isik").AddComponent<Light>();
                    l.transform.SetParent(t, false);
                    l.transform.localPosition = new(x, 3.64f, z);
                    l.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    l.type = LightType.Rectangle;
                    l.gameObject.AddHDLight(LightType.Rectangle);
                    l.areaSize = new Vector2(.28f, 2.2f);
                    l.lightUnit = LightUnit.Lumen;
                    l.intensity = 4200;
                    l.range = 14;
                    l.color = new Color(1, .96f, .90f);
                    l.shadows = LightShadows.None;
                }

            {
                var k = new GameObject("tepe").AddComponent<Light>();
                k.transform.SetParent(t, false);
                k.transform.localPosition = new(0, 4.1f, .3f);
                k.transform.localRotation = Quaternion.Euler(90, 0, 0);
                k.type = LightType.Spot;
                var h = k.gameObject.AddHDLight(LightType.Spot);
                k.spotAngle = 118;
                h.innerSpotPercent = 40;
                k.lightUnit = LightUnit.Candela;
                k.intensity = 900;
                k.range = 9;
                k.shadows = LightShadows.Soft;
                h.shapeRadius = .35f;
                h.SetShadowResolutionOverride(true);
                h.SetShadowResolution(2048);
            }

            // Genel bakışta sol panelin sağında, arabanın üstünde tam görünür (GarajKamera.Salin bu yüzden yalnız öne döner)
            var sign = Box(t, "yazi", new(-3.3f, 2.7f, -Z + .06f), new(4.6f, 1.43f, .02f), "g_neon", false);
            {
                var m = sign.GetComponent<MeshFilter>().sharedMesh;
                m.uv = m.vertices.Select(q => new Vector2(.5f - q.x / 4.6f, .5f + q.y / 1.43f)).ToArray();
                var l = new GameObject("neon_isik").AddComponent<Light>();
                l.transform.SetParent(t, false);
                l.transform.localPosition = new(-3.3f, 2.65f, -Z + .5f);
                l.type = LightType.Point;
                l.gameObject.AddHDLight(LightType.Point);
                l.lightUnit = LightUnit.Lumen;
                l.intensity = 1300;
                l.range = 6;
                l.color = new Color(1, .40f, .16f);
                l.shadows = LightShadows.None;
            }

            Put(t, "steel_frame_shelves_01", new(-X + .42f, 0, -6.2f), 90);
            Put(t, "steel_frame_shelves_01", new(-X + .42f, 0, -4.9f), 90);
            Put(t, "metal_tool_chest", new(-X + .5f, .85f, -2.6f), 90);
            Put(t, "tool_cart", new(-6.8f, 0, 3.1f), 60);
            Put(t, "metal_toolbox", new(-X + .45f, 1.10f, -6.1f), 90);
            Put(t, "metal_jerrycan", new(-X + .45f, 0, -7.4f), 20);
            Put(t, "plastic_monobloc_chair_01", new(-6.6f, 0, -6.9f), 25);
            Put(t, "cardboard_box_01", new(-X + .45f, 1.12f, -4.8f), 85);
            Put(t, "cardboard_box_01", new(6.9f, 0, 7.4f), 10);
            Put(t, "wooden_crate_01", new(7.6f, 0, 7.2f), -15);
            Put(t, "plastic_crate_01", new(6.2f, 0, 7.5f), 30);
            for (int i = 0; i < 5; i++)
            {
                Put(t, "old_tyre", new(7.7f, .02f + i * .175f, -7.2f), 0);
            }

            for (int i = 0; i < 3; i++)
                Put(t, "old_tyre", new(6.9f, .02f + i * .175f, -7.6f), 0);
            foreach (Transform q in t)
                if (q.name == "old_tyre")
                {
                    q.localRotation = Quaternion.Euler(90, 0, 0);
                    q.localPosition += Vector3.up * .09f;
                }

            Box(t, "tezgah", new(-X + .45f, .82f, -2.1f), new(.75f, .06f, 2.6f), "g_ahsap");
            foreach (var z in new[]{-3.3f, -.9f})
                foreach (var x in new[]{-X + .15f, -X + .76f})
                    Box(t, "ayak", new(x, .4f, z), new(.06f, .8f, .06f), "g_celik");
            var wh = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Resources/Cars/atmaca.prefab").GetComponent<CarVisual>();
            var wm = new[]{wh.rimMats0, wh.rimMats1, wh.rimMats2, wh.rimMats3};
            for (int i = 0; i < 6; i++)
            {
                int k = 1 + i % 3;
                var r = new GameObject("jant");
                r.transform.SetParent(t, false);
                r.transform.localPosition = new(X - .16f, i < 3 ? 2.55f : 1.75f, -3.4f + (i % 3) * .85f);
                r.transform.localRotation = Quaternion.Euler(0, 180, 0);
                r.transform.localScale = new Vector3(.19f, .21f, .21f);
                r.AddComponent<MeshFilter>().sharedMesh = wh.rims[k];
                r.AddComponent<MeshRenderer>().sharedMaterials = wm[k];
            }

            const string lp = "Assets/_Game/Art/Generated/garaj.asset";
            AssetDatabase.DeleteAsset(lp);
            var ml = ScriptableObject.CreateInstance<MeshLibrary>();
            AssetDatabase.CreateAsset(ml, lp);
            foreach (var m in made)
                AssetDatabase.AddObjectToAsset(m, ml);
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            const string pp = "Assets/_Game/Settings/Garaj.asset";
            AssetDatabase.DeleteAsset(pp);
            AssetDatabase.CreateAsset(prof, pp);
            var hs = prof.Add<HDRISky>();
            hs.hdriSky.Override(AssetDatabase.LoadAssetAtPath<Cubemap>("Assets/_Game/Art/Sky/autoshop_01.hdr"));
            hs.skyIntensityMode.Override(SkyIntensityMode.Lux);
            hs.desiredLuxValue.Override(130);
            var ex = prof.Add<Exposure>();
            ex.mode.Override(ExposureMode.Fixed);
            ex.fixedExposure.Override(6.9f);
            var fo = prof.Add<Fog>();
            fo.enabled.Override(false);
            // Zemin ayna değil cilalı beton: yansıma sınırı ona göre aşağıda
            var ss = prof.Add<ScreenSpaceReflection>();
            ss.quality.Override(2);
            var so = new SerializedObject(ss);
            foreach (var (ad, deger) in new[]{("m_MinSmoothness", .55f), ("m_SmoothnessFadeStart", .75f)})
            {
                so.FindProperty(ad + ".m_OverrideState").boolValue = true;
                so.FindProperty(ad + ".m_Value").floatValue = deger;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            var sh = prof.Add<HDShadowSettings>();
            sh.maxShadowDistance.Override(30);
            foreach (var c in prof.components)
            {
                c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(c, prof);
            }

            EditorUtility.SetDirty(prof);
            var vg = new GameObject("GarajHacim");
            vg.transform.SetParent(env.transform);
            var v = vg.AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = 10;
            v.sharedProfile = prof;
            env.garage = v;
            var sp = new GameObject("yer");
            sp.transform.SetParent(t, false);
            sp.transform.localPosition = Vector3.zero;
            return g;
        }
    }
}
