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

        /// Single-sided asset meshes seen from behind look like gray skeletons; render both faces.
        static readonly Dictionary<Material, Material> dsMats = new Dictionary<Material, Material>();
        static void MakeDoubleSided(GameObject g)
        {
            Renderer[] rs = g.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++)
            {
                Material[] ms = rs[i].sharedMaterials;
                for (int j = 0; j < ms.Length; j++)
                {
                    Material m = ms[j];
                    if (m == null) continue;
                    Material d;
                    if (!dsMats.TryGetValue(m, out d) || d == null)
                    {
                        d = new Material(m);
                        if (d.HasProperty("_Cull")) d.SetFloat("_Cull", 0f);
                        dsMats[m] = d;
                    }
                    ms[j] = d;
                }
                rs[i].sharedMaterials = ms;
            }
        }

        /// Wraps an asset prefab so its footprint is centered on x/z with the base at y=0 (pivots of asset buildings are arbitrary).
        static GameObject Recentered(GameObject g, string kind)
        {
            Renderer[] rs = g.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return g;
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            GameObject root = new GameObject(kind);
            g.transform.SetParent(root.transform, false);
            g.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            return root;
        }

        // ---------- spawning ----------
        static Material grassMat;
        /// The pack's grass uses an HDRP shader (renders white in URP): swap in our own cutout material.
        static void GrassFix(GameObject g)
        {
            if (grassMat == null)
            {
                Shader sh = Shader.Find("Whisker Slope/GrassCutout");
                Texture2D t = Resources.Load<Texture2D>("Art/Tex/GrassBlade");
                if (sh == null || t == null) return;
                grassMat = new Material(sh);
                grassMat.SetTexture("_MainTex", t);
                grassMat.SetColor("_BaseColor", new Color(0.62f, 0.9f, 0.38f, 1f));
            }
            Renderer[] rs = g.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++)
            {
                Material[] ms = new Material[rs[i].sharedMaterials.Length];
                for (int j = 0; j < ms.Length; j++) ms[j] = grassMat;
                rs[i].sharedMaterials = ms;
            }
        }

        public static GameObject Spawn(string kind)
        {
            ArtRegistry reg = Registry;
            GameObject prefab = reg != null ? reg.FindProp(kind) : null;
            if (kind.StartsWith("building") && (bldN++ % 3) == 2)
            {
                GameObject ap = SpawnRampModel("Apartment");
                if (ap != null) { ap.name = kind; return ap; }
            }
            if (prefab != null)
            {
                GameObject g = Object.Instantiate(prefab);
                g.name = kind;
                if (kind.StartsWith("building"))
                {
                    MakeDoubleSided(g);
                    return Recentered(g, kind);
                }
                if (kind.StartsWith("wg_")) GrassFix(g);
                return g;
            }
            if (kind == ArtKind.Ramp || kind.StartsWith("ramp_w") || kind == "pad" || kind.StartsWith("pad_w") || kind == ArtKind.Barrier || kind.StartsWith("barrier_w") || kind == ArtKind.Bin || kind.StartsWith("bin_w") || kind == ArtKind.Car || kind.StartsWith("car_w"))
            {
                if (kind.StartsWith("ramp"))
                {
                    GameObject rmod = SpawnRampModel(kind == "ramp_w2" ? "RampSnow" : "Ramp");
                    if (rmod != null)
                    {
                        // user's own TRELLIS ramp, stretched taller (0.85 -> ~1.6) so it reads as a real 3D kicker
                        GameObject holder = new GameObject(kind);
                        rmod.transform.SetParent(holder.transform, false);
                        rmod.transform.localScale = new Vector3(1f, 1.9f, 1f);
                        return holder;
                    }
                    GameObject cr = SpawnCleanRamp(kind == "ramp_w2"); cr.name = kind; return cr;
                }
                GameObject rm = SpawnRampModel(kind.StartsWith("pad") ? "Pad" : kind.StartsWith("barrier") ? "Barrier" : kind.StartsWith("bin") ? ((binN++ & 1) == 0 ? "Cone" : "Dumpster") : kind.StartsWith("car") ? (new[] { "Car", "Taxi", "Car3" })[carN++ % 3] : kind == "ramp_w2" ? "RampSnow" : "Ramp");
                if (rm != null) { rm.name = kind; return rm; }
            }
            GameObject root = new GameObject(kind);
            BuildPlaceholder(kind, root.transform);
            return root;
        }


        // ---- Clean procedural ramp (own code, no imported model): curved wooden kicker, 2.8 wide, 4.1 long, 0.85 high, rises toward +Z ----
        static Mesh rampMeshClean;
        static readonly Material[] rampMatClean = new Material[2];

        static float RampH(float t)
        {
            float s = Mathf.Clamp01(t / 0.84f);
            return 1.6f * (0.3f * s + 0.7f * Mathf.Pow(s, 2.3f));
        }

        static Texture2D RampAtlas(bool snow)
        {
            const int S = 256;
            Texture2D tx = new Texture2D(S, S, TextureFormat.RGBA32, true);
            tx.wrapMode = TextureWrapMode.Clamp; tx.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    Color c;
                    if (y >= S / 2 && x < S / 2)
                    {
                        // planks (6 across), run along v
                        int pw = (S / 2) / 6; int pi = x / pw; int lx = x % pw;
                        float v = 0.9f + 0.1f * Mathf.Sin(pi * 7.3f);
                        float grain = 0.05f * Mathf.Sin(x * 0.9f + y * 0.05f * (pi + 1));
                        c = snow ? new Color(0.93f * v + grain, 0.96f * v + grain, 1.0f * v) : new Color((0.72f * v) + grain, (0.48f * v) + grain, 0.27f * v);
                        if (lx < 2 || lx >= pw - 1) c *= 0.55f;
                    }
                    else if (y >= S / 2)
                    {
                        c = snow ? new Color(0.62f, 0.7f, 0.8f) : new Color(0.38f, 0.25f, 0.15f);
                    }
                    else if (x >= S / 2)
                    {
                        bool yel = (((y + (x - S / 2) / 2) / 12) & 1) == 0;
                        c = yel ? new Color(1f, 0.8f, 0.1f) : new Color(0.12f, 0.12f, 0.14f);
                    }
                    else c = new Color(0.3f, 0.2f, 0.12f);
                    c.a = 1f;
                    px[y * S + x] = c;
                }
            tx.SetPixels(px); tx.Apply(true);
            return tx;
        }

        static Mesh BuildRampMesh()
        {
            const float W = 2.8f, L = 4.1f, E = 0.22f; const int N = 22;
            List<Vector3> vs = new List<Vector3>(); List<Vector2> uvs = new List<Vector2>(); List<int> tr = new List<int>();
            System.Action<Vector3, Vector3, Vector3, Vector3, Vector3, Vector2, Vector2, Vector2, Vector2> quad = (a, b, c, d, want, ua, ub, uc, ud) =>
            {
                int i0 = vs.Count; vs.Add(a); vs.Add(b); vs.Add(c); vs.Add(d); uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
                // a-b-d-c quad; pick winding so the face looks toward 'want'
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, want) >= 0f) { tr.Add(i0); tr.Add(i0 + 1); tr.Add(i0 + 2); tr.Add(i0 + 1); tr.Add(i0 + 3); tr.Add(i0 + 2); }
                else { tr.Add(i0); tr.Add(i0 + 2); tr.Add(i0 + 1); tr.Add(i0 + 1); tr.Add(i0 + 2); tr.Add(i0 + 3); }
            };
            float hx = W * 0.5f;
            for (int i = 0; i < N; i++)
            {
                float t0 = (float)i / N, t1 = (float)(i + 1) / N;
                float z0 = L * t0, z1 = L * t1, h0 = RampH(t0), h1 = RampH(t1);
                float v0 = 0.5f + 0.5f * t0, v1 = 0.5f + 0.5f * t1;
                // top planks (middle)
                quad(new Vector3(-hx + E, h0, z0), new Vector3(hx - E, h0, z0), new Vector3(-hx + E, h1, z1), new Vector3(hx - E, h1, z1), Vector3.up,
                    new Vector2(0.01f, v0), new Vector2(0.49f, v0), new Vector2(0.01f, v1), new Vector2(0.49f, v1));
                // hazard edge strips
                float e0 = 0.5f * t0, e1 = 0.5f * t1;
                quad(new Vector3(-hx, h0, z0), new Vector3(-hx + E, h0, z0), new Vector3(-hx, h1, z1), new Vector3(-hx + E, h1, z1), Vector3.up,
                    new Vector2(0.75f, e0), new Vector2(0.75f, e0), new Vector2(0.75f, e1), new Vector2(0.75f, e1));
                quad(new Vector3(hx - E, h0, z0), new Vector3(hx, h0, z0), new Vector3(hx - E, h1, z1), new Vector3(hx, h1, z1), Vector3.up,
                    new Vector2(0.75f, e0), new Vector2(0.75f, e0), new Vector2(0.75f, e1), new Vector2(0.75f, e1));
                // sides
                Vector2 sd = new Vector2(0.75f, 0.75f);
                quad(new Vector3(-hx, 0, z0), new Vector3(-hx, 0, z1), new Vector3(-hx, h0, z0), new Vector3(-hx, h1, z1), Vector3.left, sd, sd, sd, sd);
                quad(new Vector3(hx, 0, z0), new Vector3(hx, 0, z1), new Vector3(hx, h0, z0), new Vector3(hx, h1, z1), Vector3.right, sd, sd, sd, sd);
            }
            float hh = RampH(1f);
            quad(new Vector3(-hx, 0, L), new Vector3(hx, 0, L), new Vector3(-hx, hh, L), new Vector3(hx, hh, L), Vector3.forward, new Vector2(0.75f, 0.75f), new Vector2(0.75f, 0.75f), new Vector2(0.75f, 0.75f), new Vector2(0.75f, 0.75f));
            quad(new Vector3(-hx, 0, 0), new Vector3(hx, 0, 0), new Vector3(-hx, 0.02f, 0), new Vector3(hx, 0.02f, 0), Vector3.back, new Vector2(0.75f, 0.75f), new Vector2(0.75f, 0.75f), new Vector2(0.75f, 0.75f), new Vector2(0.75f, 0.75f));
            Mesh m = new Mesh { name = "CleanRamp" };
            m.SetVertices(vs); m.SetUVs(0, uvs); m.SetTriangles(tr, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static GameObject SpawnCleanRamp(bool snow)
        {
            if (rampMeshClean == null) rampMeshClean = BuildRampMesh();
            int k = snow ? 1 : 0;
            if (rampMatClean[k] == null)
            {
                Material mt = NewMat(Color.white);
                Texture2D tex = RampAtlas(snow);
                if (mt.HasProperty("_BaseMap")) mt.SetTexture("_BaseMap", tex);
                if (mt.HasProperty("_MainTex")) mt.SetTexture("_MainTex", tex);
                rampMatClean[k] = mt;
            }
            GameObject g = new GameObject("RampModel");
            g.AddComponent<MeshFilter>().sharedMesh = rampMeshClean;
            g.AddComponent<MeshRenderer>().sharedMaterial = rampMatClean[k];
            return g;
        }

        static int binN;
        static int bldN;
        static int carN;
        static readonly Dictionary<string, Mesh> bakedMesh = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, Material> bakedMat = new Dictionary<string, Material>();

        /// Textured wooden ramp (TRELLIS model, baked offline): 2.8 wide, 4.1 long, 0.85 high, rises toward +Z, base at y=0.
        public static GameObject SpawnBaked(string res) { return SpawnRampModel(res); }

        static GameObject SpawnRampModel(string res)
        {
            Mesh rampMesh; Material rampMat;
            if (!bakedMesh.TryGetValue(res, out rampMesh) || rampMesh == null)
            {
                TextAsset ta = Resources.Load<TextAsset>("Models/" + res + "Mesh");
                if (ta == null) return null;
                byte[] b = ta.bytes;
                int nv = System.BitConverter.ToInt32(b, 0), ni = System.BitConverter.ToInt32(b, 4), o = 8;
                Vector3[] pos = new Vector3[nv]; Vector3[] nrm = new Vector3[nv]; Vector2[] uv = new Vector2[nv];
                for (int i = 0; i < nv; i++, o += 12) pos[i] = new Vector3(System.BitConverter.ToSingle(b, o), System.BitConverter.ToSingle(b, o + 4), System.BitConverter.ToSingle(b, o + 8));
                for (int i = 0; i < nv; i++, o += 12) nrm[i] = new Vector3(System.BitConverter.ToSingle(b, o), System.BitConverter.ToSingle(b, o + 4), System.BitConverter.ToSingle(b, o + 8));
                for (int i = 0; i < nv; i++, o += 8) uv[i] = new Vector2(System.BitConverter.ToSingle(b, o), System.BitConverter.ToSingle(b, o + 4));
                int[] idx = new int[ni];
                System.Buffer.BlockCopy(b, o, idx, 0, ni * 4);
                rampMesh = new Mesh { name = "WoodRamp", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                rampMesh.vertices = pos; rampMesh.normals = nrm; rampMesh.uv = uv; rampMesh.triangles = idx;
                rampMesh.RecalculateBounds();
                rampMat = NewMat(Color.white);
                Texture2D tex = Resources.Load<Texture2D>("Models/" + res + "Tex");
                if (tex != null) { if (rampMat.HasProperty("_BaseMap")) rampMat.SetTexture("_BaseMap", tex); if (rampMat.HasProperty("_MainTex")) rampMat.SetTexture("_MainTex", tex); }
                bakedMesh[res] = rampMesh; bakedMat[res] = rampMat;
            }
            rampMat = bakedMat[res];
            GameObject g = new GameObject("RampModel");
            g.AddComponent<MeshFilter>().sharedMesh = rampMesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = rampMat;
            return g;
        }

        /// Textured ginger cat (mesh + painted 2048 texture baked offline; upright, facing +Z, 1.25 tall, feet at y=0).
        static GameObject SpawnPaintedCat()
        {
            TextAsset ta = Resources.Load<TextAsset>("Models/GingerCatMesh");
            Texture2D tex = Resources.Load<Texture2D>("Models/GingerCatTex");
            Shader sh = Shader.Find("Whisker Slope/CatTex");
            if (ta == null || sh == null) return null;
            byte[] b = ta.bytes;
            int nv = System.BitConverter.ToInt32(b, 0);
            int ni = System.BitConverter.ToInt32(b, 4);
            int o = 8;
            Vector3[] pos = new Vector3[nv];
            Vector3[] nrm = new Vector3[nv];
            Vector2[] uv = new Vector2[nv];
            for (int i = 0; i < nv; i++, o += 12) pos[i] = new Vector3(System.BitConverter.ToSingle(b, o), System.BitConverter.ToSingle(b, o + 4), System.BitConverter.ToSingle(b, o + 8));
            for (int i = 0; i < nv; i++, o += 12) nrm[i] = new Vector3(System.BitConverter.ToSingle(b, o), System.BitConverter.ToSingle(b, o + 4), System.BitConverter.ToSingle(b, o + 8));
            for (int i = 0; i < nv; i++, o += 8) uv[i] = new Vector2(System.BitConverter.ToSingle(b, o), System.BitConverter.ToSingle(b, o + 4));
            int[] idx = new int[ni];
            System.Buffer.BlockCopy(b, o, idx, 0, ni * 4);
            Mesh mesh = new Mesh();
            mesh.name = "GingerCat";
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = pos; mesh.normals = nrm; mesh.uv = uv; mesh.triangles = idx;
            mesh.RecalculateBounds();
            GameObject wrap = new GameObject("CatModel");
            GameObject body = new GameObject("CatBody");
            body.transform.SetParent(wrap.transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = body.AddComponent<MeshRenderer>();
            Material m = new Material(sh);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            mr.sharedMaterial = m;
            wrap.AddComponent<CatLife>();
            Debug.Log("Textured cat verts " + nv + " tris " + (ni / 3) + " tex " + (tex != null));
            return wrap;
        }

        /// Height (world units) of the seated Meshy cat and the yaw that makes it face +Z. Tweak if it looks wrong.
        public const float CatModelHeight = 1.25f;
        public const float CatModelYaw = -90f;

        public static GameObject SpawnCat()
        {
            GameObject painted = SpawnPaintedCat();
            if (painted != null) return painted;
            Mesh[] cm = Resources.LoadAll<Mesh>("Models/GingerCat");
            if (cm != null && cm.Length > 0 && cm[0] != null)
            {
                Mesh mesh = cm[0];
                GameObject wrap = new GameObject("CatModel");
                GameObject body = new GameObject("CatBody");
                body.transform.SetParent(wrap.transform, false);
                body.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer mr = body.AddComponent<MeshRenderer>();
                mr.sharedMaterial = Mat(Rgb(240, 150, 55));
                Quaternion rot = Quaternion.Euler(0f, CatModelYaw, 0f) * Quaternion.Euler(-90f, 0f, 0f);
                Bounds lb = mesh.bounds;
                Bounds rb = new Bounds();
                for (int c = 0; c < 8; c++)
                {
                    Vector3 corner = lb.center + Vector3.Scale(lb.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
                    Vector3 w = rot * corner;
                    if (c == 0) rb = new Bounds(w, Vector3.zero); else rb.Encapsulate(w);
                }
                float k = CatModelHeight / Mathf.Max(0.001f, rb.size.y);
                body.transform.localRotation = rot;
                body.transform.localScale = Vector3.one * k;
                body.transform.localPosition = new Vector3(-rb.center.x * k, -rb.min.y * k, -rb.center.z * k);
                wrap.AddComponent<CatLife>();
                Debug.Log("Cat mesh " + mesh.name + " verts " + mesh.vertexCount + " size " + rb.size + " scale " + k);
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
            if (id == "tray_skate") return SpawnRampModel("Skate");
            if (id == "tray_tube") return SpawnRampModel("Tube");
            if (id == "tray_pizza") return SpawnRampModel("Sled");
            if (id == "tray_carpet") return SpawnRampModel("Carpet");
            if (id == "tray_silver") return SpawnRampModel("Disc");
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
            int us = kind.Length > 3 ? kind.LastIndexOf("_w") : -1;
            if (us > 0 && us == kind.Length - 3 && char.IsDigit(kind[us + 2])) kind = kind.Substring(0, us);   // "car_w0" behaves like "car"
            if (kind.StartsWith("wb_")) return I(ObstacleKind.Decor, 5.5f, 5f, 4f, 0f, false);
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
