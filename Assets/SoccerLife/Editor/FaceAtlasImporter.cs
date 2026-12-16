using UnityEditor;

namespace SoccerLife.Characters.EditorTools
{
    /// <summary>顔パーツのアトラス（Characters/Face/ の PNG）を、透過・端で繰り返さない設定で取り込む。</summary>
    public class FaceAtlasImporter : AssetPostprocessor
    {
        const string Folder = "Assets/SoccerLife/Characters/Face/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 1024;
        }
    }
}
