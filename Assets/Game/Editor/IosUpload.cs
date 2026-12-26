#if UNITY_EDITOR
// Whisker Slope - "archive + upload to TestFlight" with Xcode's command line tools (user-approved, for this purpose only).
// Needs: Builds/iOS (menu "Build iOS (Xcode project)"), Xcode signed in with the Apple ID, Library/WS_TEAM.txt (team id).
// Progress/log: Library/ws_ios_upload.log (last line says DONE or FAILED).
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace WhiskerSlope.EditorTools
{
    public static class IosUpload
    {
        [MenuItem("Whisker Slope/Archive and upload to TestFlight")]
        public static void Run()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string team = File.ReadAllText(Path.Combine(root, "Library", "WS_TEAM.txt")).Trim();
            string proj = Path.Combine(root, "Builds", "iOS", "Unity-iPhone.xcworkspace");
            string arch = Path.Combine(root, "Builds", "WS.xcarchive");
            string exp = Path.Combine(root, "Builds", "export");
            string plist = Path.Combine(root, "Builds", "ExportOptions.plist");
            string log = Path.Combine(root, "Library", "ws_ios_upload.log");

            File.WriteAllText(plist,
"<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n<plist version=\"1.0\"><dict>" +
"<key>method</key><string>app-store-connect</string><key>destination</key><string>upload</string>" +
"<key>teamID</key><string>" + team + "</string><key>signingStyle</key><string>automatic</string>" +
"<key>uploadSymbols</key><true/><key>manageAppVersionAndBuildNumber</key><false/></dict></plist>");

            string cmd =
                "rm -rf '" + arch + "' '" + exp + "'; " +
                "echo START > '" + log + "'; " +
                "/usr/bin/xcodebuild archive -workspace '" + proj + "' -scheme Unity-iPhone -configuration Release IPHONEOS_DEPLOYMENT_TARGET=16.0 " +
                "-destination 'generic/platform=iOS' -archivePath '" + arch + "' -allowProvisioningUpdates " +
                "DEVELOPMENT_TEAM=" + team + " CODE_SIGN_STYLE=Automatic >> '" + log + "' 2>&1 && " +
                "echo ARCHIVE_OK >> '" + log + "' && " +
                "/usr/bin/xcodebuild -exportArchive -archivePath '" + arch + "' -exportOptionsPlist '" + plist + "' " +
                "-exportPath '" + exp + "' -allowProvisioningUpdates >> '" + log + "' 2>&1 && echo DONE >> '" + log + "' || echo FAILED >> '" + log + "'";

            var psi = new ProcessStartInfo("/bin/bash", "-c \"" + cmd.Replace("\"", "\\\"") + "\"")
            { UseShellExecute = false, CreateNoWindow = true };
            Process.Start(psi);
            UnityEngine.Debug.Log("[WhiskerSlope] Archive+upload started. Log: " + log);
        }
    }
}
#endif
