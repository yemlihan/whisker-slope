using System.Collections.Generic;
using UnityEngine;
using WhiskerSlope.Gameplay;

namespace WhiskerSlope.Track
{
    public struct Placement
    {
        public string kind;
        public float x, y, z, yaw, sx, sz;
        public bool decor;
    }

    /// Pure, deterministic description of what lives in each 24 m chunk (no GameObjects).
    public static class ChunkLayout
    {
        public const float ChunkLen = 24f;
        static readonly List<Placement> countBuf = new List<Placement>(64);
        static readonly string[] lowKinds = { "bin", "hydrant", "bench" };

        static void Add(List<Placement> l, string kind, float x, float z, float y, float sx, float sz, float yaw, bool decor)
        {
            Placement p;
            p.kind = kind; p.x = x; p.y = y; p.z = z; p.yaw = yaw; p.sx = sx; p.sz = sz; p.decor = decor;
            l.Add(p);
        }
        static void Obj(List<Placement> l, string kind, float x, float z)
        {
            Add(l, kind, x, z, 0f, 1f, 1f, 0f, false);
        }
        static void Coin(List<Placement> l, float x, float z, float y)
        {
            Add(l, "coin", x, z, y, 1f, 1f, 0f, false);
        }
        static float R(System.Random r, float a, float b) { return a + (float)r.NextDouble() * (b - a); }

        public static int CountCoins(LevelData lv)
        {
            int n = 0;
            for (int c = 0; c < lv.chunks.Length; c++)
            {
                countBuf.Clear();
                BuildObstacles(lv, c, countBuf);
                for (int k = 0; k < countBuf.Count; k++) if (countBuf[k].kind == "coin") n++;
            }
            return n;
        }

        /// Coins along the (fixed) arc of a ramp jump: collectable going up, at the top and coming down.
        static void FlightCoins(LevelData lv, int idx, List<Placement> l)
        {
            float L = ChunkLen;
            for (int r = Mathf.Max(0, idx - 2); r <= idx; r++)
            {
                ChunkPattern pt = lv.chunks[r];
                if (pt != ChunkPattern.RampWithCoins && pt != ChunkPattern.RampAtEnd) continue;
                bool end = pt == ChunkPattern.RampAtEnd;
                System.Random rng = new System.Random(lv.seed * 100003 + r * 7919 + 11);
                float hw = lv.roadWidth * 0.5f - 0.8f;
                float rx = end ? R(rng, -hw * 0.4f, hw * 0.4f) : R(rng, -hw * 0.5f, hw * 0.5f);
                float zL = r * L + (end ? 19.2f : 6f) + 1.4f;
                float y0 = lv.SurfaceAt(zL) + 0.7f;
                float g = PlayerController.Gravity, vy = PlayerController.RampLaunchVy, vz = PlayerController.RampFlightSpeed;
                float T = 2f * vy / g;
                for (float t = 0.16f; t < T - 0.1f; t += 0.16f)
                {
                    float za = zL + vz * t;
                    if (za < idx * L || za >= (idx + 1) * L) continue;
                    float ya = y0 + vy * t - 0.5f * g * t * t;
                    float rel = ya - lv.SurfaceAt(za);
                    if (rel < 0.6f) continue;
                    Add(l, "coin", rx, za - idx * L, rel, 1f, 1f, 0f, false);
                }
            }
        }

        public static void BuildObstacles(LevelData lv, int idx, List<Placement> l)
        {
            if (lv == null || lv.chunks == null || idx < 0 || idx >= lv.chunks.Length) return;
            int start = l.Count;
            ChunkPattern pat = lv.chunks[idx];
            System.Random rng = new System.Random(lv.seed * 100003 + idx * 7919 + 11);
            float W = lv.roadWidth;
            float hw = W * 0.5f - 0.8f;
            int d = lv.difficulty;

            switch (pat)
            {
                case ChunkPattern.BoxesScattered:
                {
                    int n = d >= 3 ? 3 : (d >= 2 ? 2 : 1);
                    float step = 17f / n;
                    for (int k = 0; k < n; k++)
                    {
                        float z = 4f + k * step + R(rng, 0f, step * 0.4f);
                        float x = R(rng, -hw, hw);
                        string kind = "box";
                        Obj(l, kind, x, z);
                        if (k % 2 == 0)
                        {
                            float cx = Mathf.Clamp(-Mathf.Sign(x) * R(rng, 1.5f, hw), -hw, hw);
                            Coin(l, cx, z, 1f);
                        }
                    }
                    break;
                }
                case ChunkPattern.CarsParked:
                {
                    float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                    for (int k = 0; k < 3; k++)
                    {
                        float x = side * R(rng, hw * 0.35f, hw - 0.9f);
                        Obj(l, "car", x, 5f + k * 7f);
                        side = -side;
                    }
                    Coin(l, 0f, 8.5f, 1f);
                    Coin(l, 0f, 15.5f, 1f);
                    break;
                }
                case ChunkPattern.RampWithCoins:
                {
                    float rx = R(rng, -hw * 0.5f, hw * 0.5f);
                    float rs = 1.7f;                                   // wide ramp: easy to steer onto
                    Add(l, "ramp", rx, 6f, 0f, rs, 1f, 0f, false);
                    break;
                }
                case ChunkPattern.RampAtEnd:
                {
                    float rx = R(rng, -hw * 0.4f, hw * 0.4f);
                    Add(l, "ramp", rx, 19.2f, 0f, 2.0f, 1f, 0f, false);
                    for (float zz = 3f; zz < 17f; zz += 3.2f) Coin(l, rx, zz, 0.7f);
                    break;
                }
                case ChunkPattern.BoostPad:
                {
                    float px = R(rng, -hw * 0.7f, hw * 0.7f);
                    Add(l, "pad", px, 11f, 0f, 1f, 1f, 0f, false);
                    for (float zz = 3f; zz < 9f; zz += 2.2f) Coin(l, px, zz, 0.7f);
                    break;
                }
                case ChunkPattern.LowBridge:
                {
                    int n = d >= 2 ? 2 : 1;
                    for (int k = 0; k < n; k++)
                    {
                        float bz = 12f + k * 8f;
                        float x = R(rng, -hw + 1.8f, hw - 1.8f);
                        Obj(l, "bridge", x, bz);
                        Coin(l, x, bz - 1.5f, 0.55f);
                        Coin(l, x, bz, 0.55f);
                        Coin(l, x, bz + 1.5f, 0.55f);
                    }
                    break;
                }
                case ChunkPattern.JumpBarrier:
                {
                    int n = d >= 2 ? 2 : 1;
                    for (int k = 0; k < n; k++)
                    {
                        float bz = 12f + k * 7f;
                        Add(l, "barrier", 0f, bz, 0f, W / 2.4f, 1f, 0f, false);
                        Coin(l, 0f, bz - 1.5f, 1.3f);
                        Coin(l, 0f, bz, 1.8f);
                        Coin(l, 0f, bz + 1.5f, 1.3f);
                    }
                    break;
                }
                case ChunkPattern.Zigzag:
                {
                    int n = d >= 2 ? 4 : 3;
                    float sp = d >= 2 ? 6f : 8f;
                    float z0 = d >= 2 ? 3.5f : 4f;
                    float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                    for (int k = 0; k < n; k++)
                    {
                        float width = 0.55f * W;
                        float wcx = side * (W * 0.5f - width * 0.5f);
                        float z = z0 + k * sp;
                        Add(l, "wall", wcx, z, 0f, width, 1.2f, 0f, false);
                        Coin(l, -side * W * 0.275f, z, 1f);
                        side = -side;
                    }
                    break;
                }
                case ChunkPattern.CoinLine:
                {
                    float cx = R(rng, -hw * 0.6f, hw * 0.6f);
                    float amp = R(rng, 0.5f, 2f);
                    for (int k = 0; k < 9; k++)
                    {
                        float x = Mathf.Clamp(cx + amp * Mathf.Sin(k * 0.7f), -hw, hw);
                        Coin(l, x, 2.5f + k * 2.4f, 1f);
                    }
                    break;
                }
                case ChunkPattern.CoinArc:
                {
                    float x = R(rng, -hw * 0.5f, hw * 0.5f);
                    Coin(l, x, 3f, 1f);
                    float stepZ = Mathf.Max(1.6f, lv.baseSpeed * 0.115f);
                    for (int k = 0; k <= 6; k++)
                    {
                        float y = 1f + 1.5f * Mathf.Sin(Mathf.PI * k / 6f);
                        Coin(l, Mathf.Clamp(x + 1.6f * Mathf.Sin(Mathf.PI * k / 3f), -hw, hw), 6f + k * stepZ, y);   // wavy line on the ground
                    }
                    break;
                }
                case ChunkPattern.NarrowPassage:
                {
                    float gap = d >= 2 ? 3f : 3.4f;
                    float gx = R(rng, -hw * 0.4f, hw * 0.4f);
                    float leftEdge = -W * 0.5f;
                    float rightEdge = W * 0.5f;
                    float wl = (gx - gap * 0.5f) - leftEdge;
                    float wr = rightEdge - (gx + gap * 0.5f);
                    if (wl > 0.2f) Add(l, "wall", leftEdge + wl * 0.5f, 12f, 0f, wl, 16f, 0f, false);
                    if (wr > 0.2f) Add(l, "wall", rightEdge - wr * 0.5f, 12f, 0f, wr, 16f, 0f, false);
                    for (int k = 0; k < 7; k++) Coin(l, gx, 5f + k * 2.3f, 1f);
                    break;
                }
                default:
                    break;
            }

            // nothing floats over the void at the start of a gap chunk
            float gm = lv.GapOfChunk(idx);
            if (gm > 0f)
            {
                for (int k = l.Count - 1; k >= start; k--) if (l[k].z < gm + 0.5f) l.RemoveAt(k);
            }

            // coins lie on the ground; only the ramp's flight path keeps them in the air
            for (int k = start; k < l.Count; k++)
            {
                if (l[k].kind != "coin") continue;
                Placement q = l[k]; q.y = 0.8f; l[k] = q;
            }

            // fewer coins (each is worth more): keep every second one
            int ci = 0;
            for (int k = start; k < l.Count; k++)
            {
                if (l[k].kind != "coin") continue;
                if ((ci++ % 3) != 0) { l.RemoveAt(k); k--; }
            }

            FlightCoins(lv, idx, l);   // coins on the arc of a ramp jump that started in an earlier chunk
        }

        static readonly string[] buildings = { "building_a", "building_b", "building_c" };
        static readonly string[] sideProps = { "bench", "hydrant", "bin" };

        public static void BuildDressing(LevelData lv, int idx, List<Placement> l)
        {
            if (lv.KindAt(idx) == SegKind.Room) return;      // walls of the room, no street scenery
            System.Random rng = new System.Random(idx * 1013 + 5 + lv.seed * 17);
            float rh = lv.roadWidth * 0.5f;
            int w = LevelCatalog.World(lv.index);
            string[] wb = WorldArt.BuildingsOf(w), wt = WorldArt.TreesOf(w), wr = WorldArt.RocksOf(w), ws = WorldArt.SmallOf(w);
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                if (w == 0 || (wb == null && wr == null && ws == null))
                {
                    Add(l, "lamp", side * (rh + 0.8f), 6f, 0f, 1f, 1f, 0f, true);
                    Add(l, "lamp", side * (rh + 0.8f), 18f, 0f, 1f, 1f, 0f, true);
                    string tk = (wt != null && w == 0) ? wt[rng.Next(wt.Length)] : "tree";
                    if (rng.NextDouble() < 0.7) Add(l, tk, side * (rh + 3.0f), R(rng, 2f, 22f), 0f, 1f, 1f, 0f, true);
                    if (rng.NextDouble() < 0.4)
                        Add(l, sideProps[rng.Next(sideProps.Length)], side * (rh + 2f), R(rng, 2f, 22f), 0f, 1f, 1f, -side * 90f, true);
                    for (int k = 0; k < 2; k++)
                    {
                        if (lv.isMenu && idx < 2) break;      // home screen: no building next to the cat / camera, so the cat is never hidden
                        string b = wb != null ? wb[rng.Next(wb.Length)] : buildings[rng.Next(buildings.Length)];
                        float hz = wb != null ? 4f : Art.Info(b).half.z;
                        float x = side * (rh + 4f + hz + 0.2f);
                        Add(l, b, x, 6f + 12f * k, 0f, 1f, 1f, side < 0f ? 90f : -90f, true);
                    }
                    continue;
                }
                // mountain and bathroom worlds: rocks / trees / small props on both sides (summer mountain is dense and lush)
                bool lush = w == 1;
                if (wr != null)
                    for (int k = 0; k < (lush ? 3 : 2); k++)
                        Add(l, wr[rng.Next(wr.Length)], side * (rh + 4.5f + (float)rng.NextDouble() * (lush ? 9f : 3f)), 3f + (lush ? 8f : 12f) * k + R(rng, -2f, 2f), 0f, 1f, 1f, R(rng, 0f, 360f), true);
                if (wt != null)
                    for (int k = 0; k < (lush ? 6 : 2); k++)
                        if (rng.NextDouble() < (lush ? 0.9 : 0.8)) Add(l, wt[rng.Next(wt.Length)], side * (rh + 2.5f + (float)rng.NextDouble() * (lush ? 11f : 3f)), R(rng, 1f, 23f), 0f, 1f, 1f, R(rng, 0f, 360f), true);
                if (ws != null)
                    for (int k = 0; k < (lush ? 9 : 3); k++)
                        if (rng.NextDouble() < (w == 3 ? 0.9 : 0.8)) Add(l, ws[rng.Next(ws.Length)], side * (rh + (w == 3 ? 3f : 1.2f) + (float)rng.NextDouble() * (lush ? 6f : 2f)), R(rng, 1f, 23f), 0f, 1f, 1f, w == 3 ? -side * 90f : R(rng, 0f, 360f), true);
            }
        }
    }
}
