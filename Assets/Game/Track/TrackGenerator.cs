using System.Collections.Generic;
using UnityEngine;
using WhiskerSlope.Gameplay;

namespace WhiskerSlope.Track
{
    /// Chunk-based generator with pooling. Chunks are 24 m; spawns AheadM in front, recycles BehindM behind.
    public class TrackGenerator : MonoBehaviour
    {
        public const float AheadM = 150f;
        public const float BehindM = 45f;
        const float L = ChunkLayout.ChunkLen;

        class Chunk
        {
            public int index;
            public float z0;
            public readonly List<Obstacle> items = new List<Obstacle>(48);
            public readonly List<Obstacle> colliders = new List<Obstacle>(24);
            public GameObject[] hills;      // two terrain meshes (left / right), only used in the mountain worlds
            public Mesh[] hillMeshes;
        }

        LevelData lv;
        readonly List<Chunk> active = new List<Chunk>(16);
        readonly Stack<Chunk> chunkPool = new Stack<Chunk>();
        readonly Dictionary<string, Stack<Obstacle>> pools = new Dictionary<string, Stack<Obstacle>>();
        readonly List<Placement> tmp = new List<Placement>(64);
        GameObject finishObj;
        float spin;

        public LevelData Level { get { return lv; } }

        /// Resets everything (coins respawn) and builds the first chunks around z=0.
        public void Begin(LevelData level)
        {
            ClearAll();
            lv = level;
            WorldDressing.ApplyFog(lv != null ? LevelCatalog.World(lv.index) : 0);
            if (lv != null && !lv.isMenu)
            {
                finishObj = Art.SpawnFinish(lv.roadWidth);
                finishObj.transform.SetParent(transform, false);
                finishObj.transform.position = new Vector3(lv.CenterAt(lv.FinishZ), lv.SurfaceAt(lv.FinishZ), lv.FinishZ);
                finishObj.transform.rotation = Quaternion.Euler(0f, lv.YawAt(lv.FinishZ), 0f);
            }
            UpdateTrack(0f);
        }

        public void ClearAll()
        {
            for (int i = active.Count - 1; i >= 0; i--) Recycle(active[i]);
            active.Clear();
            if (finishObj != null) { Destroy(finishObj); finishObj = null; }
        }

        public void UpdateTrack(float focusZ)
        {
            if (lv == null) return;
            int lo = Mathf.FloorToInt((focusZ - BehindM) / L);
            int hi = Mathf.FloorToInt((focusZ + AheadM) / L);
            int maxIdx = lv.chunks.Length + 1;
            if (hi > maxIdx) hi = maxIdx;
            if (lo < -1) lo = -1;

            for (int i = active.Count - 1; i >= 0; i--)
            {
                Chunk c = active[i];
                if (c.index < lo || c.index > hi)
                {
                    Recycle(c);
                    active.RemoveAt(i);
                }
            }
            for (int idx = lo; idx <= hi; idx++)
            {
                if (!Has(idx)) BuildChunk(idx);
            }
            SpinCoins(focusZ);
        }

        bool Has(int idx)
        {
            for (int i = 0; i < active.Count; i++) if (active[i].index == idx) return true;
            return false;
        }

        void SpinCoins(float focusZ)
        {
            spin += Time.deltaTime * 200f;
            Quaternion q = Quaternion.Euler(0f, spin, 0f);
            for (int i = 0; i < active.Count; i++)
            {
                Chunk c = active[i];
                if (c.z0 > focusZ + 80f || c.z0 + L < focusZ - 20f) continue;
                List<Obstacle> col = c.colliders;
                for (int k = 0; k < col.Count; k++)
                {
                    Obstacle o = col[k];
                    if (o.kind == ObstacleKind.Coin && !o.collected) o.transform.rotation = q;
                }
            }
        }

        /// Fills res with active colliders overlapping the given box (bottom y = py).
        public void Query(float px, float py, float pz, float hw, float hd, float h, List<Obstacle> res)
        {
            res.Clear();
            float x0 = px - hw, x1 = px + hw, y0 = py, y1 = py + h, z0 = pz - hd, z1 = pz + hd;
            for (int i = 0; i < active.Count; i++)
            {
                Chunk c = active[i];
                if (c.z0 + L + 4f < pz || c.z0 - 4f > pz) continue;
                List<Obstacle> col = c.colliders;
                for (int k = 0; k < col.Count; k++)
                {
                    Obstacle o = col[k];
                    if (o.collected) continue;
                    if (x1 <= o.min.x || x0 >= o.max.x) continue;
                    if (z1 <= o.min.z || z0 >= o.max.z) continue;
                    if (y1 <= o.min.y || y0 >= o.max.y) continue;
                    res.Add(o);
                }
            }
        }

        static GameObject Meadow(GameObject g, Color tint)
        {
            Material m = Terrain.FlatMat(tint);
            if (m != null) g.GetComponent<MeshRenderer>().sharedMaterial = m;
            return g;
        }

        // ---------- building ----------
        void BuildChunk(int idx)
        {
            Chunk ch = chunkPool.Count > 0 ? chunkPool.Pop() : new Chunk();
            ch.index = idx;
            ch.z0 = idx * L;
            ch.items.Clear();
            ch.colliders.Clear();

            float rw = lv.roadWidth;
            float rh = rw * 0.5f;
            int ci = Mathf.Clamp(idx, 0, lv.chunks.Length - 1);
            float gapM = lv.GapOfChunk(ci);
            float slope = lv.SlopeOfChunk(ci);
            float h0 = lv.H0OfChunk(ci);
            float zs = ch.z0 + gapM;                 // start of the solid part
            float len = L - gapM;
            if (gapM > 0.5f && lv.KindAt(ci) != SegKind.Room)
                AddTilted(ch, "blk_pit", 0f, 90f, 1f, -13f, ch.z0, gapM, h0, h0);      // visual floor of the gap, so it reads as a ravine and not as empty sky
            if (len > 0.5f)
            {
                bool room = lv.KindAt(ci) == SegKind.Room;
                float hE = h0 + slope * len;
                AddTilted(ch, room ? "blk_floor" : (LevelCatalog.World(lv.index) == 1 ? "blk_walk1" : "blk_road"), 0f, rw, 0.2f, -0.1f, zs, len, h0, hE);
                if (!room)
                {
                    bool green = WhiskerSlope.Gameplay.LevelCatalog.World(lv.index) == 1;      // summer mountain: grass instead of snow
                    AddTilted(ch, green ? "blk_walk1" : "blk_walk", -(rh + 2f), 4f, green ? 0.2f : 0.3f, green ? -0.1f : 0f, zs, len, h0, hE);
                    AddTilted(ch, green ? "blk_walk1" : "blk_walk", rh + 2f, 4f, green ? 0.2f : 0.3f, green ? -0.1f : 0f, zs, len, h0, hE);
                    AddTilted(ch, green ? "blk_ground1" : "blk_ground", 0f, 90f, 0.6f, green ? -0.32f : -0.5f, zs, len, h0, hE);
                }
                else
                {
                    AddTilted(ch, "blk_wall", -(rh + 0.3f), 0.6f, 6f, 3f, zs, len, h0, hE);
                    AddTilted(ch, "blk_wall", rh + 0.3f, 0.6f, 6f, 3f, zs, len, h0, hE);
                    AddTilted(ch, "blk_ceiling", 0f, rw + 1.2f, 0.4f, 6.2f, zs, len, h0, hE);
                }
            }

            if (lv.KindAt(ci) == SegKind.Room)
            {
                if (gapM > 0.5f) WindowFrame(ch, zs, h0, rw);                                   // way in
                if (ci + 1 >= lv.chunks.Length || lv.KindAt(ci + 1) != SegKind.Room) WindowFrame(ch, ch.z0 + L, h0 + slope * len, rw);   // way out
            }

            tmp.Clear();
            ChunkLayout.BuildDressing(lv, idx, tmp);
            for (int i = 0; i < tmp.Count; i++) AddPlacement(ch, tmp[i], true);
            tmp.Clear();
            ChunkLayout.BuildObstacles(lv, idx, tmp);
            for (int i = 0; i < tmp.Count; i++) AddPlacement(ch, tmp[i], false);
            BuildHills(ch);
            active.Add(ch);
        }

        void BuildHills(Chunk ch)
        {
            int aw = LevelCatalog.World(lv.index);
            bool want = (aw == 1 || aw == 2) && lv.KindAt(Mathf.Clamp(ch.index, 0, lv.chunks.Length - 1)) != SegKind.Room;
            if (ch.hills != null) { ch.hills[0].SetActive(want); ch.hills[1].SetActive(want); }
            if (!want) return;
            if (ch.hills == null)
            {
                ch.hills = new GameObject[2];
                ch.hillMeshes = new Mesh[2];
                for (int i = 0; i < 2; i++)
                {
                    GameObject g = new GameObject("WS_Hills");
                    g.transform.SetParent(transform, false);
                    ch.hillMeshes[i] = new Mesh();
                    ch.hillMeshes[i].MarkDynamic();
                    g.AddComponent<MeshFilter>().sharedMesh = ch.hillMeshes[i];
                    MeshRenderer mr = g.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = Terrain.Mat();
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    ch.hills[i] = g;
                }
            }
            Terrain.Build(lv, aw, ch.z0, L, ch.hillMeshes);
            ch.hills[0].SetActive(true); ch.hills[1].SetActive(true);
        }

        /// A slab that follows the slope between heights hS and hE over [zStart, zStart+length].
        void AddTilted(Chunk ch, string key, float cx, float width, float thick, float yOff, float zStart, float length, float hS, float hE)
        {
            float dh = hE - hS;
            float len3 = Mathf.Sqrt(length * length + dh * dh);
            float ang = Mathf.Atan2(-dh, length) * Mathf.Rad2Deg;
            Obstacle o = Rent(key);
            Transform t = o.transform;
            float zm = zStart + length * 0.5f;
            t.position = new Vector3(lv.CenterAt(zm) + cx, (hS + hE) * 0.5f + yOff, zm);
            t.rotation = Quaternion.Euler(0f, lv.YawAt(zm), 0f) * Quaternion.Euler(ang, 0f, 0f);
            t.localScale = new Vector3(width, thick, len3);
            o.kind = ObstacleKind.Decor;
            o.collected = false;
            ch.items.Add(o);
        }

        /// A house wall with a window-shaped opening across the road, so the jump in/out reads as flying through a window.
        void WindowFrame(Chunk ch, float zz, float baseY, float rw)
        {
            float ow = Mathf.Max(6f, rw - 2f), oh = 4.4f, wallH = 6.2f, wt = 0.7f;
            float cx = lv.CenterAt(zz);
            float wl = (rw * 0.5f + 0.9f) - ow * 0.5f;
            AddBlock(ch, "blk_wall", new Vector3(cx - (ow * 0.5f + wl * 0.5f), baseY + wallH * 0.5f, zz), new Vector3(wl, wallH, wt));
            AddBlock(ch, "blk_wall", new Vector3(cx + (ow * 0.5f + wl * 0.5f), baseY + wallH * 0.5f, zz), new Vector3(wl, wallH, wt));
            AddBlock(ch, "blk_wall", new Vector3(cx, baseY + oh + (wallH - oh) * 0.5f, zz), new Vector3(ow, wallH - oh, wt));
            AddBlock(ch, "blk_trim", new Vector3(cx - ow * 0.5f, baseY + oh * 0.5f, zz), new Vector3(0.3f, oh, wt + 0.25f));
            AddBlock(ch, "blk_trim", new Vector3(cx + ow * 0.5f, baseY + oh * 0.5f, zz), new Vector3(0.3f, oh, wt + 0.25f));
            AddBlock(ch, "blk_trim", new Vector3(cx, baseY + oh, zz), new Vector3(ow + 0.6f, 0.3f, wt + 0.25f));
        }

        void AddBlock(Chunk ch, string key, Vector3 pos, Vector3 scale)
        {
            Obstacle o = Rent(key);
            Transform t = o.transform;
            t.position = pos;
            t.rotation = Quaternion.identity;
            t.localScale = scale;
            o.kind = ObstacleKind.Decor;
            o.collected = false;
            ch.items.Add(o);
        }

        bool wallRocks;
        float wallCellX, wallCellZ;
        void AddPlacement(Chunk ch, Placement p, bool forceDecor)
        {
            ArtInfo info = Art.Info(p.kind);
            float sx = p.sx > 0f ? p.sx : 1f;
            float sz = p.sz > 0f ? p.sz : 1f;
            // summer mountain: walls become rows of boulders; the wall itself stays as an invisible collider
            string[] mrocks = (p.kind == "wall" && LevelCatalog.World(lv.index) == 1) ? WorldArt.RocksOf(1) : null;
            if (mrocks != null)
            {
                if (sz < 3f) sx = Mathf.Min(sx, 6f);
                int nx = Mathf.Max(1, Mathf.RoundToInt(sx / 4.2f)), nz = Mathf.Max(1, Mathf.RoundToInt(sz / 4.2f));
                System.Random rr = new System.Random((int)(ch.z0 * 7f + p.z * 13f + p.x * 31f));
                for (int ix = 0; ix < nx; ix++)
                    for (int iz = 0; iz < nz; iz++)
                    {
                        Placement q;
                        q.kind = (rr.Next(3) == 0 && mrocks.Length > 4) ? mrocks[4] : mrocks[rr.Next(Mathf.Min(2, mrocks.Length))];
                        q.x = p.x - sx * 0.5f + (ix + 0.5f) * sx / nx;
                        q.z = p.z - sz * 0.5f + (iz + 0.5f) * sz / nz;
                        q.y = -0.5f; q.yaw = (float)rr.NextDouble() * 360f; q.sx = 1f; q.sz = 1f; q.decor = true;
                        wallCellX = sx / nx; wallCellZ = sz / nz;
                        wallRocks = true;
                        AddPlacement(ch, q, true);
                        wallRocks = false;
                    }
            }
            Obstacle o = Rent(mrocks != null ? "wall_inv" : (p.kind == "ramp" && LevelCatalog.World(lv.index) == 2) ? "ramp_w2" : p.kind);
            float gy = lv.SurfaceAt(ch.z0 + p.z);
            float wx = lv.CenterAt(ch.z0 + p.z) + p.x;
            Vector3 pos = new Vector3(wx, gy + p.y, ch.z0 + p.z);
            Transform t = o.transform;
            t.position = pos;
            float pitch = (p.kind == "coin" || p.kind == "ramp_marker") ? 0f : -Mathf.Atan(lv.SlopeAt(ch.z0 + p.z)) * Mathf.Rad2Deg;
            t.rotation = Quaternion.Euler(0f, lv.YawAt(ch.z0 + p.z), 0f) * Quaternion.Euler(pitch, 0f, 0f) * Quaternion.Euler(0f, p.yaw, 0f);
            Vector3 half = info.half;
            if (info.scalable) { t.localScale = new Vector3(sx, 1f, sz); half.x *= sx; half.z *= sz; }
            else t.localScale = Vector3.one;   // (the invisible rock wall carries no collider: every boulder gets its own, measured from its real mesh)
            o.kind = (p.decor || forceDecor || mrocks != null) ? ObstacleKind.Decor : info.type;
            if (!forceDecor && !p.decor && o.kind == ObstacleKind.Decor && (p.kind.StartsWith("ws_sn") || p.kind.StartsWith("wi_"))) { o.kind = ObstacleKind.Solid; half = new Vector3(0.5f, 0.5f, 0.5f); info.cy = 0.5f; }   // forest stumps are solid
            o.collected = false;
            if (wallRocks)
            {
                // exact collider: the boulder's real rendered bounds, trimmed a little so grazing a rock never kills
                Renderer[] rs = o.GetComponentsInChildren<Renderer>();
                bool any = false; Bounds bb = new Bounds();
                for (int ri = 0; ri < rs.Length; ri++) { if (!any) { bb = rs[ri].bounds; any = true; } else bb.Encapsulate(rs[ri].bounds); }
                if (any)
                {
                    // a boulder never sticks out of its own cell, so the gaps in the rock rows are the gaps the layout intended
                    float f = Mathf.Min(1f, wallCellX * 1.05f / Mathf.Max(0.1f, bb.size.x), wallCellZ * 1.05f / Mathf.Max(0.1f, bb.size.z));
                    if (f < 0.999f)
                    {
                        t.localScale = Vector3.one * f;
                        bb = new Bounds(); bool first = true;
                        for (int ri = 0; ri < rs.Length; ri++) { if (first) { bb = rs[ri].bounds; first = false; } else bb.Encapsulate(rs[ri].bounds); }
                    }
                    Vector3 ex = bb.extents; ex.x *= 0.78f; ex.z *= 0.78f; ex.y *= 0.9f;
                    o.kind = ObstacleKind.Solid;
                    o.SetBox(bb.center, ex);
                    ch.colliders.Add(o);
                }
            }
            else if (o.kind != ObstacleKind.Decor)
            {
                Vector3 bc = new Vector3(wx, gy + p.y + info.cy, ch.z0 + p.z);
                Vector3 bh = half;
                // solid / low / high things: the collider follows the model that is really drawn, so what you hit is what you see
                if (o.kind == ObstacleKind.Solid || o.kind == ObstacleKind.Low || o.kind == ObstacleKind.High)
                {
                    Renderer[] rs2 = o.GetComponentsInChildren<Renderer>();
                    bool any2 = false; Bounds b2 = new Bounds();
                    for (int ri = 0; ri < rs2.Length; ri++) { if (!rs2[ri].enabled) continue; if (!any2) { b2 = rs2[ri].bounds; any2 = true; } else b2.Encapsulate(rs2[ri].bounds); }
                    if (any2 && b2.size.x > 0.05f && b2.size.z > 0.05f)
                    {
                        bc = b2.center;
                        bh = new Vector3(b2.extents.x * 0.88f, b2.extents.y * 0.95f, b2.extents.z * 0.88f);
                    }
                }
                o.SetBox(bc, bh);
                ch.colliders.Add(o);
            }
            ch.items.Add(o);
        }

        // ---------- pooling ----------
        Obstacle Rent(string key)
        {
            Stack<Obstacle> st;
            if (!pools.TryGetValue(key, out st))
            {
                st = new Stack<Obstacle>();
                pools[key] = st;
            }
            Obstacle o = null;
            while (st.Count > 0 && o == null) o = st.Pop();
            if (o == null)
            {
                GameObject go = CreateObject(key);
                go.transform.SetParent(transform, false);
                o = go.GetComponent<Obstacle>();
                if (o == null) o = go.AddComponent<Obstacle>();
                o.key = key;
            }
            o.gameObject.SetActive(true);
            return o;
        }

        static GameObject CreateObject(string key)
        {
            switch (key)
            {
                case "wall_inv": return new GameObject("wall_inv");
                case "blk_pit": return Art.Block(key, Art.Rgb(78, 62, 50));
                case "blk_road": return Art.Block(key, Art.Rgb(78, 84, 106));
                case "blk_walk": return Art.Block(key, Art.Rgb(246, 249, 255));
                case "blk_ground": return Art.Block(key, Art.Rgb(224, 234, 250));
                case "blk_walk1": return Meadow(Art.Block(key, Art.Rgb(132, 186, 96)), new Color(1.0f, 1.0f, 0.92f));
                case "blk_ground1": return Meadow(Art.Block(key, Art.Rgb(86, 158, 78)), new Color(0.82f, 0.9f, 0.7f));
                case "blk_dash": return Art.Block(key, Art.Rgb(255, 245, 215));
                case "blk_floor": return Art.Block(key, Art.Rgb(196, 150, 104));
                case "blk_wall": return Art.Block(key, Art.Rgb(250, 236, 214));
                case "blk_trim": return Art.Block(key, Art.Rgb(120, 78, 44));
                case "blk_ceiling": return Art.Block(key, Art.Rgb(236, 224, 204));
                default: return Art.Spawn(key);
            }
        }

        void Recycle(Chunk c)
        {
            for (int i = 0; i < c.items.Count; i++)
            {
                Obstacle o = c.items[i];
                if (o == null) continue;
                o.gameObject.SetActive(false);
                Stack<Obstacle> st;
                if (!pools.TryGetValue(o.key, out st))
                {
                    st = new Stack<Obstacle>();
                    pools[o.key] = st;
                }
                st.Push(o);
            }
            c.items.Clear();
            c.colliders.Clear();
            if (c.hills != null) { c.hills[0].SetActive(false); c.hills[1].SetActive(false); }
            chunkPool.Push(c);
        }
    }
}
