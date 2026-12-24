using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Yanlama.EditorTools
{
    public static class Preview
    {
        public static string OutDir => Path.Combine(Path.GetDirectoryName(Application.dataPath), "tools/out/shots");
        public static void Shoot(Camera c, string name, int w = 1600, int h = 900, int warm = 12)
        {
            Directory.CreateDirectory(OutDir);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            c.targetTexture = rt;
            for (int i = 0; i < warm; i++)
                c.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            t.Apply();
            File.WriteAllBytes($"{OutDir}/{name}.jpg", t.EncodeToJPG(88));
            RenderTexture.active = null;
            c.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(t);
        }

        public static Camera Studio(string sky = "autoshop_01", float ev = 1f, float sun = 0)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var vg = new GameObject("vol");
            var v = vg.AddComponent<Volume>();
            v.isGlobal = true;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            v.sharedProfile = p;
            var ve = p.Add<VisualEnvironment>();
            ve.skyType.Override((int)SkyType.HDRI);
            var s = p.Add<HDRISky>();
            s.hdriSky.Override(AssetDatabase.LoadAssetAtPath<Cubemap>($"Assets/_Game/Art/Sky/{sky}.hdr"));
            s.skyIntensityMode.Override(SkyIntensityMode.Exposure);
            s.exposure.Override(ev);
            var e = p.Add<Exposure>();
            e.mode.Override(ExposureMode.Fixed);
            e.fixedExposure.Override(0);
            var tm = p.Add<Tonemapping>();
            tm.mode.Override(TonemappingMode.ACES);
            var ao = p.Add<ScreenSpaceAmbientOcclusion>();
            ao.intensity.Override(1.2f);
            ao.radius.Override(.6f);
            var fl = GameObject.CreatePrimitive(PrimitiveType.Plane);
            fl.transform.localScale = Vector3.one * 4;
            fl.GetComponent<Renderer>().sharedMaterial = Mats.LitPub("prev_floor", "55565A", 0, .55f);
            if (sun > 0)
            {
                var l = new GameObject("sun").AddComponent<Light>();
                l.type = LightType.Directional;
                l.transform.rotation = Quaternion.Euler(42, 140, 0);
                l.gameObject.AddHDLight(LightType.Directional);
                l.intensity = sun;
                l.shadows = LightShadows.Soft;
            }

            var cg = new GameObject("cam");
            var c = cg.AddComponent<Camera>();
            cg.AddComponent<HDAdditionalCameraData>().antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            c.nearClipPlane = .03f;
            c.farClipPlane = 500;
            DynamicGI.UpdateEnvironment();
            return c;
        }

        public static void Look(Camera c, Vector3 p, Vector3 t, float fov)
        {
            c.transform.position = p;
            c.transform.LookAt(t);
            c.fieldOfView = fov;
        }

        static GameObject wheels;
        public static GameObject Rig(string k, string rim, float rimR, float tw, bool kit, bool sport)
        {
            var g = YMesh.Build("car_" + k, Mats.Get);
            var meta = AssetDatabase.LoadAssetAtPath<MeshLibrary>($"Assets/_Game/Art/Generated/car_{k}.asset").meta;
            var md = JsonUtility.FromJson<Meta>(meta);
            foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
            {
                bool on = true;
                var n = t.name;
                if (n.StartsWith("kit_"))
                    on = kit;
                if (n == "steer_sport" || n == "seats_sport" || n == "cage" || n == "boost")
                    on = sport;
                if (n == "steer" || n == "seats")
                    on = !sport;
                if (n == "engine_na")
                    on = !kit;
                t.gameObject.SetActive(on);
            }

            var w = YMesh.Build("wheels", Mats.Get);
            w.SetActive(false);
            foreach (var z in new[]{md.axF, md.axR})
                foreach (var sd in new[]{1, -1})
                {
                    var h = new GameObject("w").transform;
                    h.SetParent(g.transform);
                    h.position = new Vector3(sd * md.track, md.tyreR, z);
                    h.rotation = Quaternion.Euler(0, sd > 0 ? 0 : 180, 0);
                    var r = Object.Instantiate(w.transform.Find(rim).gameObject, h, false).transform;
                    r.localScale = new Vector3(tw * .98f, rimR, rimR);
                    var ty = new GameObject("t");
                    ty.transform.SetParent(h, false);
                    ty.AddComponent<MeshFilter>().sharedMesh = TyreMesh.Get(rimR, md.tyreR, tw, tw * .98f);
                    ty.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get("tyre");
                    Object.Instantiate(w.transform.Find("disc").gameObject, h, false);
                    Object.Instantiate(w.transform.Find("caliper").gameObject, h, false);
                }

            return g;
        }

        [System.Serializable]
        public class Meta
        {
            public string title;
            public float axF, axR, tyreR, track, archR;
            public float[] eye;
        }

        public static string Car(string k, bool kit = false, string rim = "rim_sac", float rimR = .175f, float tw = .175f, string views = "frsc")
        {
            Mats.Clear();
            var c = Studio();
            var g = Rig(k, rim, rimR, tw, kit, kit);
            var tag = k + (kit ? "_kit" : "");
            if (views.Contains("f"))
            {
                Look(c, new Vector3(3.2f, 1.25f, 4.4f), new Vector3(0, .58f, .1f), 32);
                Shoot(c, tag + "_front");
            }

            if (views.Contains("r"))
            {
                Look(c, new Vector3(-3.4f, 1.5f, -4.4f), new Vector3(0, .58f, -.1f), 32);
                Shoot(c, tag + "_rear");
            }

            if (views.Contains("s"))
            {
                Look(c, new Vector3(7.5f, .9f, 0), new Vector3(0, .66f, 0), 34);
                Shoot(c, tag + "_side", 1600, 700);
            }

            if (views.Contains("c"))
            {
                var md = JsonUtility.FromJson<Meta>(AssetDatabase.LoadAssetAtPath<MeshLibrary>($"Assets/_Game/Art/Generated/car_{k}.asset").meta);
                var e = new Vector3(md.eye[0], md.eye[1], md.eye[2]);
                Look(c, e, e + new Vector3(.10f, -.16f, 1), 66);
                Shoot(c, tag + "_in");
                Look(c, new Vector3(1.5f, 1.25f, .9f), new Vector3(-.2f, .75f, -.1f), 50);
            }

            if (views.Contains("e"))
            {
                foreach (var n in new[]{"hood"})
                    g.transform.Find(n).localRotation = Quaternion.Euler(0, 0, 0);
                g.transform.Find("hood").localRotation = Quaternion.Euler(-55, 0, 0);
                Look(c, new Vector3(1.6f, 1.9f, 3.4f), new Vector3(0, .65f, 1.25f), 34);
                Shoot(c, tag + "_engine");
            }

            return "ok " + k;
        }
    }
}
