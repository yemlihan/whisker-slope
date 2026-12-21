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
            BuildCat(reg);
            EditorUtility.SetDirty(reg);
            AssetDatabase.SaveAssets();
            Debug.Log("Endless Runner art applied to " + done + " props.");
        }

        // Cat model + the sample's animator controller (Moving/Jumping/Sliding/Dead states).
        static void BuildCat(ArtRegistry reg)
        {
            string fbx = Root + "Cat.fbx";
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/ThirdParty/EndlessRunnerArt/Animations/Animators/CharacterAnimation.controller");
            if (src == null) { Debug.LogWarning("Cat.fbx missing"); return; }

            GameObject root = new GameObject("cat");
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            inst.transform.SetParent(root.transform, false);

            // the sample keeps hats / gear as separate meshes: show the bare cat only
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name.ToLowerInvariant();
                SkinnedMeshRenderer sk = r as SkinnedMeshRenderer;
                if (sk != null && sk.sharedMesh != null) n += "|" + sk.sharedMesh.name.ToLowerInvariant();
                Debug.Log("Cat renderer: " + n);
                if (n.Contains("hat") || n.Contains("tie") || n.Contains("construction") || n.Contains("gear") || n.Contains("party"))
                    r.gameObject.SetActive(false);
            }

            Animator a = inst.GetComponent<Animator>();
            if (a == null) a = inst.AddComponent<Animator>();
            a.runtimeAnimatorController = ctrl;
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(fbx)) { Avatar av = o as Avatar; if (av != null) { a.avatar = av; break; } }
            a.applyRootMotion = false;
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            Bounds b = Bnd(inst);
            float h = Mathf.Max(0.01f, b.size.y);
            inst.transform.localScale = Vector3.one * (1.25f / h);
            b = Bnd(inst);
            inst.transform.position += new Vector3(-b.center.x, -b.min.y, -b.center.z);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, Out + "cat.prefab");
            Object.DestroyImmediate(root);
            reg.cat = saved;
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
