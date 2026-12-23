#if UNITY_EDITOR
// Whisker Slope - CI build entry points.
// Unity args: -customBuildPath <path> (or -outputPath), -buildNumber <n> (or env BUILD_NUMBER), -appVersion <x.y.z> (or env APP_VERSION)
// Android signing (optional): -androidKeystoreName -androidKeystorePass -androidKeyaliasName -androidKeyaliasPass (as passed by game-ci)
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WhiskerSlope.EditorTools
{
    public static class BuildScript
    {
        static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], "-" + name, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return null;
        }

        static int BuildNumber()
        {
            string s = Arg("buildNumber");
            if (string.IsNullOrEmpty(s)) s = Environment.GetEnvironmentVariable("BUILD_NUMBER");
            int n;
            return int.TryParse(s, out n) && n > 0 ? n : 1;
        }

        static void ApplyVersion()
        {
            string v = Arg("appVersion");
            if (string.IsNullOrEmpty(v)) v = Environment.GetEnvironmentVariable("APP_VERSION");
            if (!string.IsNullOrEmpty(v)) PlayerSettings.bundleVersion = v;
            else if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "0.1.0") PlayerSettings.bundleVersion = "1.0.0";
        }

        static string[] Scenes()
        {
            var list = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (list.Length == 0) list = new[] { ProjectSetup.ScenePath };
            return list;
        }

        static string OutputPath(string fallback)
        {
            string p = Arg("customBuildPath");
            if (string.IsNullOrEmpty(p)) p = Arg("outputPath");
            if (string.IsNullOrEmpty(p)) p = fallback;
            return p;
        }

        static void Run(BuildPlayerOptions opts)
        {
            if (!Application.isBatchMode && UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().isDirty)
                UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.DefaultGameObjects, UnityEditor.SceneManagement.NewSceneMode.Single);   // drop unsaved play-mode leftovers so no save prompt blocks unattended builds
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary sum = report.summary;
            Debug.Log("[WhiskerSlope] Build result: " + sum.result + ", size " + sum.totalSize + " bytes, errors " + sum.totalErrors);
            if (sum.result != BuildResult.Succeeded)
            {
                if (Application.isBatchMode) EditorApplication.Exit(1);
                throw new Exception("Build failed: " + sum.result);
            }
        }

        public static void BuildAndroidAab()
        {
            ProjectSetup.Configure();
            ApplyVersion();
            int n = BuildNumber();
            PlayerSettings.Android.bundleVersionCode = n;
            EditorUserBuildSettings.buildAppBundle = true;

            string ks = Arg("androidKeystoreName");
            if (!string.IsNullOrEmpty(ks))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ks;
                PlayerSettings.Android.keystorePass = Arg("androidKeystorePass") ?? "";
                PlayerSettings.Android.keyaliasName = Arg("androidKeyaliasName") ?? "";
                PlayerSettings.Android.keyaliasPass = Arg("androidKeyaliasPass") ?? "";
            }

            string output = OutputPath("Builds/Android/WhiskerSlope.aab");
            if (!output.EndsWith(".aab", StringComparison.OrdinalIgnoreCase)) output = Path.Combine(output, "WhiskerSlope.aab");
            Directory.CreateDirectory(Path.GetDirectoryName(output));

            Run(new BuildPlayerOptions
            {
                scenes = Scenes(),
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            });
        }

        [MenuItem("Whisker Slope/Build iOS (Xcode project)")]
        public static void BuildIOSFromMenu()
        {
            string teamFile = Path.Combine("Library", "WS_TEAM.txt");
            if (File.Exists(teamFile)) PlayerSettings.iOS.appleDeveloperTeamID = File.ReadAllText(teamFile).Trim();
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            int n = EditorPrefs.GetInt("WS_iosBuild", 0) + 1;
            EditorPrefs.SetInt("WS_iosBuild", n);
            Environment.SetEnvironmentVariable("BUILD_NUMBER", n.ToString());
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS);
            BuildIOSXcodeProject();
            Debug.Log("[WhiskerSlope] iOS Xcode project ready: " + Path.GetFullPath("Builds/iOS") + " build " + n);
        }

        public static void BuildIOSXcodeProject()
        {
            ProjectSetup.Configure();
            ApplyVersion();
            PlayerSettings.iOS.buildNumber = BuildNumber().ToString();
            string team = Environment.GetEnvironmentVariable("APPLE_TEAM_ID");
            if (!string.IsNullOrEmpty(team)) PlayerSettings.iOS.appleDeveloperTeamID = team;

            string output = OutputPath("Builds/iOS");
            Directory.CreateDirectory(output);

            Run(new BuildPlayerOptions
            {
                scenes = Scenes(),
                locationPathName = output,
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
                options = BuildOptions.None
            });
        }
    }
}
#endif
