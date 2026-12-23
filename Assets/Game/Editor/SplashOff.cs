using UnityEditor;

namespace WhiskerSlope.EditorTools
{
    /// Turns off the Unity splash screen (allowed in Unity 6 for all plans).
    [InitializeOnLoad]
    public static class SplashOff
    {
        static SplashOff()
        {
            if (PlayerSettings.SplashScreen.show)
            {
                PlayerSettings.SplashScreen.show = false;
                PlayerSettings.SplashScreen.showUnityLogo = false;
                AssetDatabase.SaveAssets();
            }
        }
    }
}
