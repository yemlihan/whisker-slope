#if UNITY_EDITOR && UNITY_IOS
// Whisker Slope - makes the generated Xcode project archive-ready:
// links UserNotifications (needed by com.unity.mobile.notifications) and skips the export-compliance prompt.
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace WhiskerSlope.EditorTools
{
    public static class IosPostBuild
    {
        [PostProcessBuild(900)]
        public static void OnPostProcess(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;

            string projPath = PBXProject.GetPBXProjectPath(path);
            var proj = new PBXProject();
            proj.ReadFromFile(projPath);
            string fw = proj.GetUnityFrameworkTargetGuid();
            string main = proj.GetUnityMainTargetGuid();
            foreach (string t in new[] { fw, main })
            {
                proj.AddFrameworkToProject(t, "UserNotifications.framework", false);
                proj.AddFrameworkToProject(t, "StoreKit.framework", false);
            }
            proj.WriteToFile(projPath);

            string plistPath = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            plist.WriteToFile(plistPath);
        }
    }
}
#endif
