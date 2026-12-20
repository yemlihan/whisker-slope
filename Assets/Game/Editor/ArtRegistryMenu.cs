#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using WhiskerSlope.Gameplay;

namespace WhiskerSlope.EditorTools
{
    public static class ArtRegistryMenu
    {
        [MenuItem("Whisker Slope/Create ArtRegistry")]
        public static void Create()
        {
            string dir = "Assets/Game/Resources";
            Directory.CreateDirectory(Application.dataPath + "/Game/Resources");
            AssetDatabase.Refresh();
            string path = dir + "/ArtRegistry.asset";

            ArtRegistry reg = AssetDatabase.LoadAssetAtPath<ArtRegistry>(path);
            if (reg != null)
            {
                FillSlots(reg);
                EditorUtility.SetDirty(reg);
                AssetDatabase.SaveAssets();
                Selection.activeObject = reg;
                EditorGUIUtility.PingObject(reg);
                return;
            }

            reg = ScriptableObject.CreateInstance<ArtRegistry>();
            FillSlots(reg);

            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            if (sh != null)
            {
                Material mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, dir + "/WS_BaseMaterial.mat");
                reg.baseMaterial = mat;
            }

            AssetDatabase.CreateAsset(reg, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = reg;
            EditorGUIUtility.PingObject(reg);
        }

        static void FillSlots(ArtRegistry reg)
        {
            AddMissing(reg.trays, ArtKind.TrayIds);
            AddMissing(reg.costumes, ArtKind.CostumeIds);
            AddMissing(reg.props, ArtKind.AllProps);
        }

        static void AddMissing(System.Collections.Generic.List<ArtSlot> list, string[] ids)
        {
            for (int i = 0; i < ids.Length; i++)
            {
                bool found = false;
                for (int j = 0; j < list.Count; j++)
                {
                    if (list[j] != null && list[j].id == ids[i]) { found = true; break; }
                }
                if (!found)
                {
                    ArtSlot s = new ArtSlot();
                    s.id = ids[i];
                    list.Add(s);
                }
            }
        }
    }
}
#endif
