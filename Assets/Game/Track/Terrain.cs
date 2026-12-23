using UnityEngine;
using WhiskerSlope.Gameplay;

namespace WhiskerSlope.Track
{
    /// Rolling hills along both sides of the road (summer / snow mountain worlds). The height is a pure function of (side, distance from the road, world z),
    /// so neighbouring chunks line up and props can be placed on the slopes with the same function.
    public static class Terrain
    {
        public static readonly float[] Cols = { 3.5f, 6f, 9f, 13f, 18f, 25f, 34f, 46f, 60f, 80f };
        public const int Rows = 9;           // quads along a chunk (3 m each)
        static Material mat;

        public static float Disp(float side, float d, float zw)
        {
            float t = Mathf.Clamp01((d - 5f) / 45f);
            float ridge = Mathf.PerlinNoise(zw * 0.022f + side * 37.1f, d * 0.03f + 5f);
            float big = t * t * (5f + 17f * ridge);
            float bumps = Mathf.PerlinNoise(zw * 0.11f + side * 11f, d * 0.11f) * 1.7f * Mathf.Clamp01((d - 3f) / 7f);
            return big + bumps;
        }

        static Color Paint(int world, float side, float d, float zw, float disp)
        {
            float patch = Mathf.PerlinNoise(zw * 0.07f + side * 3f, d * 0.09f + 9f);
            float dirt = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.58f, 0.72f, patch));
            float rockT = Mathf.Clamp01((disp - 8f) / 6f);
            Color a, b, r;
            if (world == 2) { a = new Color(0.96f, 0.98f, 1f); b = new Color(0.78f, 0.86f, 0.95f); r = new Color(0.52f, 0.55f, 0.62f); }
            else { a = new Color(0.34f, 0.62f, 0.20f); b = new Color(0.66f, 0.38f, 0.20f); r = new Color(0.52f, 0.48f, 0.45f); }
            Color c = Color.Lerp(a, b, dirt);
            c = Color.Lerp(c, r, rockT);
            float shade = 0.9f + 0.2f * Mathf.PerlinNoise(zw * 0.25f, d * 0.25f + side);
            return new Color(c.r * shade, c.g * shade, c.b * shade, 1f);
        }

        /// Fills (or creates) the two hill meshes of a chunk.
        public static void Build(LevelData lv, int world, float z0, float len, Mesh[] meshes)
        {
            float rh = lv.roadWidth * 0.5f;
            int nc = Cols.Length, nr = Rows + 1;
            Vector3[] v = new Vector3[nc * nr];
            Color[] col = new Color[nc * nr];
            int[] tri = new int[(nc - 1) * Rows * 6];
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f;
                for (int r = 0; r < nr; r++)
                {
                    float zw = z0 + len * r / Rows;
                    float gy = lv.SurfaceAt(zw);
                    float cx = lv.CenterAt(zw);
                    for (int c = 0; c < nc; c++)
                    {
                        float d = Cols[c];
                        float disp = Disp(side, d, zw);
                        v[r * nc + c] = new Vector3(cx + side * (rh + d), gy - 0.1f + disp, zw);
                        col[r * nc + c] = Paint(world, side, d, zw, disp);
                    }
                }
                int ti = 0;
                for (int r = 0; r < Rows; r++)
                    for (int c = 0; c < nc - 1; c++)
                    {
                        int i0 = r * nc + c, i1 = i0 + 1, i2 = i0 + nc, i3 = i2 + 1;
                        if (side < 0f) { tri[ti++] = i0; tri[ti++] = i2; tri[ti++] = i1; tri[ti++] = i1; tri[ti++] = i2; tri[ti++] = i3; }
                        else { tri[ti++] = i0; tri[ti++] = i1; tri[ti++] = i2; tri[ti++] = i1; tri[ti++] = i3; tri[ti++] = i2; }
                    }
                Mesh m = meshes[s];
                m.Clear();
                m.vertices = v; m.colors = col; m.triangles = tri;
                m.RecalculateNormals();
                m.RecalculateBounds();
            }
        }

        public static Material Mat()
        {
            if (mat == null)
            {
                Shader sh = Shader.Find("Whisker Slope/Terrain");
                if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
                mat = new Material(sh);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                Tex(mat, 1f);
            }
            return mat;
        }

        static Material flat;
        /// Same textured meadow look for the flat road/side blocks (no vertex colours).
        public static Material FlatMat(Color tint)
        {
            Shader sh = Shader.Find("Whisker Slope/Terrain");
            if (sh == null) return null;
            Material m = new Material(sh);
            m.SetColor("_BaseColor", tint);
            Tex(m, 0f);
            return m;
        }

        static void Tex(Material m, float useVC)
        {
            Texture2D g = Resources.Load<Texture2D>("Art/Tex/MeadowGrass");
            Texture2D d = Resources.Load<Texture2D>("Art/Tex/MeadowMud");
            if (m.HasProperty("_Grass") && g != null) m.SetTexture("_Grass", g);
            if (m.HasProperty("_Mud") && d != null) m.SetTexture("_Mud", d);
            if (m.HasProperty("_UseVC")) m.SetFloat("_UseVC", useVC);
        }
    }
}
