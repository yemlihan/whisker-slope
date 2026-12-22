#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace WhiskerSlope.EditorTools
{
    /// Imports Assets/Game/Resources/UI/*.png as sprites; buttons and panels get 9-slice borders.
    public class UISpriteImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Game/Resources/UI/")) return;
            string n = Path.GetFileNameWithoutExtension(assetPath);
            bool btn = n.StartsWith("btn_"), panel = n.StartsWith("panel_");
            if (!(btn || panel || n.StartsWith("round_") || n.StartsWith("icon_") || n.StartsWith("hint_") || n.StartsWith("bar_") || n.StartsWith("counter_") || n.StartsWith("splash_"))) return;

            TextureImporter ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100f;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.filterMode = FilterMode.Bilinear;
            ti.maxTextureSize = 1024;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            if (btn) ti.spriteBorder = new Vector4(54, 34, 54, 34);      // left, bottom, right, top
            else if (panel) ti.spriteBorder = new Vector4(70, 70, 70, 70);
            else ti.spriteBorder = Vector4.zero;
        }
    }
}
#endif
