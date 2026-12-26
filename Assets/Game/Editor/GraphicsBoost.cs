#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace WhiskerSlope.EditorTools
{
    /// Turns on post-processing in the URP renderer, 4x MSAA and soft shadows (once).
    [InitializeOnLoad]
    public static class GraphicsBoost
    {
        const string Pipe = "Assets/Game/Settings/WS_URP.asset";
        const string Rend = "Assets/Game/Settings/WS_URP_Renderer.asset";
        const string PostData = "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";

        static GraphicsBoost()
        {
            EditorApplication.delayCall += Apply;
        }

        static void Apply()
        {
            bool dirty = false;
            Object r = AssetDatabase.LoadMainAssetAtPath(Rend);
            Object pd = AssetDatabase.LoadMainAssetAtPath(PostData);
            if (r != null && pd != null)
            {
                var so = new SerializedObject(r);
                var p = so.FindProperty("postProcessData");
                if (p != null && p.objectReferenceValue == null) { p.objectReferenceValue = pd; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(r); dirty = true; }
            }
            Object a = AssetDatabase.LoadMainAssetAtPath(Pipe);
            if (a != null)
            {
                var so = new SerializedObject(a);
                var m = so.FindProperty("m_MSAA");
                if (m != null && m.intValue < 4) { m.intValue = 4; dirty = true; }
                var s = so.FindProperty("m_SoftShadowsSupported");
                if (s != null && !s.boolValue) { s.boolValue = true; dirty = true; }
                so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(a);
            }
            if (dirty) AssetDatabase.SaveAssets();
        }
    }
}
#endif
