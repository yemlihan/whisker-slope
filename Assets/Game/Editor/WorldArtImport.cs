#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using WhiskerSlope.Gameplay;

namespace WhiskerSlope.EditorTools
{
    /// Builds fitted URP prefabs for the per-world scenery from the Asset Store art packs (git-ignored folders)
    /// and registers them in the ArtRegistry. Only meshes, textures and materials are used, none of the packs' scripts.
    /// Menu: Whisker Slope/Use world art.
    public static class WorldArtImport
    {
        const string Out = "Assets/Game/Resources/Art/";

        // key, prefab name (or mesh name), target height, max width, max depth
        static readonly object[][] Items =
        {
            // world 0: city (Demo City)
            new object[] { "wb_c1", "office_building_1", 14f, 11f, 8f },
            new object[] { "wb_c2", "office_building_2", 14f, 11f, 8f },
            new object[] { "wb_c3", "office_building_3", 14f, 11f, 8f },
            new object[] { "wb_c4", "office_building_4", 14f, 11f, 8f },
            new object[] { "wb_c5", "mid_house_1", 9f, 11f, 8f },
            new object[] { "wb_c6", "mid_house_2", 9f, 11f, 8f },
            new object[] { "wb_c7", "mid_house_3", 9f, 11f, 8f },
            new object[] { "wb_c8", "small_house_1", 6f, 11f, 8f },
            new object[] { "wb_c9", "factory_building_small", 8f, 11f, 8f },
            new object[] { "wt_c1", "tree_1", 5f, 0f, 0f },
            new object[] { "wt_c2", "tree_2", 5f, 0f, 0f },
            new object[] { "wt_c3", "tree_3", 5f, 0f, 0f },
            new object[] { "wl_c1", "lamp_pole_dual_white", 5f, 0f, 0f },
            // world 1: summer mountain (CliffStone, Demo City trees)
            new object[] { "wr_m1", "SM_CliffStone_L6_SS_Mossy", 4f, 7f, 7f },
            new object[] { "wr_m2", "SM_CliffStone_L7_SS_Mossy", 5f, 8f, 8f },
            new object[] { "wr_m3", "SM_CliffStone_L8_SS_Mossy", 6f, 9f, 9f },
            new object[] { "wr_m4", "SM_CliffStone_L9_SS_Mossy", 7f, 10f, 10f },
            new object[] { "wr_m5", "SM_CliffStone_L10_SS_Mossy", 3f, 6f, 6f },
            new object[] { "wg_1", "SM_Grass1", 0.9f, 0f, 0f },
            new object[] { "wg_2", "SM_Grass2", 0.9f, 0f, 0f },
            new object[] { "wg_3", "SM_Grass3", 0.9f, 0f, 0f },
            // world 2: snow mountain (grey rocks; conifers are built from meshes below)
            new object[] { "wr_g1", "SM_CliffStone_L6_SS_Grey Variant", 4f, 7f, 7f },
            new object[] { "wr_g2", "SM_CliffStone_L7_SS_Grey Variant", 5f, 8f, 8f },
            new object[] { "wr_g3", "SM_CliffStone_L8_SS_Grey Variant", 6f, 9f, 9f },
            new object[] { "wr_g4", "SM_CliffStone_L9_SS_Grey Variant", 7f, 10f, 10f },
            // world 3: bathroom (Apartment Kit), scaled up so the cat feels small
            new object[] { "wi_toilet", "RR_Toilet_01", 2.4f, 0f, 0f },
            new object[] { "wi_sink", "RR_Sink_01", 2.6f, 0f, 0f },
            new object[] { "wi_tub", "BathTub_Base_01", 2.2f, 0f, 0f },
            new object[] { "wi_shower", "Shower_Base_01", 2.4f, 0f, 0f },
            new object[] { "wi_cabinet", "Cabinet_Base_Sink_01", 2.6f, 0f, 0f },
            new object[] { "wi_mirror", "Wall_Mirror_01", 3.2f, 0f, 0f },
            new object[] { "wi_mat", "BathroomMat_01", 0.3f, 0f, 0f },
            // world 2: snow mountain props (Cozy Snowy, LowPoly WinterPack): meshes and textures only
            new object[] { "wt_s1", "Pine1", 8f, 0f, 0f },
            new object[] { "wt_s2", "Pine2", 9f, 0f, 0f },
            new object[] { "wt_s3", "Pine3", 7f, 0f, 0f },
            new object[] { "wt_s4", "Pine4", 10f, 0f, 0f },
            new object[] { "wt_s5", "PinesTree_01_Snow", 9f, 0f, 0f },
            new object[] { "wt_s6", "PinesTree_02_Snow", 8f, 0f, 0f },
            new object[] { "wb_s1", "Cottage1", 6f, 9f, 8f },
            new object[] { "wb_s2", "Cottage2", 6f, 9f, 8f },
            new object[] { "wb_s3", "LogHouse_01_Snow", 6f, 9f, 8f },
            new object[] { "wb_s4", "LogHouse_02_Snow", 6f, 9f, 8f },
            new object[] { "ws_sn1", "Snowman", 1.8f, 0f, 0f },
            new object[] { "ws_sn2", "Stump1", 0.7f, 0f, 0f },
            new object[] { "ws_sn3", "Stump2", 0.7f, 0f, 0f },
            new object[] { "ws_sn4", "DeadTree", 3.5f, 0f, 0f },
            new object[] { "ws_sn5", "Well", 1.8f, 0f, 0f },
            // world 3 extra props (Bathroom Props Demo, Kitchen pack)
            new object[] { "wi_p_tub", "Cozy_Bathroom_Bathtub_Standalone_01", 2.2f, 0f, 0f },
            new object[] { "wi_p_toilet", "Cozy_Bathroom_Toilet_02", 2.4f, 0f, 0f },
            new object[] { "wi_p_vanity", "Cozy_Bathroom_Vanity_02_Set", 2.8f, 0f, 0f },
            new object[] { "wi_p_spray", "Cozy_Bathroom_Bottle_Spray_02", 1.6f, 0f, 0f },
            new object[] { "wi_k_island", "KitchenIsland", 2.4f, 0f, 0f },
            new object[] { "wi_k_stool", "BarStool", 2.0f, 0f, 0f },
            new object[] { "wi_k_coffee", "CoffeeMachine", 1.4f, 0f, 0f },
            new object[] { "wi_k_micro", "MicroWave", 1.2f, 0f, 0f },
            // world 3: Low-Poly Bathroom Kit - Stylized Wooden Set
            new object[] { "wi_w_tub", "BathTub", 2.0f, 0f, 0f },
            new object[] { "wi_w_toilet", "Toilet", 2.4f, 0f, 0f },
            new object[] { "wi_w_sink", "Sink", 2.4f, 0f, 0f },
            new object[] { "wi_w_cabinet", "Cabinet", 2.6f, 0f, 0f },
            new object[] { "wi_w_shower", "Shower Stall", 3.4f, 0f, 0f },
            new object[] { "wi_w_laundry", "LaunderyBasket", 1.6f, 0f, 0f },
            new object[] { "wi_w_bucket", "Bucket", 1.2f, 0f, 0f },
            new object[] { "wi_w_mirror", "Mirror", 3.0f, 0f, 0f },
        };

        // conifers: key, mesh name, height
        static readonly object[][] Conifers =
        {
            new object[] { "wt_k1", "SM Conifer Tall LOD0", 9f },
            new object[] { "wt_k2", "SM Conifer Medium LOD0", 7f },
            new object[] { "wt_k3", "SM Conifer Small LOD0", 5f },
        };

        [MenuItem("Whisker Slope/Use world art")]
        public static void Run()
        {
            EditorApplication.ExecuteMenuItem("Whisker Slope/Create ArtRegistry");
            ArtRegistry reg = AssetDatabase.LoadAssetAtPath<ArtRegistry>("Assets/Game/Resources/ArtRegistry.asset");
            if (reg == null) { Debug.LogError("ArtRegistry missing"); return; }
            Directory.CreateDirectory(Application.dataPath + "/Game/Resources/Art/Mats");
            int ok = 0;
            foreach (object[] m in Items)
            {
                string key = (string)m[0];
                GameObject src = FindPrefab((string)m[1]);
                if (src == null) { Debug.LogWarning("[WorldArt] missing prefab " + m[1]); continue; }
                GameObject root = new GameObject(key);
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
                inst.transform.SetParent(root.transform, false);
                Save(reg, key, root, inst, (float)m[2], (float)m[3], (float)m[4]);
                ok++;
            }
            foreach (object[] c in Conifers)
            {
                string key = (string)c[0];
                Mesh mesh = FindMesh((string)c[1]);
                if (mesh == null) { Debug.LogWarning("[WorldArt] missing mesh " + c[1]); continue; }
                GameObject root = new GameObject(key);
                GameObject inst = new GameObject("mesh");
                inst.transform.SetParent(root.transform, false);
                inst.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer mr = inst.AddComponent<MeshRenderer>();
                Debug.Log("[WorldArt] " + key + " submeshes=" + mesh.subMeshCount);
                Material[] ms = new Material[mesh.subMeshCount];
                for (int i = 0; i < ms.Length; i++)
                    ms[i] = ConiferMat(i == 0 ? "BODT Conifer Trunk [Albedo] [Smoothness]" : "BODT Conifer  Branches [Albedo] [Alpha]", i != 0);
                mr.sharedMaterials = ms;
                Save(reg, key, root, inst, (float)c[2], 0f, 0f);
                ok++;
            }
            EditorUtility.SetDirty(reg);
            AssetDatabase.SaveAssets();
            Debug.Log("[WorldArt] done: " + ok + " prefabs");
        }

        [MenuItem("Whisker Slope/Preview world art")]
        public static void Preview()
        {
            ArtRegistry reg = AssetDatabase.LoadAssetAtPath<ArtRegistry>("Assets/Game/Resources/ArtRegistry.asset");
            GameObject old = GameObject.Find("WS_Preview");
            if (old != null) Object.DestroyImmediate(old);
            GameObject root = new GameObject("WS_Preview");
            string[] rows = { "wb_c", "wt_c", "wr_m", "wg_", "wt_k", "wr_g", "wt_s", "wb_s", "ws_sn", "wi_" };
            for (int r = 0; r < rows.Length; r++)
            {
                float x = 0f;
                foreach (ArtSlot sl in reg.props)
                {
                    if (sl == null || sl.prefab == null || !sl.id.StartsWith(rows[r])) continue;
                    GameObject g = (GameObject)PrefabUtility.InstantiatePrefab(sl.prefab);
                    g.transform.SetParent(root.transform, false);
                    g.transform.position = new Vector3(x, 0f, -r * 14f);
                    x += 12f;
                }
            }
            Selection.activeGameObject = root;
            SceneView sv = SceneView.lastActiveSceneView;
            if (sv != null) { sv.LookAt(new Vector3(50f, 5f, -40f), Quaternion.Euler(35f, 0f, 0f), 75f); sv.Repaint(); }
        }

        static void Save(ArtRegistry reg, string key, GameObject root, GameObject inst, float h, float maxW, float maxD)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(inst)) PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (Transform t in inst.GetComponentsInChildren<Transform>(true)) GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            foreach (Collider c in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            foreach (Light l in inst.GetComponentsInChildren<Light>()) Object.DestroyImmediate(l);
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>()) Fix(r);
            Bounds b = Bnd(inst);
            float s = h / Mathf.Max(0.01f, b.size.y);
            if (maxW > 0f) s = Mathf.Min(s, maxW / Mathf.Max(0.01f, b.size.x));
            if (maxD > 0f) s = Mathf.Min(s, maxD / Mathf.Max(0.01f, b.size.z));
            inst.transform.localScale = Vector3.one * s;
            b = Bnd(inst);
            inst.transform.position += new Vector3(-b.center.x, -b.min.y, -b.center.z);
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, Out + key + ".prefab");
            Object.DestroyImmediate(root);
            bool found = false;
            foreach (ArtSlot sl in reg.props) if (sl != null && sl.id == key) { sl.prefab = saved; found = true; }
            if (!found) reg.props.Add(new ArtSlot { id = key, prefab = saved });
        }

        static void Fix(Renderer r)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                Material m = mats[i];
                if (m == null) continue;
                string sp = AssetDatabase.GetAssetPath(m);
                string nm = "ws_" + m.name.Replace(" ", "_") + "_" + (Mathf.Abs(sp.GetHashCode()) % 100000);
                string path = Out + "Mats/" + nm + ".mat";
                Material nu = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (nu == null) { nu = new Material(lit); AssetDatabase.CreateAsset(nu, path); }
                nu.shader = lit;
                Texture tex = null; Color col = Color.white;
                if (m.HasProperty("_BaseMap")) tex = m.GetTexture("_BaseMap");
                if (tex == null && m.HasProperty("_MainTex")) tex = m.GetTexture("_MainTex");
                if (tex == null) tex = FirstTex(m);
                if (m.HasProperty("_BaseColor")) col = m.GetColor("_BaseColor");
                else if (m.HasProperty("_Color")) col = m.GetColor("_Color");
                nu.SetTexture("_BaseMap", tex);
                nu.SetColor("_BaseColor", col);
                nu.SetFloat("_Smoothness", 0.15f);
                nu.SetFloat("_Metallic", 0f);
                string ln = (m.name + " " + m.shader.name).ToLowerInvariant();
                bool cut = m.HasProperty("_Cutoff") || ln.Contains("leaf") || ln.Contains("leaves") || ln.Contains("grass") || ln.Contains("foliage") || ln.Contains("hedge") || ln.Contains("tree");
                if (cut)
                {
                    nu.SetFloat("_AlphaClip", 1f); nu.SetFloat("_Cutoff", 0.45f); nu.EnableKeyword("_ALPHATEST_ON");
                    nu.SetFloat("_Cull", 0f); nu.renderQueue = 2450;
                }
                EditorUtility.SetDirty(nu);
                mats[i] = nu;
            }
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        // custom shaders keep their textures under names the material does not declare: read them from the serialized data
        static Texture FirstTex(Material m)
        {
            SerializedProperty envs = new SerializedObject(m).FindProperty("m_SavedProperties.m_TexEnvs");
            Texture best = null; int bestScore = -1;
            for (int i = 0; envs != null && i < envs.arraySize; i++)
            {
                SerializedProperty e = envs.GetArrayElementAtIndex(i);
                string n = e.FindPropertyRelative("first").stringValue.ToLowerInvariant();
                Texture t = e.FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture;
                if (t == null) continue;
                int sc = 1;
                if (n.Contains("basemap") || n.Contains("maintex") || n.Contains("albedo") || n.Contains("basecolor") || n.Contains("diffuse")) sc = 10;
                else if (n.Contains("normal") || n.Contains("bump") || n.Contains("mask") || n.Contains("occlusion") || n.Contains("metal") || n.Contains("height") || n.Contains("emis") || n == "_ao") sc = 0;
                if (sc > bestScore) { bestScore = sc; best = t; }
            }
            return bestScore > 0 ? best : null;
        }

        static Material ConiferMat(string texName, bool cut)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            string path = Out + "Mats/ws_conifer_" + (cut ? "leaves" : "bark") + ".mat";
            Material nu = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (nu == null) { nu = new Material(lit); AssetDatabase.CreateAsset(nu, path); }
            nu.shader = lit;
            Texture2D tex = null;
            foreach (string g in AssetDatabase.FindAssets(texName.Replace("[", "").Replace("]", "").Trim() + " t:Texture2D", new[] { "Assets/Forst" }))
            { tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g)); if (tex != null) break; }
            if (tex == null)
                foreach (string g in AssetDatabase.FindAssets("Conifer " + (cut ? "Branches" : "Trunk") + " t:Texture2D", new[] { "Assets/Forst" }))
                { tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g)); if (tex != null) break; }
            nu.SetTexture("_BaseMap", tex);
            nu.SetColor("_BaseColor", Color.white);
            nu.SetFloat("_Smoothness", 0.1f);
            if (cut) { nu.SetFloat("_AlphaClip", 1f); nu.SetFloat("_Cutoff", 0.45f); nu.EnableKeyword("_ALPHATEST_ON"); nu.SetFloat("_Cull", 0f); nu.renderQueue = 2450; }
            EditorUtility.SetDirty(nu);
            return nu;
        }

        static GameObject FindPrefab(string name)
        {
            foreach (string g in AssetDatabase.FindAssets(name + " t:Prefab"))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (Path.GetFileNameWithoutExtension(p) == name && !p.StartsWith("Assets/Game")) return AssetDatabase.LoadAssetAtPath<GameObject>(p);
            }
            return null;
        }

        static Mesh FindMesh(string name)
        {
            foreach (string g in AssetDatabase.FindAssets(name + " t:Mesh", new[] { "Assets/Forst" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<Mesh>(p);
            }
            return null;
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
