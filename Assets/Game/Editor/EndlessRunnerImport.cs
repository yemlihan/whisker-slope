#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using WhiskerSlope.Gameplay;

namespace WhiskerSlope.EditorTools
{
    /// Builds fitted prefabs from the Endless Runner sample art (Assets/ThirdParty/EndlessRunnerArt, git-ignored)
    /// and drops them into the ArtRegistry. Menu: Whisker Slope/Use Endless Runner art.
    public static class EndlessRunnerImport
    {
        const string Root = "Assets/ThirdParty/EndlessRunnerArt/Models/";
        const string Out = "Assets/Game/Resources/Art/";

        // kind, model path, target height (0 = fit to hitbox)
        static readonly object[][] Map =
        {
            new object[] { ArtKind.Car, "Daytime/Car01.fbx", 0f },
            new object[] { ArtKind.Box, "Daytime/DumpsterGreen.fbx", 0f },
            new object[] { ArtKind.Bin, "Daytime/Bin01.fbx", 0f },
            new object[] { ArtKind.Barrier, "Daytime/RoadWorksBarrier01.fbx", 0f },
            new object[] { ArtKind.Wall, "Daytime/BrickWall.fbx", 0f },
            new object[] { ArtKind.Lamp, "Daytime/StreetLight.fbx", 4.5f },
            new object[] { ArtKind.Tree, "Daytime/Tree01.fbx", 4.5f },
            new object[] { ArtKind.BuildingA, "Daytime/Apartments01.fbx", 10f },
            new object[] { ArtKind.BuildingB, "Daytime/Apartments02.fbx", 14f },
            new object[] { ArtKind.BuildingC, "Daytime/Warehouse01.fbx", 8f },
        };

        [MenuItem("Whisker Slope/Use Endless Runner art")]
        public static void Run()
        {
            EditorApplication.ExecuteMenuItem("Whisker Slope/Create ArtRegistry");
            ArtRegistry reg = AssetDatabase.LoadAssetAtPath<ArtRegistry>("Assets/Game/Resources/ArtRegistry.asset");
            if (reg == null) { Debug.LogError("ArtRegistry missing"); return; }
            Directory.CreateDirectory(Application.dataPath + "/Game/Resources/Art");

            int done = 0;
            foreach (object[] m in Map)
            {
                string kind = (string)m[0];
                GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(Root + (string)m[1]);
                if (src == null) { Debug.LogWarning("Missing model " + m[1]); continue; }
                GameObject prefab = Fit(src, kind, (float)m[2]);
                foreach (ArtSlot s in reg.props) if (s != null && s.id == kind) s.prefab = prefab;
                done++;
            }
            EditorUtility.SetDirty(reg);
            AssetDatabase.SaveAssets();
            Debug.Log("Endless Runner art applied to " + done + " props.");
        }

        static GameObject Fit(GameObject src, string kind, float targetH)
        {
            GameObject root = new GameObject(kind);
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            inst.transform.SetParent(root.transform, false);
            // strip colliders / lights from the sample art; our own AABB handles collision
            foreach (Collider c in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

            ArtInfo info = Art.Info(kind);
            Bounds b = Bnd(inst);
            bool longZ = info.half.z > info.half.x * 1.3f;
            if (longZ && b.size.x > b.size.z * 1.2f) { inst.transform.localRotation = Quaternion.Euler(0, 90, 0); b = Bnd(inst); }

            float s;
            if (targetH > 0f) s = targetH / Mathf.Max(0.01f, b.size.y);
            else
            {
                s = Mathf.Min(info.half.x * 2f / Mathf.Max(0.01f, b.size.x),
                              info.half.y * 2f / Mathf.Max(0.01f, b.size.y),
                              info.half.z * 2f / Mathf.Max(0.01f, b.size.z));
            }
            inst.transform.localScale = Vector3.one * s;
            b = Bnd(inst);
            // origin at ground, centered in x/z
            inst.transform.position += new Vector3(-b.center.x, -b.min.y, -b.center.z);

            string path = Out + kind + ".prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        static Bounds Bnd(GameObject g)
        {
            Renderer[] rs = g.GetComponentsInChildren<Renderer>();
            Bounds b = new Bounds(g.transform.position, Vector3.zero);
            bool first = true;
            foreach (Renderer r in rs) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
            return b;
        }
    }
}
#endif
