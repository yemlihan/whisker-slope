#if UNITY_EDITOR
// Whisker Slope - assigns Assets/Game/Icons/AppIcon.png to every iOS / Android icon slot before a build.
using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace WhiskerSlope.EditorTools
{
    [InitializeOnLoad]
    public static class AppIconSetup
    {
        const string IconPath = "Assets/Game/Icons/AppIcon.png";

        static AppIconSetup() { EditorApplication.delayCall += Apply; }

        [MenuItem("Whisker Slope/Apply app icon")]
        public static void Apply()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (tex == null) return;
            var imp = AssetImporter.GetAtPath(IconPath) as TextureImporter;
            if (imp != null && (!imp.isReadable || imp.textureCompression != TextureImporterCompression.Uncompressed || imp.npotScale != TextureImporterNPOTScale.None || imp.alphaSource != TextureImporterAlphaSource.None))
            {
                imp.isReadable = true;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.alphaSource = TextureImporterAlphaSource.None;
                imp.alphaIsTransparency = false;
                imp.maxTextureSize = 1024;
                imp.SaveAndReimport();
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            }
            foreach (var group in new[] { NamedBuildTarget.iOS, NamedBuildTarget.Android })
            {
                foreach (IconKind kind in Enum.GetValues(typeof(IconKind)))
                {
                    try
                    {
                        int n = PlayerSettings.GetIcons(group, kind).Length;
                        if (n == 0) continue;
                        var arr = new Texture2D[n];
                        for (int i = 0; i < n; i++) arr[i] = tex;
                        PlayerSettings.SetIcons(group, arr, kind);
                    }
                    catch (Exception) { }
                }
            }
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
