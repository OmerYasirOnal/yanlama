using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

namespace Yanlama.EditorTools
{
    /// city.json + üretilen örgülerden oynanabilir mahalle sahnesini kurar.
    public static class CityScene
    {
        [Serializable]
        public class P
        {
            public string p, k;
            public float x, y, z, ry, s;
        }

        [Serializable]
        public class C
        {
            public float x, y, z, ry, sx, sy, sz;
        }

        [Serializable]
        public class V
        {
            public float x, y, z, ry;
        }

        [Serializable]
        public class A
        {
            public float x, y, z, ry, nx, ny, nz;
            public int i;
            public string renk;
        }

        [Serializable]
        public class H
        {
            public float x, y, z, hx, hy, hz;
        }

        [Serializable]
        public class J
        {
            public A[] parkli;
            public H[] projeler;
            public P[] props;
            public C[] cols;
            public V[] lamps;
            public V spawn, lot, park;
        }

        const string Pre = "Assets/_Game/Art/Prefabs/", Mod = "Assets/_Game/Art/Models/", Gen = "Assets/_Game/Art/Generated/";
        public const string Path_ = "Assets/_Game/Scenes/Mahalle.unity";
        static Texture2D Tx(string p)
        {
            foreach (var e in new[]{".jpg", ".png"})
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p + e);
                if (t)
                    return t;
            }

            return null;
        }

        static readonly Dictionary<string, Material> mc = new();
        static Material ModelMat(string model, string mat)
        {
            var key = model + "__" + mat;
            if (mc.TryGetValue(key, out var c) && c)
                return c;
            var dir = Mod + model + "/";
            string pf = Tx(dir + mat + "_d") ? mat : null;
            if (pf == null)
            {
                var all = Directory.GetFiles(dir, "*_d.*").Where(f => !f.EndsWith(".meta")).Select(f => Path.GetFileNameWithoutExtension(f)[..^2]).ToArray();
                pf = all.FirstOrDefault(a => mat.Contains(a) || a.Contains(mat)) ?? all.FirstOrDefault();
            }

            var m = Mats.New("M_" + key);
            bool has = Tx(dir + mat + "_d");
            var useN = Tx(dir + mat + "_n") ? mat : pf;
            if (has || !Tx(dir + mat + "_n"))
                m.SetTexture("_BaseColorMap", Tx(dir + pf + "_d"));
            else
                m.SetColor("_BaseColor", new Color(.06f, .06f, .065f));
            m.SetTexture("_NormalMap", Tx(dir + useN + "_n"));
            var mk = Tx(dir + useN + "_m");
            if (mk)
            {
                m.SetTexture("_MaskMap", mk);
                m.SetFloat("_Metallic", 1);
                m.SetFloat("_SmoothnessRemapMax", .92f);
            }
            else
                m.SetFloat("_Smoothness", .35f);
            HDMaterial.ValidateMaterial(m);
            if (model.StartsWith("shrub") || mat.Contains("leaves"))
            {
                m.SetFloat("_DoubleSidedEnable", 1);
                HDMaterial.ValidateMaterial(m);
            }

            EditorUtility.SetDirty(m);
            return mc[key] = m;
        }

        static readonly Dictionary<string, float> mass = new()
        {["plastic_crate_01"] = 2, ["plastic_monobloc_chair_01"] = 3, ["standing_chalkboard_01"] = 7, ["old_tyre"] = 9, ["potted_plant_01"] = 9, ["wooden_crate_01"] = 14, ["cardboard_box_01"] = 1.5f, ["trashbag"] = 4};
        public static GameObject Model(string k)
        {
            if (k is "power_box_01" or "bench_vice_01" or "potted_plant_01")
                return null;
            var path = Pre + k + ".prefab";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{Mod}{k}/{k}.fbx");
            if (!src)
            {
                Debug.LogWarning("model yok " + k);
                return null;
            }

            var root = new GameObject(k);
            var o = Object.Instantiate(src, root.transform, false);
            if (o.GetComponentsInChildren<MeshRenderer>().Any(r => r.name.EndsWith("_LOD1")))
                foreach (var r in o.GetComponentsInChildren<MeshRenderer>())
                    if (!r.name.EndsWith("_LOD1"))
                        Object.DestroyImmediate(r.gameObject);
            var rs = o.GetComponentsInChildren<MeshRenderer>();
            if (k is "exterior_aircon_unit" or "metal_trash_can")
            {
                var keep = rs.Where(r => !r.name.Contains("rust")).OrderBy(r => r.name).First();
                foreach (var r in rs)
                    if (Vector2.Distance(new Vector2(r.bounds.center.x, r.bounds.center.z), new Vector2(keep.bounds.center.x, keep.bounds.center.z)) > .45f)
                        Object.DestroyImmediate(r.gameObject);
                rs = o.GetComponentsInChildren<MeshRenderer>();
            }

            var b = rs[0].bounds;
            foreach (var r in rs)
            {
                b.Encapsulate(r.bounds);
                r.sharedMaterials = r.sharedMaterials.Select(m => ModelMat(k, m ? m.name : k)).ToArray();
            }

            o.transform.localPosition = k == "exterior_aircon_unit" ? new Vector3(-b.min.x, -b.min.y, -b.min.z) : k == "water_manhole_cover" ? new Vector3(-b.center.x, .056f - b.max.y, -b.center.z) : new Vector3(-b.center.x, -b.min.y, -b.center.z);
            if (k is not "exterior_aircon_unit" and not "water_manhole_cover")
            {
                var bc = root.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, b.size.y / 2, 0);
                bc.size = b.size * .96f;
            }

            if (mass.TryGetValue(k, out var kg))
            {
                var rb = root.AddComponent<Rigidbody>();
                rb.mass = kg;
                rb.linearDamping = .2f;
                rb.angularDamping = .3f;
                root.AddComponent<Prop>();
                root.layer = 8;
            }

            var lg = root.AddComponent<LODGroup>();
            lg.SetLODs(new[]{new LOD(k == "exterior_aircon_unit" ? .028f : .02f, rs)});
            lg.RecalculateBounds();
            var pf = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return pf;
        }

        /// Çarpınca devrilen trafik dubası
        static GameObject Duba()
        {
            var g = YMesh.Build("alan", Mats.Get, lods: false);
            var root = new GameObject("duba") { layer = 8 };
            var o = Object.Instantiate(g.transform.Find("duba").gameObject, root.transform, false);
            Object.DestroyImmediate(g);
            var bc = root.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, .32f, 0);
            bc.size = new Vector3(.32f, .64f, .32f);
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 3;
            rb.linearDamping = .2f;
            rb.angularDamping = .3f;
            root.AddComponent<Prop>();
            var lg = root.AddComponent<LODGroup>();
            lg.SetLODs(new[]{new LOD(.01f, o.GetComponentsInChildren<Renderer>())});
            lg.RecalculateBounds();
            var pf = PrefabUtility.SaveAsPrefabAsset(root, Pre + "duba.prefab");
            Object.DestroyImmediate(root);
            return pf;
        }

        /// Yanlama alanının köşe direğindeki projektör: beyaz, geniş, ortaya bakar.
        static Light Projektor(H p, Transform ust, bool golge)
        {
            var g = new GameObject("projektor");
            g.transform.SetParent(ust);
            var yer = new Vector3(p.x, p.y, p.z);
            g.transform.SetPositionAndRotation(yer, Quaternion.LookRotation(new Vector3(p.hx, p.hy, p.hz) - yer));
            var li = g.AddComponent<Light>();
            li.type = LightType.Spot;
            var h = g.AddHDLight(LightType.Spot);
            li.spotAngle = 105;
            h.innerSpotPercent = 35;
            li.lightUnit = LightUnit.Candela;
            li.intensity = 60000;
            li.range = 85;
            li.color = new Color(1, .97f, .90f);
            li.shadows = golge ? LightShadows.Soft : LightShadows.None;
            h.SetShadowResolutionOverride(false);
            h.SetShadowResolutionLevel(1);
            h.fadeDistance = 220;
            h.shadowFadeDistance = 90;
            h.volumetricDimmer = .35f;
            h.shapeRadius = .25f;
            li.enabled = false;
            return li;
        }

        static GameObject[] Trees()
        {
            var g = YMesh.Build("trees", Mats.Get, lods: false);
            var o = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                var r = new GameObject("agac" + i);
                var l = new LOD[3];
                float[] h = {.32f, .11f, .015f};
                for (int k = 0; k < 3; k++)
                {
                    var t = g.transform.Find($"agac{i}_{k}");
                    var q = Object.Instantiate(t.gameObject, r.transform, false);
                    q.name = "l" + k;
                    var mr = q.GetComponent<MeshRenderer>();
                    if (k == 2)
                        mr.shadowCastingMode = ShadowCastingMode.On;
                    l[k] = new LOD(h[k], new Renderer[]{mr});
                }

                var lg = r.AddComponent<LODGroup>();
                lg.SetLODs(l);
                lg.fadeMode = LODFadeMode.CrossFade;
                lg.animateCrossFading = true;
                lg.RecalculateBounds();
                var c = r.AddComponent<CapsuleCollider>();
                c.radius = i == 2 ? .16f : .20f;
                c.height = 4;
                c.center = Vector3.up * 2;
                o[i] = PrefabUtility.SaveAsPrefabAsset(r, Pre + r.name + ".prefab");
                Object.DestroyImmediate(r);
            }

            Object.DestroyImmediate(g);
            return o;
        }

        static T Set<T>(VolumeProfile p, Action<T> a)
            where T : VolumeComponent
        {
            if (!p.TryGet(out T c))
            {
                c = p.Add<T>();
            }

            a(c);
            return c;
        }

        /// Ağın işlemcideki kopyasını bıraktırır; yalnız çizilen, çarpışması ve ezilmesi olmayan ağlar için.
        static void YalnizCiz(GameObject g)
        {
            foreach (var f in g.GetComponentsInChildren<MeshFilter>(true))
            {
                var o = new SerializedObject(f.sharedMesh);
                var q = o.FindProperty("m_IsReadable");
                if (!q.boolValue)
                    continue;
                q.boolValue = false;
                o.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static VolumeProfile Prof(string n)
        {
            var pth = $"Assets/_Game/Settings/{n}.asset";
            Directory.CreateDirectory("Assets/_Game/Settings");
            AssetDatabase.DeleteAsset(pth);
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, pth);
            return p;
        }

        static void SaveProf(VolumeProfile p)
        {
            foreach (var c in p.components)
                if (!AssetDatabase.Contains(c))
                {
                    c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                    AssetDatabase.AddObjectToAsset(c, p);
                }

            EditorUtility.SetDirty(p);
        }

        /// Gökyüzünü Resources/Gok altında bir kayda bağlar, kaydın adını döndürür
        static string Sky(string n)
        {
            const string d = "Assets/_Game/Resources/Gok";
            Directory.CreateDirectory(d);
            var g = AssetDatabase.LoadAssetAtPath<Gok>($"{d}/{n}.asset");
            if (!g)
                AssetDatabase.CreateAsset(g = ScriptableObject.CreateInstance<Gok>(), $"{d}/{n}.asset");
            g.kup = AssetDatabase.LoadAssetAtPath<Cubemap>($"Assets/_Game/Art/Sky/{n}.hdr");
            EditorUtility.SetDirty(g);
            return n;
        }

        /// Kaldırım kenarına duran arabalar: Resources/Cars/park_*.prefab (tekerleği yere değen, önü +z'ye bakan, LOD'lu sade model).
        /// Hepsi yerinde sabittir, çarpan araba duvara çarpmış gibi hasar alır. Boya "paint" adlı malzemeye renk başına bir kopya olarak verilir.
        static void ParkEt(A[] yerler, Transform city)
        {
            if (yerler == null)
                return;
            var modeller = Directory.GetFiles("Assets/_Game/Resources/Cars", "park_*.prefab").OrderBy(f => f, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>).Where(m => m).ToArray();
            if (modeller.Length == 0)
            {
                Debug.LogWarning("park_*.prefab yok, sokakta park etmiş araba olmayacak");
                return;
            }

            var kok = new GameObject("ParkEtmis");
            kok.transform.SetParent(city);
            var boyalar = new Dictionary<(Material, string), Material>();
            foreach (var y in yerler)
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(modeller[y.i % modeller.Length], kok.transform);
                var egim = Quaternion.FromToRotation(Vector3.up, new Vector3(y.nx, y.ny, y.nz));
                g.transform.SetPositionAndRotation(new Vector3(y.x, y.y, y.z), egim * Quaternion.Euler(0, y.ry, 0));
                foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true))
                    r.sharedMaterials = r.sharedMaterials.Select(m => Boya(m, y.renk, boyalar)).ToArray();
                if (!g.GetComponentInChildren<Collider>())
                {
                    var bc = g.AddComponent<BoxCollider>();
                    bc.center = new Vector3(0, .7f, 0);
                    bc.size = new Vector3(1.65f, 1.2f, 4.2f);
                }

                foreach (var t in g.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.OccludeeStatic);
            }
        }

        static Material Boya(Material m, string renk, Dictionary<(Material, string), Material> kopya)
        {
            if (!m || !m.name.Contains("paint") || string.IsNullOrEmpty(renk))
                return m;
            if (kopya.TryGetValue((m, renk), out var k))
                return k;
            k = new Material(m) { name = m.name + "_" + renk };
            k.SetColor("_BaseColor", Hx(renk));
            return kopya[(m, renk)] = k;
        }

        /// Sahne kaydında hiçbir gökyüzü durmasın, yoksa oyun onu hep bellekte tutar
        static void GokSil(Env env)
        {
            if (env.volume.sharedProfile.TryGet(out HDRISky s))
                s.hdriSky.Override(null);
            EditorUtility.SetDirty(env.volume.sharedProfile);
        }

        static Color Hx(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h, out var c);
            return c;
        }

        public static string Build()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var log = "";
            void Tick(string n)
            {
                log += $"{n} {sw.ElapsedMilliseconds / 1000f:F1}s, ";
                sw.Restart();
            }

            Mats.Clear();
            mc.Clear();
            Directory.CreateDirectory(Pre);
            Directory.CreateDirectory("Assets/_Game/Scenes");
            var j = JsonUtility.FromJson<J>(File.ReadAllText(Path.Combine(YMesh.RawDir, "city.json")));
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var env = new GameObject("Ortam").AddComponent<Env>();
            var city = new GameObject("Mahalle");
            env.city = city;
            var gr = YMesh.Build("city_ground", Mats.Get, lods: false);
            gr.transform.SetParent(city.transform);
            foreach (Transform t in gr.transform)
            {
                t.gameObject.isStatic = true;
                if (t.name.StartsWith("zemin"))
                    t.gameObject.AddComponent<MeshCollider>().sharedMesh = t.GetComponent<MeshFilter>().sharedMesh;
                if (t.name is "cizgiler" or "yamalar")
                    t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            Tick("zemin");
            var bl = YMesh.Build("city_bld", Mats.Get);
            bl.transform.SetParent(city.transform);
            // Birleştirme (BatchingStatic) yok: birleşen ağ uzaktaki sade düzeyleri (Mesh LOD) kaybeder, bellekte bir kopya daha tutar.
            foreach (Transform t in bl.transform)
            {
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, ~StaticEditorFlags.BatchingStatic);
                if (t.name.StartsWith("ince_"))
                    t.gameObject.layer = Render.Ince;
            }

            YalnizCiz(bl);
            Tick("bina");
            var cr = new GameObject("Carpisma");
            cr.transform.SetParent(city.transform);
            foreach (var c in j.cols)
            {
                var g = new GameObject("k");
                g.transform.SetParent(cr.transform);
                g.transform.SetPositionAndRotation(new Vector3(c.x, c.y, c.z), Quaternion.Euler(0, c.ry, 0));
                g.AddComponent<BoxCollider>().size = new Vector3(c.sx, c.sy, c.sz);
                g.isStatic = true;
            }

            var pf = new Dictionary<string, GameObject>();
            foreach (var k in j.props.Select(p => p.p).Distinct())
                if (k == "duba")
                    pf[k] = Duba();
                else if (!k.StartsWith("agac"))
                    pf[k] = Model(k);
            var tr = Trees();
            for (int i = 0; i < 3; i++)
                pf["agac" + i] = tr[i];
            Tick("model");
            var pr = new GameObject("Esya");
            pr.transform.SetParent(city.transform);
            int cnt = 0;
            foreach (var p in j.props)
            {
                if (!pf.TryGetValue(p.p, out var a) || !a)
                    continue;
                var g = (GameObject)PrefabUtility.InstantiatePrefab(a, pr.transform);
                g.transform.SetPositionAndRotation(new Vector3(p.x, p.y, p.z), Quaternion.Euler(0, p.ry, 0));
                if (p.s > 0 && p.s != 1)
                    g.transform.localScale = Vector3.one * p.s;
                if (p.k != "d")
                    foreach (var q in g.GetComponentsInChildren<Transform>())
                        GameObjectUtility.SetStaticEditorFlags(q.gameObject, StaticEditorFlags.OccludeeStatic);
                cnt++;
            }

            ParkEt(j.parkli, city.transform);
            Tick("yerleşim");
            var sg = new GameObject("Gunes");
            sg.transform.SetParent(env.transform);
            var sun = sg.AddComponent<Light>();
            sun.type = LightType.Directional;
            var hs = sg.AddHDLight(LightType.Directional);
            sun.lightUnit = LightUnit.Lux;
            sun.shadows = LightShadows.Soft;
            hs.angularDiameter = .6f;
            hs.useContactShadow.useOverride = true;
            hs.useContactShadow.@override = true;
            hs.SetShadowResolutionOverride(false);
            hs.SetShadowResolutionLevel(2);
            hs.interactsWithSky = false;
            env.sun = sun;
            var ls = new List<Light>();
            var lr = new GameObject("Lambalar");
            lr.transform.SetParent(env.transform);
            foreach (var l in j.lamps)
            {
                var g = new GameObject("lamba");
                g.transform.SetParent(lr.transform);
                g.transform.SetPositionAndRotation(new Vector3(l.x, l.y, l.z), Quaternion.Euler(90, 0, 0));
                var li = g.AddComponent<Light>();
                li.type = LightType.Spot;
                var h = g.AddHDLight(LightType.Spot);
                li.spotAngle = 142;
                h.innerSpotPercent = 30;
                li.lightUnit = LightUnit.Candela;
                li.intensity = 3000;
                li.range = 26;
                li.color = new Color(1, .77f, .50f);
                li.shadows = LightShadows.None;
                h.fadeDistance = 140;
                h.volumetricDimmer = .5f;
                h.shapeRadius = .12f;
                li.enabled = false;
                ls.Add(li);
            }

            if (j.projeler != null)
                for (int i = 0; i < j.projeler.Length; i++)
                    ls.Add(Projektor(j.projeler[i], lr.transform, i % 2 == 0));
            env.lamps = ls.ToArray();
            Isik(env);
            Vector3 V3(V v) => new(v.x, v.y, v.z);
            foreach (var(n, v)in new[]{("Baslangic", j.spawn), ("Pist", j.lot), ("Park", j.park)})
            {
                var g = new GameObject(n);
                g.transform.SetParent(env.transform);
                g.transform.SetPositionAndRotation(V3(v), Quaternion.Euler(0, v.ry, 0));
            }

            env.Set(0);
            GokSil(env);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Path_);
            AssetDatabase.SaveAssets();
            Tick("ışık+kayıt");
            return $"{log} eşya {cnt}, lamba {ls.Count}";
        }

        /// Işık, gökyüzü, pozlama ve dört saat. Açık sahnede tek başına da çalışır: yapıları yeniden kurmadan ışık denemek için.
        [MenuItem("Yanlama/Işığı yenile")]
        public static string Isik()
        {
            var env = Object.FindFirstObjectByType<Env>();
            Isik(env);
            env.Set(0);
            GokSil(env);
            EditorUtility.SetDirty(env);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            return "ışık yenilendi";
        }

        static void Isik(Env env)
        {
            var prof = Prof("Mahalle");
            var vol = env.volume;
            if (!vol)
            {
                var vg = new GameObject("Hacim");
                vg.transform.SetParent(env.transform);
                vol = vg.AddComponent<Volume>();
            }

            vol.isGlobal = true;
            vol.sharedProfile = prof;
            env.volume = vol;
            Set<VisualEnvironment>(prof, v =>
            {
                v.skyType.Override((int)SkyType.HDRI);
                v.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            });
            Set<HDRISky>(prof, s => s.updateMode.Override(EnvironmentUpdateMode.OnChanged));
            Set<Exposure>(prof, e =>
            {
                e.mode.Override(ExposureMode.AutomaticHistogram);
                e.meteringMode.Override(MeteringMode.CenterWeighted);
                e.histogramPercentages.Override(new Vector2(40, 92));
                e.adaptationMode.Override(AdaptationMode.Progressive);
                e.adaptationSpeedDarkToLight.Override(3f);
                e.adaptationSpeedLightToDark.Override(2f);
            });
            Set<Fog>(prof, f =>
            {
                f.enabled.Override(true);
                f.colorMode.Override(FogColorMode.SkyColor);
                f.baseHeight.Override(-5);
                f.maximumHeight.Override(90);
                f.enableVolumetricFog.Override(true);
                f.albedo.Override(new Color(.92f, .95f, 1));
                f.depthExtent.Override(70);
                f.meanFreePath.Override(900);
            });
            Set<Tonemapping>(prof, t => t.mode.Override(TonemappingMode.ACES));
            Set<Bloom>(prof, b =>
            {
                b.intensity.Override(.16f);
                b.scatter.Override(.66f);
            });
            Set<ScreenSpaceAmbientOcclusion>(prof, a =>
            {
                a.intensity.Override(1.5f);
                a.directLightingStrength.Override(.15f);
                a.radius.Override(1.6f);
                a.quality.Override(1);
            });
            Set<ScreenSpaceReflection>(prof, s =>
            {
                s.enabled.Override(true);
                s.quality.Override(1);
            });
            Set<ContactShadows>(prof, c =>
            {
                c.enable.Override(true);
                c.length.Override(.25f);
                c.maxDistance.Override(40);
            });
            Set<HDShadowSettings>(prof, h =>
            {
                h.maxShadowDistance.Override(170);
                h.cascadeShadowSplitCount.Override(4);
                h.cascadeShadowSplit0.Override(.06f);
                h.cascadeShadowSplit1.Override(.17f);
                h.cascadeShadowSplit2.Override(.42f);
            });
            Set<MotionBlur>(prof, m =>
            {
                m.intensity.Override(.45f);
                m.quality.Override(0);
            });
            Set<Vignette>(prof, v =>
            {
                v.intensity.Override(.20f);
                v.smoothness.Override(.5f);
            });
            Set<ColorAdjustments>(prof, c =>
            {
                c.contrast.Override(0);
                c.saturation.Override(2);
            });
            Set<WhiteBalance>(prof, w => w.temperature.Override(0));
            Set<FilmGrain>(prof, g =>
            {
                g.type.Override(FilmGrainLookup.Thin1);
                g.intensity.Override(.12f);
            });
            Set<IndirectLightingController>(prof, i => i.indirectDiffuseLightingMultiplier.Override(1.25f));
            SaveProf(prof);
            env.lampGlass = Mats.Get("lambacam");
            env.windows = Mats.Get("wglass");
            env.shops = Mats.Get("vitrin");
            env.signs = Mats.Get("tabela");
            // Caddenin yönü 84 derece: ikindi ve gün batımında güneş caddeye boylu boyunca vurur, yoksa yol bütünüyle gölgede kalır.
            // skyAz = (gök resmindeki güneşin yönü, tools/out/sky.json) - sunAz. Böylece gökteki güneş ile gölgeler aynı yerden gelir.
            env.presets = new[]
            {
                new Env.Preset
                {
                    title = "Gündüz", sky = Sky("kloofendal_48d_partly_cloudy_puresky"),
                    skyLux = 18000, sunLux = 105000, sunEl = 47.9f, sunAz = 124.2f, skyAz = 90, sun = Hx("FFF4E4"),
                    evMin = 11.5f, evMax = 15f, evComp = 1.5f, evStart = 14.2f, fogDist = 2200, fog = Color.white, night = 0
                },
                new Env.Preset
                {
                    title = "İkindi", sky = Sky("qwantani_late_afternoon_puresky"),
                    skyLux = 8500, sunLux = 72000, sunEl = 21, sunAz = 100, skyAz = 116.2f, sun = Hx("FFD2A0"), warm = 14, tint = 10,
                    evMin = 10.5f, evMax = 14.5f, evComp = 1.5f, evStart = 13.2f, fogDist = 2400, fog = Hx("FFF1DC"), night = 0
                },
                new Env.Preset
                {
                    title = "Gün batımı", sky = Sky("belfast_sunset_puresky"),
                    skyLux = 1500, sunLux = 22000, sunEl = 9, sunAz = 91, skyAz = 125.2f, sun = Hx("FFA262"), warm = 26, tint = 2,
                    evMin = 8, evMax = 12.5f, evComp = 1.15f, evStart = 10.8f, fogDist = 1500, fog = Hx("FFDCC0"), night = .35f
                },
                new Env.Preset
                {
                    title = "Gece", sky = Sky("qwantani_night_puresky"),
                    skyLux = .6f, sunLux = .5f, sunEl = 38, sunAz = 200, skyAz = 0, sun = Hx("9DB6FF"), warm = -7, tint = 4,
                    evMin = 1.8f, evMax = 5.5f, evComp = .95f, evStart = 4f, fogDist = 500, fog = Hx("B8C4E0"), night = 1
                }
            };
        }

        static Camera cam;
        public static Camera Cam()
        {
            if (cam)
                return cam;
            var g = new GameObject("_onizleme")
            {hideFlags = HideFlags.DontSave};
            cam = g.AddComponent<Camera>();
            cam.nearClipPlane = .08f;
            cam.farClipPlane = 900;
            var h = g.AddComponent<HDAdditionalCameraData>();
            h.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            return cam;
        }

        /// x,z yer; h zeminden yükseklik; yaw/pitch derece
        public static string Shot(string name, float x, float z, float h, float yaw, float pitch, float fov = 60, int tod = 0, int warm = 24)
        {
            var e = Object.FindFirstObjectByType<Env>();
            e.Set(tod);
            DynamicGI.UpdateEnvironment();

            var c = Cam();
            Physics.SyncTransforms();
            float y = Physics.Raycast(new Vector3(x, 60, z), Vector3.down, out var hit, 200) ? hit.point.y : 0;
            c.transform.SetPositionAndRotation(new Vector3(x, y + h, z), Quaternion.Euler(pitch, yaw, 0));
            c.fieldOfView = fov;
            Preview.Shoot(c, name, 1600, 900, warm);
            return $"{name} y={y:F2} {hit.collider?.name}";
        }
    }
}
