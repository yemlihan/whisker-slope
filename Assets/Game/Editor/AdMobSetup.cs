#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;

namespace WhiskerSlope.EditorTools
{
    /// Adds WS_ADMOB once the Google Mobile Ads plugin folder exists, and fills in the iOS AdMob app id.
    [InitializeOnLoad]
    public static class AdMobSetup
    {
        public const string IosAppId = "ca-app-pub-2261802186277625~6799355671";

        static AdMobSetup()
        {
            if (!Directory.Exists("Assets/GoogleMobileAds")) return;
            Add(NamedBuildTarget.iOS);
#if WS_ADMOB
            var s = GoogleMobileAds.Editor.GoogleMobileAdsSettings.LoadInstance();
            if (s.GoogleMobileAdsIOSAppId != IosAppId)
            {
                s.GoogleMobileAdsIOSAppId = IosAppId;
                EditorUtility.SetDirty(s);
                AssetDatabase.SaveAssets();
            }
#endif
        }

        static void Add(NamedBuildTarget t)
        {
            string d = PlayerSettings.GetScriptingDefineSymbols(t);
            if (d.Contains("WS_ADMOB")) return;
            PlayerSettings.SetScriptingDefineSymbols(t, string.IsNullOrEmpty(d) ? "WS_ADMOB" : d + ";WS_ADMOB");
        }
    }
}
#endif
