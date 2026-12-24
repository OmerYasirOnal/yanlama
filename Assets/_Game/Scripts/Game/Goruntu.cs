using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Yanlama
{
    /// Görüntü kalitesi düzeyleri.
    public static class Render
    {
        public static float percent = 75;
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
            var p = e.volume.profile;
            if (p.TryGet(out ScreenSpaceReflection s))
            {
                s.enabled.Override(q > 0);
                s.quality.Override(q == 2 ? 2 : 1);
            }

            if (p.TryGet(out ScreenSpaceAmbientOcclusion a))
                a.quality.Override(q == 2 ? 2 : q == 1 ? 1 : 0);
            if (p.TryGet(out Fog f))
                f.enableVolumetricFog.Override(q > 0);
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
    }
}
