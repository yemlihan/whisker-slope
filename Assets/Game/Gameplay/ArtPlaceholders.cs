using UnityEngine;

namespace WhiskerSlope.Gameplay
{
    public static partial class Art
    {
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        static void BuildPlaceholder(string kind, Transform t)
        {
            Color white = Rgb(250, 252, 255);
            switch (kind)
            {
                case ArtKind.Box:
                    Box(t, Rgb(205, 140, 70), V(0, 0.6f, 0), V(1.2f, 1.2f, 1.2f));
                    Box(t, Rgb(150, 98, 48), V(0, 1.22f, 0), V(1.3f, 0.1f, 1.3f));
                    break;
                case ArtKind.Car:
                    Box(t, Rgb(220, 60, 60), V(0, 0.6f, 0), V(2f, 0.8f, 4.4f));
                    Box(t, Rgb(150, 205, 235), V(0, 1.2f, -0.2f), V(1.7f, 0.6f, 2.2f));
                    Box(t, white, V(0, 1.54f, -0.2f), V(1.7f, 0.1f, 2.2f));
                    Box(t, Rgb(40, 40, 50), V(0, 0.25f, 1.4f), V(2.06f, 0.4f, 0.9f));
                    Box(t, Rgb(40, 40, 50), V(0, 0.25f, -1.4f), V(2.06f, 0.4f, 0.9f));
                    break;
                case ArtKind.Ramp:
                    BoxR(t, Rgb(60, 140, 235), V(0, 0.4f, 0), V(2.8f, 0.2f, 4.1f), V(-11.3f, 0, 0));
                    BoxR(t, white, V(0, 0.46f, 0), V(0.3f, 0.2f, 4.0f), V(-11.3f, 0, 0));
                    Box(t, Rgb(40, 90, 160), V(0, 0.12f, -0.9f), V(2.6f, 0.24f, 2.2f));
                    break;
                case "pad":
                    Box(t, Rgb(255, 196, 40), V(0, 0.06f, 0), V(2.2f, 0.12f, 3f));
                    Box(t, Rgb(255, 120, 30), V(0, 0.13f, -0.6f), V(1.4f, 0.04f, 0.5f));
                    Box(t, Rgb(255, 120, 30), V(0, 0.13f, 0.4f), V(1.4f, 0.04f, 0.5f));
                    break;
                case "ramp_marker":
                    Cone(t, Rgb(255, 214, 40), V(0, 3.2f, 0), V(0.9f, 0.7f, 0.5f), V(180f, 0, 0));
                    Cone(t, Rgb(255, 190, 30), V(0, 4.0f, 0), V(0.9f, 0.7f, 0.5f), V(180f, 0, 0));
                    Cone(t, Rgb(255, 160, 20), V(0, 4.8f, 0), V(0.9f, 0.7f, 0.5f), V(180f, 0, 0));
                    t.gameObject.AddComponent<RampMarkerBob>();
                    break;
                case ArtKind.Lamp:
                    Cyl(t, Rgb(60, 70, 90), V(0, 2.2f, 0), V(0.2f, 2.2f, 0.2f));
                    Sphere(t, Rgb(255, 225, 130), V(0, 4.5f, 0), V(0.55f, 0.55f, 0.55f));
                    break;
                case ArtKind.Tree:
                    Cyl(t, Rgb(110, 75, 45), V(0, 0.6f, 0), V(0.35f, 0.6f, 0.35f));
                    Cone(t, Rgb(40, 140, 80), V(0, 1.0f, 0), V(2.6f, 2.6f, 2.6f), Vector3.zero);
                    Cone(t, Rgb(50, 160, 90), V(0, 2.4f, 0), V(2.0f, 2.2f, 2.0f), Vector3.zero);
                    Cone(t, white, V(0, 3.9f, 0), V(0.8f, 0.9f, 0.8f), Vector3.zero);
                    break;
                case ArtKind.Bin:
                    Cyl(t, Rgb(80, 150, 120), V(0, 0.45f, 0), V(0.75f, 0.45f, 0.75f));
                    Cyl(t, Rgb(60, 110, 90), V(0, 0.93f, 0), V(0.85f, 0.05f, 0.85f));
                    break;
                case ArtKind.Hydrant:
                    Cyl(t, Rgb(230, 60, 50), V(0, 0.35f, 0), V(0.5f, 0.35f, 0.5f));
                    Sphere(t, Rgb(230, 60, 50), V(0, 0.75f, 0), V(0.5f, 0.4f, 0.5f));
                    Box(t, Rgb(200, 45, 40), V(0, 0.5f, 0), V(0.8f, 0.14f, 0.2f));
                    break;
                case ArtKind.Bench:
                    Box(t, Rgb(150, 100, 60), V(0, 0.5f, 0), V(2f, 0.12f, 0.7f));
                    Box(t, Rgb(150, 100, 60), V(0, 0.85f, -0.3f), V(2f, 0.5f, 0.1f));
                    Box(t, Rgb(50, 55, 70), V(-0.85f, 0.25f, 0), V(0.1f, 0.5f, 0.6f));
                    Box(t, Rgb(50, 55, 70), V(0.85f, 0.25f, 0), V(0.1f, 0.5f, 0.6f));
                    Box(t, white, V(0, 0.58f, 0), V(2.0f, 0.06f, 0.72f));
                    break;
                case ArtKind.Bridge:
                    Box(t, Rgb(70, 70, 85), V(-1.45f, 1.1f, 0), V(0.25f, 2.2f, 0.25f));
                    Box(t, Rgb(70, 70, 85), V(1.45f, 1.1f, 0), V(0.25f, 2.2f, 0.25f));
                    Box(t, Rgb(255, 200, 40), V(0, 1.4f, 0), V(3.2f, 1.0f, 0.5f));
                    Box(t, Rgb(40, 40, 50), V(-0.8f, 1.4f, 0), V(0.5f, 1.02f, 0.52f));
                    Box(t, Rgb(40, 40, 50), V(0.8f, 1.4f, 0), V(0.5f, 1.02f, 0.52f));
                    Box(t, white, V(0, 1.93f, 0), V(3.3f, 0.1f, 0.55f));
                    break;
                case ArtKind.Barrier:
                    Box(t, Rgb(255, 130, 40), V(0, 0.4f, 0), V(2.4f, 0.8f, 0.4f));
                    Box(t, white, V(0, 0.5f, 0), V(2.42f, 0.18f, 0.42f));
                    break;
                case ArtKind.Wall:
                    Box(t, Rgb(140, 110, 200), V(0, 0.8f, 0), V(1f, 1.6f, 1f));
                    Box(t, white, V(0, 1.63f, 0), V(1.02f, 0.1f, 1.02f));
                    break;
                case ArtKind.Coin:
                    CylR(t, Rgb(255, 205, 40), V(0, 0, 0), V(0.55f, 0.06f, 0.55f), V(0, 0, 90f));
                    break;
                case ArtKind.BuildingA: BuildBuilding(t, Rgb(245, 150, 120), 10f); break;
                case ArtKind.BuildingB: BuildBuilding(t, Rgb(90, 190, 190), 14f); break;
                case ArtKind.BuildingC: BuildBuilding(t, Rgb(250, 215, 110), 8f); break;
                default:
                    Box(t, Rgb(200, 200, 200), V(0, 0.5f, 0), V(1, 1, 1));
                    break;
            }
        }

        static void BuildBuilding(Transform t, Color c, float h)
        {
            Color win = Rgb(255, 238, 170);
            Box(t, c, V(0, h * 0.5f, 0), V(11f, h, 8f));
            Box(t, Rgb(250, 252, 255), V(0, h + 0.25f, 0), V(11.4f, 0.5f, 8.4f));
            for (float y = 2.5f; y < h - 1.5f; y += 4f)
                Box(t, win, V(0, y, 4.03f), V(9.5f, 1.2f, 0.08f));
            Box(t, Rgb(110, 70, 60), V(0, 1.0f, 4.05f), V(1.6f, 2.0f, 0.1f));
        }

        /// Checkered finish gate across the road (placeholder). Origin at road center on the finish line.
        public static GameObject SpawnFinish(float roadWidth)
        {
            ArtRegistry reg = Registry;
            GameObject prefab = reg != null ? reg.FindProp(ArtKind.Finish) : null;
            if (prefab != null)
            {
                GameObject g = Object.Instantiate(prefab);
                g.name = "finish";
                return g;
            }
            GameObject fm = SpawnRampModel("Finish");
            if (fm != null)
            {
                float fw = roadWidth + 1f;
                fm.name = "finish";
                fm.transform.localScale = new Vector3(fw, Mathf.Clamp(fw * 0.62f, 5f, 7.5f), 0.6f);
                GameObject holder = new GameObject("finish");
                fm.transform.SetParent(holder.transform, false);
                return holder;
            }
            GameObject root = new GameObject("finish");
            Transform t = root.transform;
            float w = roadWidth + 1f;
            Color dark = Rgb(30, 30, 40);
            Color light = Rgb(250, 250, 250);
            Box(t, Rgb(230, 70, 70), V(-w * 0.5f, 3f, 0), V(0.6f, 6f, 0.6f));
            Box(t, Rgb(230, 70, 70), V(w * 0.5f, 3f, 0), V(0.6f, 6f, 0.6f));
            int cols = Mathf.Max(2, Mathf.RoundToInt(w));
            float cw = w / cols;
            for (int row = 0; row < 2; row++)
            {
                for (int col = 0; col < cols; col++)
                {
                    bool d = ((row + col) % 2) == 0;
                    Box(t, d ? dark : light, V(-w * 0.5f + cw * (col + 0.5f), 5.2f + row * 0.6f, 0), V(cw, 0.6f, 0.3f));
                }
            }
            // checkered strip on the ground
            for (int col = 0; col < cols; col++)
                Box(t, (col % 2 == 0) ? dark : light, V(-w * 0.5f + cw * (col + 0.5f), 0.03f, 0), V(cw, 0.04f, 1.2f));
            return root;
        }
    }
}
