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
            if (lv != null && !lv.isMenu)
            {
                finishObj = Art.SpawnFinish(lv.roadWidth);
                finishObj.transform.SetParent(transform, false);
                finishObj.transform.position = new Vector3(0f, 0f, lv.FinishZ);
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
            float zc = ch.z0 + L * 0.5f;
            AddBlock(ch, "blk_road", new Vector3(0f, -0.1f, zc), new Vector3(rw, 0.2f, L));
            AddBlock(ch, "blk_walk", new Vector3(-(rh + 2f), 0f, zc), new Vector3(4f, 0.3f, L));
            AddBlock(ch, "blk_walk", new Vector3(rh + 2f, 0f, zc), new Vector3(4f, 0.3f, L));
            AddBlock(ch, "blk_ground", new Vector3(0f, -0.5f, zc), new Vector3(90f, 0.6f, L));
            for (int d = 0; d < 3; d++)
                AddBlock(ch, "blk_dash", new Vector3(0f, 0.02f, ch.z0 + 4f + d * 8f), new Vector3(0.25f, 0.04f, 3f));

            tmp.Clear();
            ChunkLayout.BuildDressing(lv, idx, tmp);
            for (int i = 0; i < tmp.Count; i++) AddPlacement(ch, tmp[i], true);
            tmp.Clear();
            ChunkLayout.BuildObstacles(lv, idx, tmp);
            for (int i = 0; i < tmp.Count; i++) AddPlacement(ch, tmp[i], false);
            active.Add(ch);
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

        void AddPlacement(Chunk ch, Placement p, bool forceDecor)
        {
            ArtInfo info = Art.Info(p.kind);
            Obstacle o = Rent(p.kind);
            float sx = p.sx > 0f ? p.sx : 1f;
            float sz = p.sz > 0f ? p.sz : 1f;
            Vector3 pos = new Vector3(p.x, p.y, ch.z0 + p.z);
            Transform t = o.transform;
            t.position = pos;
            t.rotation = Quaternion.Euler(0f, p.yaw, 0f);
            Vector3 half = info.half;
            if (info.scalable) { t.localScale = new Vector3(sx, 1f, sz); half.x *= sx; half.z *= sz; }
            else t.localScale = Vector3.one;
            o.kind = (p.decor || forceDecor) ? ObstacleKind.Decor : info.type;
            o.collected = false;
            if (o.kind != ObstacleKind.Decor)
            {
                o.SetBox(new Vector3(p.x, p.y + info.cy, ch.z0 + p.z), half);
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
                case "blk_road": return Art.Block(key, Art.Rgb(78, 84, 106));
                case "blk_walk": return Art.Block(key, Art.Rgb(246, 249, 255));
                case "blk_ground": return Art.Block(key, Art.Rgb(224, 234, 250));
                case "blk_dash": return Art.Block(key, Art.Rgb(255, 245, 215));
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
            chunkPool.Push(c);
        }
    }
}
