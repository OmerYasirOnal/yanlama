using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Yanlama
{
    /// Arabayı izleyen yansıma küresi ve iç dikiz aynasının görüntüsü.
    public class Yansima
    {
        /// Kürenin çizim sıklığı (kare) ve gördüğü uzaklık (metre); 0 sıklık küreyi durdurur
        public static int sik = 16;
        public static float uzak = 110;

        Camera mirror;
        RenderTexture mrt;
        HDAdditionalReflectionData probe;
        int probeF;

        /// Araba değişince: küre bir kez kurulur, ayna yeni arabanın camına takılır.
        public void Bind(Transform root, CarVisual vis)
        {
            if (!probe)
                MakeProbe(root);
            MakeMirror(root, vis);
        }

        /// Küreyi hemen yeniden çizdirir (garaj ile mahalle arasında geçişte).
        public void Restart() => probeF = 0;

        /// Her kare kameradan sonra çağrılır.
        public void Tick(CarVisual vis, bool inside)
        {
            var t = vis.transform;
            bool mir = inside && Game.I.data.mirror && Game.I.data.quality > 0 && Time.frameCount % 2 == 0;
            mirror.enabled = mir;
            if (mir)
                mirror.transform.SetPositionAndRotation(t.TransformPoint(new Vector3(0, vis.roof - .14f, -vis.length * .5f + .5f)), t.rotation * Quaternion.Euler(1.5f, 180, 0));

            if (probe)
            {
                probe.transform.SetPositionAndRotation(t.position + Vector3.up * .9f, t.rotation);
                if (sik > 0 && ++probeF % sik == 1)
                {
                    probe.settingsRaw.cameraSettings.frustum.farClipPlaneRaw = uzak;
                    probe.RequestRenderNextUpdate();
                }
            }
        }

        void MakeProbe(Transform root)
        {
            var g = new GameObject("yansima");
            g.transform.SetParent(root, false);
            var r = g.AddComponent<ReflectionProbe>();
            probe = g.AddComponent<HDAdditionalReflectionData>();
            r.mode = ReflectionProbeMode.Realtime;
            probe.mode = ProbeSettings.Mode.Realtime;
            probe.realtimeMode = ProbeSettings.RealtimeMode.OnDemand;
            probe.timeSlicing = true;
            probe.influenceVolume.shape = InfluenceShape.Box;
            probe.influenceVolume.boxSize = new Vector3(9, 5, 9);
            probe.influenceVolume.boxBlendDistancePositive = probe.influenceVolume.boxBlendDistanceNegative = Vector3.one * 1.4f;
            probe.settingsRaw.cameraSettings.culling.cullingMask = ~((1 << 9) | (1 << 5) | (1 << Render.Ince));
            probe.settingsRaw.cameraSettings.frustum.farClipPlaneRaw = uzak;
            probe.settingsRaw.cameraSettings.frustum.nearClipPlaneRaw = .3f;
            probe.settingsRaw.cameraSettings.customRenderingSettings = true;
            Off(ref probe.frameSettings, ref probe.frameSettingsOverrideMask, FrameSettingsField.ShadowMaps, FrameSettingsField.ContactShadows, FrameSettingsField.SSAO, FrameSettingsField.Volumetrics, FrameSettingsField.SSR, FrameSettingsField.TransparentObjects);
        }

        static void Off(ref FrameSettings f, ref FrameSettingsOverrideMask m, params FrameSettingsField[] a)
        {
            foreach (var q in a)
            {
                f.SetEnabled(q, false);
                m.mask[(uint)q] = true;
            }
        }

        void MakeMirror(Transform root, CarVisual vis)
        {
            var t = vis.P["interior/mirror_in"];
            if (!mirror)
            {
                var g = new GameObject("ayna");
                g.transform.SetParent(root, false);
                mirror = g.AddComponent<Camera>();
                var h = g.AddComponent<HDAdditionalCameraData>();
                mrt = new RenderTexture(640, 176, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                mirror.targetTexture = mrt;
                mirror.fieldOfView = 17;
                mirror.nearClipPlane = .3f;
                mirror.farClipPlane = 260;
                mirror.cullingMask = ~((1 << 9) | (1 << 5) | (1 << Render.Ince));
                mirror.enabled = false;
                h.customRenderingSettings = true;
                h.antialiasing = HDAdditionalCameraData.AntialiasingMode.FastApproximateAntialiasing;
                Off(ref h.renderingPathCustomFrameSettings, ref h.renderingPathCustomFrameSettingsOverrideMask, FrameSettingsField.ContactShadows, FrameSettingsField.SSAO, FrameSettingsField.Volumetrics, FrameSettingsField.SSR, FrameSettingsField.MotionBlur, FrameSettingsField.ShadowMaps, FrameSettingsField.Bloom);
            }

            var r = t.GetComponent<MeshRenderer>();
            var m = new Material(r.sharedMaterial);
            m.SetColor("_BaseColor", Color.black);
            m.SetFloat("_Smoothness", .6f);
            m.SetTexture("_EmissiveColorMap", mrt);
            m.SetColor("_EmissiveColor", Color.white * .9f);
            m.SetFloat("_EmissiveExposureWeight", 0);
            m.SetTextureScale("_EmissiveColorMap", new Vector2(-1, 1));
            m.SetTextureOffset("_EmissiveColorMap", new Vector2(1, 0));
            HDMaterial.ValidateMaterial(m);
            r.sharedMaterial = m;
        }
    }
}
