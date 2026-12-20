#if UNITY_EDITOR
// Whisker Slope - one-click project configuration (runs on editor load and in batchmode: -executeMethod WhiskerSlope.EditorTools.ProjectSetup.Configure)
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace WhiskerSlope.EditorTools
{
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/Game/Scenes/Main.unity";
        const string UrpDir = "Assets/Game/Settings";
        const string SessionKey = "WhiskerSlope.ProjectSetup.Done";

        [InitializeOnLoadMethod]
        static void OnLoad()
        {
            if (SessionState.GetBool(SessionKey, false)) return;
            SessionState.SetBool(SessionKey, true);
            EditorApplication.delayCall += () =>
            {
                try { Configure(); }
                catch (Exception e) { Debug.LogError("[WhiskerSlope] ProjectSetup failed: " + e); }
            };
        }

        [MenuItem("Whisker Slope/Apply project setup")]
        public static void Configure()
        {
            string bundleId = Environment.GetEnvironmentVariable("WS_BUNDLE_ID");
            if (string.IsNullOrEmpty(bundleId)) bundleId = "com.yourstudio.whiskerslope";   // TODO: set your real bundle id (or env WS_BUNDLE_ID)

            PlayerSettings.companyName = "Whisker Slope";
            PlayerSettings.productName = "Whisker Slope";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, bundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, bundleId);

            // orientation: portrait only
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // Android
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);

            // iOS
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetArchitecture(BuildTargetGroup.iOS, 1);   // 1 = ARM64
            PlayerSettings.iOS.targetOSVersionString = "14.0";
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.iOS, ManagedStrippingLevel.Medium);

            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, true);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.iOS, true);

            SetActiveInputHandlerBoth();
            EnsureScene();
            EnsureUrp();
            AssetDatabase.SaveAssets();
            Debug.Log("[WhiskerSlope] Project setup applied (bundle id: " + bundleId + ").");
        }

        static void SetActiveInputHandlerBoth()
        {
            try
            {
                var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
                if (assets == null || assets.Length == 0) return;
                var so = new SerializedObject(assets[0]);
                var prop = so.FindProperty("activeInputHandler");
                if (prop == null) { Debug.LogWarning("[WhiskerSlope] activeInputHandler property not found."); return; }
                if (prop.intValue != 2)
                {
                    prop.intValue = 2;   // 2 = Both
                    so.ApplyModifiedPropertiesWithoutUndo();
                    Debug.Log("[WhiskerSlope] Active Input Handling set to Both (restart the editor if prompted).");
                }
            }
            catch (Exception e) { Debug.LogWarning("[WhiskerSlope] Could not set activeInputHandler: " + e.Message); }
        }

        static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                EditorSceneManager.SaveScene(scene, ScenePath);
                EditorSceneManager.CloseScene(scene, true);
                AssetDatabase.Refresh();
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        // URP asset created through reflection so the script compiles even if the package is missing.
        // If anything fails the project simply stays on the built-in pipeline (placeholders fall back to Standard).
        static void EnsureUrp()
        {
            try
            {
                if (GraphicsSettings.defaultRenderPipeline != null) return;
                Type assetType = Type.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset, Unity.RenderPipelines.Universal.Runtime");
                Type dataType = Type.GetType("UnityEngine.Rendering.Universal.UniversalRendererData, Unity.RenderPipelines.Universal.Runtime");
                if (assetType == null || dataType == null) { Debug.LogWarning("[WhiskerSlope] URP package not found; using built-in pipeline."); return; }
                Directory.CreateDirectory(UrpDir);
                string rendererPath = UrpDir + "/WS_URP_Renderer.asset";
                string assetPath = UrpDir + "/WS_URP.asset";
                var existing = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(assetPath);
                if (existing == null)
                {
                    var renderer = ScriptableObject.CreateInstance(dataType);
                    AssetDatabase.CreateAsset(renderer, rendererPath);
                    System.Reflection.MethodInfo create = null;
                    foreach (var m in assetType.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
                        if (m.Name == "Create" && m.GetParameters().Length >= 1) { create = m; break; }
                    if (create == null) { Debug.LogWarning("[WhiskerSlope] URP Create method not found; using built-in pipeline."); return; }
                    existing = create.Invoke(null, create.GetParameters().Length == 1 ? new object[] { renderer } : new object[] { renderer, null }) as RenderPipelineAsset;
                    if (existing == null) return;
                    AssetDatabase.CreateAsset(existing, assetPath);
                }
                GraphicsSettings.defaultRenderPipeline = existing;
                QualitySettings.renderPipeline = existing;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[WhiskerSlope] URP setup skipped: " + e.Message);
            }
        }
    }
}
#endif
