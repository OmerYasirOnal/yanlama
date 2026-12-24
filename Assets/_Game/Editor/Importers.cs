using UnityEditor;
using UnityEngine;

namespace Yanlama.EditorTools
{
    public class TexImport : AssetPostprocessor
    {
        public override uint GetVersion() => 3;
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/_Game/Art/Models"))
                return;
            var m = (ModelImporter)assetImporter;
            m.generateMeshLods = true;
            m.importAnimation = false;
            m.importCameras = false;
            m.importLights = false;
        }

        void OnPreprocessTexture()
        {
            var t = (TextureImporter)assetImporter;
            if (!assetPath.StartsWith("Assets/_Game/Art"))
                return;
            var n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            if (assetPath.Contains("/Sky/"))
            {
                t.textureShape = TextureImporterShape.TextureCube;
                t.generateCubemap = TextureImporterGenerateCubemap.Cylindrical;
                // garaj gökyüzü şehirde de bellekte durur, orada yalnız yansıma verir
                t.maxTextureSize = n.StartsWith("autoshop") ? 2048 : 4096;
                t.mipmapEnabled = true;
                t.sRGBTexture = false;
                t.textureCompression = TextureImporterCompression.CompressedHQ;
                return;
            }

            t.anisoLevel = 8;
            t.mipmapEnabled = true;
            t.streamingMipmaps = true;
            t.maxTextureSize = 2048;
            if (n.EndsWith("_n") || n.Contains("_nor_gl"))
                t.textureType = TextureImporterType.NormalMap;
            else if (n.EndsWith("_m") || n.Contains("_arm"))
                t.sRGBTexture = false;
            else if (assetPath.Contains("/UI/"))
            {
                t.textureType = TextureImporterType.Sprite;
                t.alphaIsTransparency = true;
            }
            else if (assetPath.EndsWith(".png"))
                t.alphaIsTransparency = true;
        }
    }
}
