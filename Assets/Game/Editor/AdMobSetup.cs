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
            SetAppId();
#endif
        }

#if WS_ADMOB
        static void SetAppId()
        {
            System.Type t = null;
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                t = asm.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings");
                if (t != null) break;
            }
            if (t == null) return;
            var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            var inst = t.GetMethod("LoadInstance", flags).Invoke(null, null) as UnityEngine.Object;
            if (inst == null) return;
            var so = new SerializedObject(inst);
            var it = so.GetIterator();
            bool changed = false;
            while (it.Next(true))
            {
                if (it.propertyType == SerializedPropertyType.String && it.name.ToLower().Contains("ios") && it.name.ToLower().Contains("appid") && it.stringValue != IosAppId)
                { it.stringValue = IosAppId; changed = true; }
            }
            if (changed) { so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(inst); AssetDatabase.SaveAssets(); }
        }
#endif

        static void Add(NamedBuildTarget t)
        {
            string d = PlayerSettings.GetScriptingDefineSymbols(t);
            if (d.Contains("WS_ADMOB")) return;
            PlayerSettings.SetScriptingDefineSymbols(t, string.IsNullOrEmpty(d) ? "WS_ADMOB" : d + ";WS_ADMOB");
        }
    }
}
#endif
