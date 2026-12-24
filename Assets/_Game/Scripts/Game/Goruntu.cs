using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Yanlama
{
    /// Görüntü kalitesi düzeyleri.
    public static class Render
    {
        public static float percent = 75;

        /// Doğrama, çanak, saksı, demir: bina üçgenlerinin üçte ikisi. Bu katman yalnız yakında çizilir.
        public const int Ince = 10;
        public static readonly string[] Names = {"Akıcı", "Dengeli", "En iyi"};
        public static void Apply(int q)
        {
            percent = q switch
            {
                0 => 58,
                1 => 74,
                _ => 100
            };
            DynamicResolutionHandler.SetDynamicResScaler(() => percent, DynamicResScalePolicyType.ReturnsPercentage);
            // Dokuların yalnız ekranda gereken inceliği bellekte durur
            QualitySettings.streamingMipmapsMemoryBudget = q == 2 ? 600 : 180;
            QualitySettings.streamingMipmapsActive = true;
            QualitySettings.lodBias = q switch
            {
                0 => .9f,
                1 => 1.4f,
                _ => 2.2f
            };
            QualitySettings.meshLodThreshold = q switch
            {
                0 => 2.5f,
                1 => 1.4f,
                _ => .8f
            };
            var e = Env.I ? Env.I : Object.FindFirstObjectByType<Env>();
            if (!e)
                return;
            InceUzak(e, q switch
            {
                0 => 70,
                1 => 110,
                _ => 190
            });
            var p = e.volume.profile;
            if (p.TryGet(out ScreenSpaceReflection s))
            {
                s.enabled.Override(q > 0);
                s.quality.Override(q == 2 ? 2 : 1);
            }

            if (p.TryGet(out ScreenSpaceAmbientOcclusion a))
                a.quality.Override(q == 2 ? 2 : q == 1 ? 1 : 0);
            duzey = q;
            Sis(e);
            if (p.TryGet(out HDShadowSettings h))
                h.maxShadowDistance.Override(q switch
                {
                    0 => 90,
                    1 => 140,
                    _ => 200
                });
            if (p.TryGet(out ContactShadows c))
                c.enable.Override(q > 0);
            if (p.TryGet(out MotionBlur m))
                m.quality.Override(q == 2 ? 1 : 0);
        }

        static int duzey = 1;

        /// Hacimsel sis yaklaşık 1,3 ms tutar. Dengeli'de yalnız geceleri açık: orada lambaların ve farların ışığını gösterir,
        /// gündüz farkı seçilmiyor. Saat değişince Env de çağırır.
        public static void Sis(Env e)
        {
            if (Application.isPlaying && e.volume.profile.TryGet(out Fog f))
                f.enableVolumetricFog.Override(duzey == 2 || duzey == 1 && e.Night);
        }

        static void InceUzak(Env e, float d)
        {
            var k = new float[32];
            k[Ince] = d;
            if (Camera.main)
            {
                Camera.main.layerCullDistances = k;
                Camera.main.layerCullSpherical = true;
            }

            k = new float[32];
            k[Ince] = d * .4f;
            e.sun.layerShadowCullDistances = k;
        }

        /// Tek bir ayarı değiştirir. Yalnız deneme betiği kullanır: neyin kaç milisaniye tuttuğunu aynı koşuda
        /// aç, kapa, aç diye ölçmek için. "kalite" komutu buradakilerin çoğunu geri alır.
        public static void Ayar(string ad, float d)
        {
            var p = Env.I.volume.profile;
            bool on = d > 0;
            T V<T>() where T : VolumeComponent => p.TryGet(out T c) ? c : throw new System.Exception(typeof(T).Name + " yok");
            switch (ad)
            {
                case "akis": // doku akışı: d megabaytlık bütçe, 0 kapalı
                    QualitySettings.streamingMipmapsMemoryBudget = d;
                    QualitySettings.streamingMipmapsActive = on;
                    break;
                case "yuzde": percent = d; break;
                case "lod": QualitySettings.lodBias = d; break;
                case "ag": QualitySettings.meshLodThreshold = d; break;
                case "sis": V<Fog>().enableVolumetricFog.Override(on); break;
                case "ssr": V<ScreenSpaceReflection>().enabled.Override(on); break;
                case "ssrkalite": V<ScreenSpaceReflection>().quality.Override((int)d); break;
                case "ssao": V<ScreenSpaceAmbientOcclusion>().intensity.Override(d); break;
                case "ssaokalite": V<ScreenSpaceAmbientOcclusion>().quality.Override((int)d); break;
                case "temas": V<ContactShadows>().enable.Override(on); break;
                case "bulanik": V<MotionBlur>().active = on; break;
                case "isilti": V<Bloom>().active = on; break;
                case "golge": Env.I.sun.shadows = on ? LightShadows.Soft : LightShadows.None; break;
                case "golgeuzak": V<HDShadowSettings>().maxShadowDistance.Override(d); break;
                case "kademe": V<HDShadowSettings>().cascadeShadowSplitCount.Override((int)d); break;
                case "kure": Yansima.sik = (int)d; break;
                case "kureuzak": Yansima.uzak = d; break;
                case "ayna": Game.I.data.mirror = on; break;
                case "lamba":
                    foreach (var l in Env.I.lamps)
                        l.gameObject.SetActive(on);
                    break;
                case "projektor": // yanlama alanının projektörleri: 0 kapalı, 1 gölgesiz, 2 gölgeli
                    int sira = 0;
                    foreach (var l in Env.I.lamps)
                        if (l.name == "projektor")
                        {
                            l.gameObject.SetActive(on);
                            l.shadows = d > 1 && sira++ % 2 == 0 ? LightShadows.Soft : LightShadows.None;
                        }

                    break;
                case "park": // sokakta park etmiş arabalar
                    foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
                        if (t.name == "ParkEtmis" && t.gameObject.scene.IsValid())
                            t.gameObject.SetActive(on);
                    break;
                case "araba": Goster(Game.I.vis.gameObject, on); break;
                case "arabagolge": Golge(Game.I.vis.gameObject, on); break;
                case "ince": InceUzak(Env.I, d); break;
                case "bina": Goster(Parca("city_bld"), on); break;
                case "binagolge": Golge(Parca("city_bld"), on); break;
                case "esya": Goster(Parca("Esya"), on); break;
                case "esyagolge": Golge(Parca("Esya"), on); break;
                case "bellek": Bellek(); break;
                default: throw new System.Exception("bilinmeyen ayar " + ad);
            }
        }

        /// Ekran kartındaki doku, hedef ve ağları büyükten küçüğe oyun.log dosyasına yazar
        static void Bellek()
        {
            var l = new System.Collections.Generic.List<(string tur, long b, string ad)>();
            foreach (var t in Resources.FindObjectsOfTypeAll<Texture>())
            {
                long k = GraphicsFormatUtility.ComputeMipChainSize(t.width, t.height, t.graphicsFormat, Mathf.Max(1, t.mipmapCount));
                k *= t.dimension == TextureDimension.Cube ? 6 : 1;
                if (t is RenderTexture r)
                {
                    k *= Mathf.Max(1, r.volumeDepth) * Mathf.Max(1, r.antiAliasing);
                    if (r.depthStencilFormat != GraphicsFormat.None)
                        k += (long)r.width * r.height * Mathf.Max(1, r.volumeDepth) * (r.depth > 16 ? 4 : 2);
                    if (!r.IsCreated())
                        continue;
                }

                l.Add((t is RenderTexture ? "hedef" : "doku", k, $"{t.name} {t.width}x{t.height} {t.graphicsFormat} {t.dimension}{(t.isReadable ? " okunur" : "")}"));
            }

            foreach (var m in Resources.FindObjectsOfTypeAll<Mesh>())
            {
                long k = 0;
                for (int i = 0; i < m.vertexBufferCount; i++)
                    k += (long)m.vertexCount * m.GetVertexBufferStride(i);
                for (int i = 0; i < m.subMeshCount; i++)
                    k += (long)m.GetIndexCount(i) * (m.indexFormat == IndexFormat.UInt32 ? 4 : 2);
                l.Add(("ag", k * (m.isReadable ? 2 : 1), m.name + (m.isReadable ? " okunur (iki kopya)" : "")));
            }

            foreach (var g in System.Linq.Enumerable.GroupBy(l, q => q.tur))
            {
                var top = System.Linq.Enumerable.OrderByDescending(g, q => q.b);
                Debug.Log($"BELLEK {g.Key}: {System.Linq.Enumerable.Count(g)} tane, {System.Linq.Enumerable.Sum(g, q => q.b) >> 20} MB\n" + string.Join("\n", System.Linq.Enumerable.Select(System.Linq.Enumerable.Take(top, 30), q => $"  {q.b >> 20} MB {q.ad}")));
            }

            Debug.Log($"BELLEK ayrılan {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20} MB, tutulan {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() >> 20} MB, C# {UnityEngine.Profiling.Profiler.GetMonoHeapSizeLong() >> 20} MB");
        }

        static GameObject Parca(string ad) => Env.I.city.transform.Find(ad).gameObject;

        static void Goster(GameObject g, bool on)
        {
            foreach (var r in g.GetComponentsInChildren<Renderer>())
                r.forceRenderingOff = !on;
        }

        static void Golge(GameObject g, bool on)
        {
            foreach (var r in g.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = on ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }
    }
}
