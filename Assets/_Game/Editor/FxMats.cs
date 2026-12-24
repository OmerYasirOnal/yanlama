using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Yanlama.EditorTools
{
    public static class FxMats
    {
        static Material Mk(string n, string shader, string tex, Color em, int blend)
        {
            const string D = "Assets/_Game/Resources/Fx/";
            Directory.CreateDirectory(D);
            var sh = AssetDatabase.LoadAssetAtPath<Shader>($"Assets/_Game/Art/Shaders/{shader}.shadergraph");
            var p = D + n + ".mat";
            AssetDatabase.DeleteAsset(p);
            var m = new Material(sh);
            m.SetTexture("Texture2D_23DD87FD", Mats.T(tex));
            if (m.HasProperty("_EmissionColor"))
                m.SetColor("_EmissionColor", em);
            if (m.HasProperty("Vector2_3782A8B8"))
                m.SetVector("Vector2_3782A8B8", new Vector4(0, .55f, 0, 0));
            m.SetFloat("_SurfaceType", 1);
            m.SetFloat("_BlendMode", blend);
            m.SetFloat("_DoubleSidedEnable", 1);
            HDMaterial.ValidateMaterial(m);
            AssetDatabase.CreateAsset(m, p);
            return m;
        }

        public static string Build()
        {
            Mk("duman", "ParticleLitSoft", "duman_d", Color.black, 0);
            Mk("iz", "ParticleLit", "iz_d", Color.black, 0);
            Mk("siyrik", "ParticleLit", "siyrik_d", Color.black, 0);
            Mk("kivilcim", "ParticleUnlit", "parilti_d", new Color(1, .55f, .18f) * 60000, 1);
            Mk("alev", "ParticleUnlit", "duman_d", new Color(1, .42f, .12f) * 30000, 1);
            AssetDatabase.SaveAssets();
            return "efekt malzemeleri";
        }
    }
}
