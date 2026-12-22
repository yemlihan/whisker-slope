using System.Collections.Generic;
using UnityEngine;
using WhiskerSlope.Track;

namespace WhiskerSlope.Gameplay
{
    public struct ArtInfo
    {
        public ObstacleKind type;
        public Vector3 half;      // collision half extents (unscaled)
        public float cy;          // collision center height above the object's origin
        public bool scalable;     // true: placement x/z scale stretches the object and its box
    }

    /// Spawns prefabs from the ArtRegistry, or placeholder primitives when a slot is empty.
    public static partial class Art
    {
        static ArtRegistry registry;
        static bool registryTried;
        static readonly Dictionary<uint, Material> mats = new Dictionary<uint, Material>();
        static readonly Dictionary<int, Mesh> meshes = new Dictionary<int, Mesh>();
        static Mesh coneMesh;
        static Shader shader;
        static bool shaderTried;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            registry = null; registryTried = false;
            mats.Clear(); meshes.Clear();
            coneMesh = null; shader = null; shaderTried = false;
        }

        public static ArtRegistry Registry
        {
            get
            {
                if (!registryTried)
                {
                    registryTried = true;
                    registry = Resources.Load<ArtRegistry>("ArtRegistry");
                }
                return registry;
            }
        }

        public static Color Rgb(int r, int g, int b) { return new Color(r / 255f, g / 255f, b / 255f, 1f); }

        // ---------- materials ----------
        public static Material Mat(Color c)
        {
            Color32 k = c;
            uint key = ((uint)k.r << 24) | ((uint)k.g << 16) | ((uint)k.b << 8) | (uint)k.a;
            Material m;
            if (mats.TryGetValue(key, out m) && m != null) return m;
            m = NewMat(c);
            mats[key] = m;
            return m;
        }

        static Shader FindShader()
        {
            if (!shaderTried)
            {
                shaderTried = true;
                shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Unlit/Color");
            }
            return shader;
        }

        static Material NewMat(Color c)
        {
            Material m;
            ArtRegistry reg = Registry;
            if (reg != null && reg.baseMaterial != null) m = new Material(reg.baseMaterial);
            else m = new Material(FindShader());
            SetColor(m, c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.15f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            return m;
        }

        public static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        public static Material ParticleMat()
        {
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (s == null) s = Shader.Find("Particles/Standard Unlit");
            if (s == null) s = Shader.Find("Sprites/Default");
            if (s == null) return Mat(Color.white);
            Material m = new Material(s);
            SetColor(m, Color.white);
            return m;
        }

        // ---------- meshes / parts ----------
        public static Mesh PrimMesh(PrimitiveType t)
        {
            int k = (int)t;
            Mesh m;
            if (meshes.TryGetValue(k, out m) && m != null) return m;
            GameObject go = GameObject.CreatePrimitive(t);
            m = go.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(go);
            meshes[k] = m;
            return m;
        }

        /// Unit cone: base radius 0.5 at y=0, apex at y=1.
        public static Mesh ConeMesh()
        {
            if (coneMesh != null) return coneMesh;
            const int n = 10;
            Vector3[] v = new Vector3[n + 2];
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                v[i] = new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f);
            }
            v[n] = new Vector3(0f, 1f, 0f);
            v[n + 1] = Vector3.zero;
            int[] tri = new int[n * 6];
            int t = 0;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                tri[t++] = i; tri[t++] = n; tri[t++] = j;          // side (outward)
                tri[t++] = n + 1; tri[t++] = i; tri[t++] = j;      // base (down)
            }
            Mesh m = new Mesh();
            m.name = "WS_Cone";
            m.vertices = v;
            m.triangles = tri;
            m.RecalculateNormals();
            m.RecalculateBounds();
            coneMesh = m;
            return m;
        }

        public static GameObject Part(Transform parent, Mesh mesh, Color c, Vector3 pos, Vector3 scale, Vector3 euler)
        {
            GameObject go = new GameObject("p");
            Transform t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localEulerAngles = euler;
            t.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Mat(c);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        public static GameObject Box(Transform p, Color c, Vector3 pos, Vector3 s) { return Part(p, PrimMesh(PrimitiveType.Cube), c, pos, s, Vector3.zero); }
        public static GameObject BoxR(Transform p, Color c, Vector3 pos, Vector3 s, Vector3 e) { return Part(p, PrimMesh(PrimitiveType.Cube), c, pos, s, e); }
        public static GameObject Sphere(Transform p, Color c, Vector3 pos, Vector3 s) { return Part(p, PrimMesh(PrimitiveType.Sphere), c, pos, s, Vector3.zero); }
        public static GameObject Cyl(Transform p, Color c, Vector3 pos, Vector3 s) { return Part(p, PrimMesh(PrimitiveType.Cylinder), c, pos, s, Vector3.zero); }
        public static GameObject CylR(Transform p, Color c, Vector3 pos, Vector3 s, Vector3 e) { return Part(p, PrimMesh(PrimitiveType.Cylinder), c, pos, s, e); }
        public static GameObject Caps(Transform p, Color c, Vector3 pos, Vector3 s, Vector3 e) { return Part(p, PrimMesh(PrimitiveType.Capsule), c, pos, s, e); }
        public static GameObject Cone(Transform p, Color c, Vector3 pos, Vector3 s, Vector3 e) { return Part(p, ConeMesh(), c, pos, s, e); }

        /// A single unit cube with a flat color on the root object itself (scale the root).
        public static GameObject Block(string name, Color c)
        {
            GameObject go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = PrimMesh(PrimitiveType.Cube);
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Mat(c);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        // ---------- spawning ----------
        public static GameObject Spawn(string kind)
        {
            ArtRegistry reg = Registry;
            GameObject prefab = reg != null ? reg.FindProp(kind) : null;
            if (prefab != null)
            {
                GameObject g = Object.Instantiate(prefab);
                g.name = kind;
                return g;
            }
            GameObject root = new GameObject(kind);
            BuildPlaceholder(kind, root.transform);
            return root;
        }

        /// Height (world units) of the seated Meshy cat and the yaw that makes it face +Z. Tweak if it looks wrong.
        public const float CatModelHeight = 1.25f;
        public const float CatModelYaw = -90f;

        public static GameObject SpawnCat()
        {
            GameObject model = Resources.Load<GameObject>("Models/GingerCat");
            if (model != null)
            {
                GameObject wrap = new GameObject("CatModel");
                GameObject inst = Object.Instantiate(model);
                inst.transform.SetParent(wrap.transform, false);
                inst.transform.localRotation = Quaternion.Euler(0f, CatModelYaw, 0f) * Quaternion.Euler(-90f, 0f, 0f);
                bool any = false;
                Bounds b = new Bounds();
                Renderer[] rs = inst.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rs.Length; i++)
                {
                    Mesh m = null;
                    SkinnedMeshRenderer smr = rs[i] as SkinnedMeshRenderer;
                    if (smr != null) m = smr.sharedMesh;
                    else { MeshFilter mf = rs[i].GetComponent<MeshFilter>(); if (mf != null) m = mf.sharedMesh; }
                    if (m == null) continue;
                    Matrix4x4 mx = rs[i].transform.localToWorldMatrix;
                    Bounds lb = m.bounds;
                    for (int c = 0; c < 8; c++)
                    {
                        Vector3 corner = lb.center + Vector3.Scale(lb.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
                        Vector3 w = mx.MultiplyPoint3x4(corner);
                        if (!any) { b = new Bounds(w, Vector3.zero); any = true; } else b.Encapsulate(w);
                    }
                }
                if (any && b.size.y > 1e-5f)
                {
                    float k = CatModelHeight / b.size.y;
                    inst.transform.localScale = Vector3.one * k;
                    inst.transform.localPosition = new Vector3(-b.center.x * k, -b.min.y * k, -b.center.z * k);
                    Debug.Log("Cat model bounds " + b.size + " scale " + k);
                }
                else Debug.LogWarning("Cat model has no usable mesh bounds");
                Material furMat = Mat(Rgb(240, 150, 55));
                Debug.Log("Cat model renderers: " + rs.Length);
                for (int i = 0; i < rs.Length; i++) { rs[i].sharedMaterial = furMat; rs[i].gameObject.SetActive(true); rs[i].enabled = true; if (rs[i] is SkinnedMeshRenderer) ((SkinnedMeshRenderer)rs[i]).updateWhenOffscreen = true; }
                return wrap;
            }
            ArtRegistry reg = Registry;
            if (reg != null && reg.cat != null) return Object.Instantiate(reg.cat);
            return null;
        }

        public static GameObject SpawnTray(string id)
        {
            ArtRegistry reg = Registry;
            GameObject prefab = reg != null ? reg.FindTray(id) : null;
            if (prefab != null) return Object.Instantiate(prefab);
            return null;
        }

        public static GameObject SpawnCostume(string id)
        {
            ArtRegistry reg = Registry;
            GameObject prefab = reg != null ? reg.FindCostume(id) : null;
            if (prefab != null) return Object.Instantiate(prefab);
            return null;
        }

        public static Color TrayColor(string id)
        {
            switch (id)
            {
                case "tray_skate": return Rgb(60, 170, 230);
                case "tray_carpet": return Rgb(190, 50, 70);
                case "tray_pizza": return Rgb(245, 190, 60);
                default: return Rgb(205, 212, 224);
            }
        }

        static ArtInfo I(ObstacleKind t, float hx, float hy, float hz, float cy, bool scalable)
        {
            ArtInfo a;
            a.type = t; a.half = new Vector3(hx, hy, hz); a.cy = cy; a.scalable = scalable;
            return a;
        }

        public static ArtInfo Info(string kind)
        {
            switch (kind)
            {
                case ArtKind.Box: return I(ObstacleKind.Solid, 0.6f, 0.6f, 0.6f, 0.6f, false);
                case ArtKind.Car: return I(ObstacleKind.Solid, 1.0f, 0.7f, 2.2f, 0.7f, false);
                case ArtKind.Ramp: return I(ObstacleKind.Ramp, 1.4f, 0.4f, 2.0f, 0.4f, true);
                case ArtKind.Bin: return I(ObstacleKind.Low, 0.4f, 0.5f, 0.4f, 0.5f, false);
                case ArtKind.Hydrant: return I(ObstacleKind.Low, 0.3f, 0.45f, 0.3f, 0.45f, false);
                case ArtKind.Bench: return I(ObstacleKind.Low, 1.0f, 0.4f, 0.4f, 0.4f, false);
                case ArtKind.Bridge: return I(ObstacleKind.High, 1.6f, 0.5f, 0.4f, 1.4f, false);
                case ArtKind.Barrier: return I(ObstacleKind.Low, 1.2f, 0.4f, 0.2f, 0.4f, true);
                case ArtKind.Wall: return I(ObstacleKind.Solid, 0.5f, 0.8f, 0.5f, 0.8f, true);
                case "pad": return I(ObstacleKind.Boost, 1.1f, 0.15f, 1.5f, 0.15f, false);
                case ArtKind.Coin: return I(ObstacleKind.Coin, 0.5f, 0.5f, 0.5f, 0f, false);
                case ArtKind.BuildingA: return I(ObstacleKind.Decor, 5.5f, 5f, 4f, 0f, false);
                case ArtKind.BuildingB: return I(ObstacleKind.Decor, 5.5f, 7f, 4f, 0f, false);
                case ArtKind.BuildingC: return I(ObstacleKind.Decor, 5.5f, 4f, 4f, 0f, false);
                default: return I(ObstacleKind.Decor, 0.5f, 0.5f, 0.5f, 0f, false);
            }
        }
    }
}
