using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UIElements;

namespace Yanlama.EditorTools
{
    /// Mahalle sahnesine garajı (GarageScene), oyunu, kamerayı ve arayüzü ekler; HDRP ayarları ve derleme.
    public static class GameScene
    {
        public static string Assemble()
        {
            Mats.Clear();
            var sc = EditorSceneManager.OpenScene(CityScene.Path_);
            foreach (var r in sc.GetRootGameObjects())
                if (r.name is not ("Ortam" or "Mahalle"))
                    Object.DestroyImmediate(r);
            var env = Object.FindFirstObjectByType<Env>();
            var old = env.transform.Find("GarajHacim");
            if (old)
                Object.DestroyImmediate(old.gameObject);
            var gar = GarageScene.Build(env);
            var cg = new GameObject("Kamera")
            {tag = "MainCamera"};
            var cam = cg.AddComponent<Camera>();
            cam.farClipPlane = 900;
            cam.allowDynamicResolution = true;
            cg.AddComponent<AudioListener>();
            var h = cg.AddComponent<HDAdditionalCameraData>();
            h.allowDynamicResolution = true;
            h.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            h.TAAQuality = HDAdditionalCameraData.TAAQualityLevel.High;
            h.taaSharpenStrength = .45f;
            h.dithering = true;
            const string tss = "Assets/_Game/Resources/UI/tema.tss";
            if (!File.Exists(tss))
            {
                File.WriteAllText(tss, "@import url(\"unity-theme://default\");\n");
                AssetDatabase.ImportAsset(tss);
            }

            const string psp = "Assets/_Game/Resources/UI/panel.asset";
            var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(psp);
            if (!ps)
            {
                ps = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(ps, psp);
            }

            ps.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(tss);
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = .6f;
            EditorUtility.SetDirty(ps);
            var go = new GameObject("Oyun");
            var game = go.AddComponent<Game>();
            var cams = go.AddComponent<Cams>();
            cams.cam = cam;
            var ug = new GameObject("Arayuz");
            var ud = ug.AddComponent<UIDocument>();
            ud.panelSettings = ps;
            var hud = ug.AddComponent<Hud>();
            go.AddComponent<AutoTest>();
            game.env = env;
            game.cams = cams;
            game.ui = hud;
            game.garage = gar;
            game.garageSpot = gar.transform.Find("yer");
            cams.garageSpot = game.garageSpot;
            game.spawn = env.transform.Find("Baslangic");
            game.lot = env.transform.Find("Pist");
            EditorSceneManager.MarkSceneDirty(sc);
            EditorSceneManager.SaveScene(sc);
            EditorBuildSettings.scenes = new[]{new EditorBuildSettingsScene(CityScene.Path_, true)};
            AssetDatabase.SaveAssets();
            return "sahne hazır";
        }

        public static string Setup()
        {
            var o = "";
            foreach (var n in new[]{"Performant", "Balanced", "High Fidelity"})
            {
                var a = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>($"Assets/Settings/HDRP {n}.asset");
                var s = new SerializedObject(a);
                bool hi = n == "High Fidelity", lo = n == "Performant";
                void B(string p, object v)
                {
                    var q = s.FindProperty("m_RenderPipelineSettings." + p);
                    if (q == null)
                    {
                        o += p + " yok; ";
                        return;
                    }

                    if (q.propertyType == SerializedPropertyType.Boolean)
                        q.boolValue = (bool)v;
                    else if (q.propertyType == SerializedPropertyType.Float)
                        q.floatValue = System.Convert.ToSingle(v);
                    else
                        q.intValue = System.Convert.ToInt32(v);
                }

                B("supportSSR", !lo);
                B("supportSSGI", false);
                B("supportVolumetrics", !lo);
                B("supportDecals", false);
                B("supportDistortion", false);
                B("supportCustomPass", false);
                B("supportDataDrivenLensFlare", false);
                B("supportScreenSpaceLensFlare", false);
                B("supportSSAO", true);
                B("dynamicResolutionSettings.enabled", true);
                B("dynamicResolutionSettings.minPercentage", 50f);
                B("dynamicResolutionSettings.maxPercentage", 100f);
                B("dynamicResolutionSettings.dynResType", 1);
                B("dynamicResolutionSettings.upsampleFilter", 5);
                B("dynamicResolutionSettings.useMipBias", true);
                B("hdShadowInitParams.maxDirectionalShadowMapResolution", hi ? 4096 : 2048);
                B("lightLoopSettings.maxPunctualLightsOnScreen", 256);
                s.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(a);
            }

            PlayerSettings.companyName = "Yanlama";
            PlayerSettings.productName = "Yanlama";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.yanlama.oyun");
            PlayerSettings.bundleVersion = "0.1";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.macRetinaSupport = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.gcIncremental = true;
            PlayerSettings.enableFrameTimingStats = true;
            Simge("Assets/_Game/Simge/simge.png");
            Time.fixedDeltaTime = .005f;
            Time.maximumDeltaTime = .05f;
            AssetDatabase.SaveAssets();
            return "ayar tamam " + o;
        }

        /// Uygulama simgesi: 1024'lük tek resim, küçük boyları Unity çıkarır.
        static void Simge(string yol)
        {
            var im = (TextureImporter)AssetImporter.GetAtPath(yol);
            if (im.textureCompression != TextureImporterCompression.Uncompressed)
            {
                im.textureCompression = TextureImporterCompression.Uncompressed;
                im.alphaIsTransparency = true;
                im.mipmapEnabled = false;
                im.SaveAndReimport();
            }

            var h = UnityEditor.Build.NamedBuildTarget.Standalone;
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
            PlayerSettings.SetIcons(h, PlayerSettings.GetIconSizes(h, IconKind.Any).Select(_ => t).ToArray(), IconKind.Any);
        }

        public static string Player()
        {
            Directory.CreateDirectory("Builds");
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes = new[]{CityScene.Path_}, locationPathName = "Builds/Yanlama.app", target = BuildTarget.StandaloneOSX, options = BuildOptions.CompressWithLz4});
            var s = r.summary;
            return $"{s.result} {s.totalTime.TotalSeconds:F0}s {s.totalSize / 1048576}MB hata {s.totalErrors} " + string.Join(" | ", r.steps.SelectMany(q => q.messages).Where(m => m.type == LogType.Error).Select(m => m.content).Distinct().Take(6));
        }
    }
}
