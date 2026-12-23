#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;

namespace WhiskerSlope.EditorTools
{
    /// Adds the WS_UNITY_IAP scripting define (real store code) for iOS and Android once the package is installed.
    [InitializeOnLoad]
    public static class IapDefine
    {
        static IapDefine()
        {
            Add(NamedBuildTarget.iOS);
            Add(NamedBuildTarget.Android);
        }

        static void Add(NamedBuildTarget t)
        {
            string d = PlayerSettings.GetScriptingDefineSymbols(t);
            if (d.Contains("WS_UNITY_IAP")) return;
            PlayerSettings.SetScriptingDefineSymbols(t, string.IsNullOrEmpty(d) ? "WS_UNITY_IAP" : d + ";WS_UNITY_IAP");
        }
    }
}
#endif
