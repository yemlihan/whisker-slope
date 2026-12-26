using System.Collections.Generic;
using UnityEngine;
using WhiskerSlope.Track;

namespace WhiskerSlope.Gameplay
{
    public enum ChunkPattern
    {
        Empty, BoxesScattered, CarsParked, RampWithCoins, LowBridge, JumpBarrier, Zigzag, CoinLine, CoinArc, NarrowPassage,
        RampAtEnd,   // big launch ramp at the end of the chunk (leads over a gap)
        BoostPad     // flat pad beside the line: speed only, no launch
    }

    public enum SegKind : byte { Slope, Gap, Room }

    /// One 24 m chunk of the course: shape (slope / gap / room) plus what is placed on it.
    public struct CourseChunk
    {
        public SegKind kind;
        public float slope;     // dy/dz, negative = downhill
        public float gapM;      // void length at the start of the chunk (0 = none)
        public float dy;        // height step applied where the solid part starts (landing height change)
        public ChunkPattern pat;
    }

    public class LevelData
    {
        public int index;
        public float lengthM;          // z of the finish line
        public float baseSpeed;        // m/s at start of the level
        public float roadWidth;
        public int seed;
        public int difficulty;         // 0..3
        public bool isMenu;
        public ChunkPattern[] chunks;  // last entry is the empty run-out chunk after the finish line
        public int totalCoins;         // number of coin pickups in the level

        // ---- course shape (one entry per chunk; null arrays = flat ground) ----
        public SegKind[] kinds;
        public float[] slopes, gaps, h0, fall;
        public float[] cx0, cdx;      // lateral centre of the road at chunk start / its shift over the chunk

        public const float Void = -9999f;
        public float FinishZ { get { return lengthM; } }

        int Idx(float z)
        {
            int n = slopes != null ? slopes.Length : 0;
            if (n == 0) return 0;
            int i = Mathf.FloorToInt(z / ChunkLayout.ChunkLen);
            return Mathf.Clamp(i, 0, n - 1);
        }

        public SegKind KindAt(int i) { return kinds == null ? SegKind.Slope : kinds[Mathf.Clamp(i, 0, kinds.Length - 1)]; }
        public float SlopeOfChunk(int i) { return slopes == null ? 0f : slopes[Mathf.Clamp(i, 0, slopes.Length - 1)]; }
        public float GapOfChunk(int i) { return gaps == null ? 0f : gaps[Mathf.Clamp(i, 0, gaps.Length - 1)]; }
        public float H0OfChunk(int i) { return h0 == null ? 0f : h0[Mathf.Clamp(i, 0, h0.Length - 1)]; }

        /// Absolute ground height at z, or Void inside a gap.
        public float GroundAt(float z)
        {
            if (slopes == null) return 0f;
            int i = Idx(z);
            float local = z - i * ChunkLayout.ChunkLen;
            if (z >= 0f && local < gaps[i]) return Void;
            return h0[i] + slopes[i] * (local - gaps[i]);
        }

        /// Ground height, or the landing height of the chunk when z is inside a gap (for placing scenery).
        public float SurfaceAt(float z)
        {
            float g = GroundAt(z);
            return g <= Void + 1f ? H0OfChunk(Idx(z)) : g;
        }

        /// Lateral centre line of the road (curves).
        public float CenterAt(float z)
        {
            if (cx0 == null) return 0f;
            int i = Idx(z);
            float local = Mathf.Clamp(z - i * ChunkLayout.ChunkLen, 0f, ChunkLayout.ChunkLen);
            return cx0[i] + cdx[i] * (local / ChunkLayout.ChunkLen);
        }

        /// Heading of the road in degrees (0 = straight ahead).
        public float YawAt(float z)
        {
            if (cdx == null) return 0f;
            return Mathf.Atan2(cdx[Idx(z)], ChunkLayout.ChunkLen) * Mathf.Rad2Deg;
        }

        /// Bends on free stretches of plain ground; ramps, gaps, rooms and pads stay straight.
        public void ApplyCurves(System.Random rng, double chance)
        {
            int n = slopes.Length;
            cx0 = new float[n]; cdx = new float[n];
            float sign = rng.Next(2) == 0 ? 1f : -1f;
            int c = 2;
            while (c < n - 2)
            {
                if (!Free(c)) { c++; continue; }
                int e = c;
                while (e + 1 < n - 2 && Free(e + 1)) e++;
                int len = e - c + 1;
                if (len >= 4 && rng.NextDouble() < chance)
                {
                    int m = Mathf.Min(len, 6);
                    int s0 = c + (len - m) / 2;
                    for (int k = 0; k < m; k++) cdx[s0 + k] = sign * 9f * Mathf.Sin(Mathf.PI * (k + 0.5f) / m);
                    sign = -sign;
                }
                c = e + 1;
            }
            float x = 0f;
            for (int i = 0; i < n; i++) { cx0[i] = x; x += cdx[i]; }
        }

        bool Free(int j)
        {
            ChunkPattern pt = chunks[j];
            if (kinds[j] != SegKind.Slope || gaps[j] > 0f) return false;
            if (pt == ChunkPattern.RampWithCoins || pt == ChunkPattern.RampAtEnd || pt == ChunkPattern.BoostPad) return false;
            if (j + 1 < chunks.Length && (chunks[j + 1] == ChunkPattern.RampAtEnd || gaps[j + 1] > 0f)) return false;
            return true;
        }

        public float SlopeAt(float z) { return slopes == null ? 0f : slopes[Idx(z)]; }

        /// Below this height inside a gap the cat has fallen.
        public float FallY(float z) { return fall == null ? -50f : fall[Idx(z)]; }

        /// A solid, non-gap z at least 'back' metres before z (used when continuing after a crash).
        public float SafeZ(float z, float back)
        {
            if (slopes == null) return Mathf.Max(0f, z - back);
            int i = Idx(Mathf.Max(0f, z - back));
            while (i > 0 && (kinds[i] != SegKind.Slope || gaps[i] > 0f)) i--;
            return i * ChunkLayout.ChunkLen + 2f;
        }

        public void BuildCourse(List<CourseChunk> list)
        {
            int n = list.Count;
            chunks = new ChunkPattern[n];
            kinds = new SegKind[n];
            slopes = new float[n];
            gaps = new float[n];
            h0 = new float[n];
            fall = new float[n];
            float L = ChunkLayout.ChunkLen;
            float h = 0f;
            for (int i = 0; i < n; i++)
            {
                CourseChunk c = list[i];
                chunks[i] = c.pat;
                kinds[i] = c.kind;
                slopes[i] = c.slope;
                gaps[i] = c.gapM;
                float landing = h + c.dy;
                h0[i] = landing;
                fall[i] = c.gapM > 0f ? Mathf.Min(h, landing) - 2.5f : -9999f;
                h = landing + c.slope * (L - c.gapM);
            }
        }
    }

    public static class LevelCatalog
    {
        public const int Count = 20;
        static LevelData[] cache = new LevelData[Count];
        static LevelData menu;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cache = new LevelData[Count]; menu = null; }

        public static LevelData Get(int i)
        {
            i = Mathf.Clamp(i, 0, Count - 1);
            if (cache[i] == null) cache[i] = Build(i);
            return cache[i];
        }

        public static string NameKey(int i) { return "game.level_name." + Mathf.Clamp(i, 0, Count - 1); }
        public static int World(int i) { int w = Mathf.Clamp(i / 10, 0, 3); return w == 0 ? 1 : (w == 1 ? 0 : w); }   // a new world every 10 levels; the first 10 levels use the bright summer mountain art, then the city (art ids: 0 city, 1 summer mountain, 2 snow mountain, 3 bathroom/sewer/seaside); art for 1+ comes later
        public static bool IsHard(int i) { return i == 9 || i == 14 || i == 19; }

        public static LevelData Menu
        {
            get
            {
                if (menu == null)
                {
                    menu = new LevelData();
                    menu.index = -1;
                    menu.isMenu = true;
                    menu.lengthM = 40 * ChunkLayout.ChunkLen;
                    menu.baseSpeed = 0f;
                    menu.roadWidth = 18f;
                    menu.seed = 99;
                    menu.difficulty = 0;
                    var flat = new List<CourseChunk>();
                    for (int k = 0; k < 41; k++) { CourseChunk c = new CourseChunk(); c.pat = ChunkPattern.Empty; flat.Add(c); }
                    menu.BuildCourse(flat);
                    menu.totalCoins = 0;
                }
                return menu;
            }
        }

        static int Diff(int i)
        {
            if (i < 10) return 0;            // first 10 levels: gentle, so new players fall in love with the game
            if (IsHard(i)) return 3;
            if (i < 15) return 1;
            if (i < 10) return 1;
            return 2;
        }

        // ---------- course building blocks ----------
        static void Add(List<CourseChunk> l, SegKind kind, float slope, ChunkPattern pat, float gapM, float dy)
        {
            CourseChunk c;
            c.kind = kind; c.slope = slope; c.pat = pat; c.gapM = gapM; c.dy = dy;
            l.Add(c);
        }

        static ChunkPattern Pick(System.Random rng, List<ChunkPattern> allowed)
        {
            return allowed[rng.Next(allowed.Count)];
        }

        /// n chunks of ground with obstacles to dodge.
        static void Run(List<CourseChunk> l, System.Random rng, List<ChunkPattern> allowed, int n, float slope, double breath)
        {
            for (int k = 0; k < n; k++)
            {
                ChunkPattern p;
                if (rng.NextDouble() < breath) p = rng.NextDouble() < 0.55 ? ChunkPattern.Empty : (rng.Next(2) == 0 ? ChunkPattern.CoinLine : ChunkPattern.CoinArc);
                else p = Pick(rng, allowed);
                Add(l, SegKind.Slope, slope, p, 0f, 0f);
            }
        }

        /// Flat stretch where speed drains: the ramp at the end is the only way to get it back.
        static void Valley(List<CourseChunk> l, System.Random rng, List<ChunkPattern> allowed, int n, double breath)
        {
            for (int k = 0; k < n; k++)
            {
                double r = rng.NextDouble();
                ChunkPattern p = r < 0.4 ? ChunkPattern.Empty : (r < 0.8 ? ChunkPattern.CoinLine : Pick(rng, allowed));
                Add(l, SegKind.Slope, 0.0f, p, 0f, 0f);
            }
        }

        static void BoostRamp(List<CourseChunk> l) { Add(l, SegKind.Slope, -0.06f, ChunkPattern.RampWithCoins, 0f, 0f); }

        /// Ramp, then through a window into a room and out of the back window onto the street below.
        static void WindowSet(List<CourseChunk> l, System.Random rng, List<ChunkPattern> allowed, int rooms, float gapIn, float gapOut, float dropOut)
        {
            Add(l, SegKind.Slope, -0.04f, ChunkPattern.RampAtEnd, 0f, 0f);
            Add(l, SegKind.Room, -0.02f, ChunkPattern.CoinLine, gapIn, 0f);
            for (int k = 1; k < rooms; k++)
                Add(l, SegKind.Room, -0.02f, ChunkPattern.CoinLine, 0f, 0f);   // rooms stay clear: nothing to crash into inside
            Add(l, SegKind.Gap, -0.30f, ChunkPattern.Empty, gapOut, -dropOut);
        }

        static LevelData Build(int i)
        {
            LevelData lv = new LevelData();
            lv.index = i;
            lv.seed = i;
            lv.difficulty = Diff(i);
            float t = i / 19f;
            lv.baseSpeed = Mathf.Lerp(16f, 22f, t) + (i < 5 ? (5 - i) * 0.8f : 0f);
            lv.roadWidth = Mathf.Lerp(11f, 9f, t);
            if (World(i) == 1) lv.roadWidth = Mathf.Lerp(20f, 17f, t);      // open mountain meadow: wide free-roam slope

            System.Random rng = new System.Random(i * 7919 + 17);
            List<ChunkPattern> allowed = new List<ChunkPattern>();
            allowed.Add(ChunkPattern.BoxesScattered);
            if (i >= 1) allowed.Add(ChunkPattern.CarsParked);
            if (i >= 3) allowed.Add(ChunkPattern.Zigzag);
            if (i >= 5) allowed.Add(ChunkPattern.NarrowPassage);
            if (lv.difficulty >= 2) allowed.Add(ChunkPattern.CarsParked);

            double breath = i < 5 ? 0.8 : (lv.difficulty == 3 ? 0.5 : 0.7);
            int target = Mathf.CeilToInt((30f + 3f * i) * 22f / ChunkLayout.ChunkLen);   // seconds x typical m/s
            List<CourseChunk> c = new List<CourseChunk>(target + 16);

            // steep start: the cat is released at the top of the slope and gathers speed
            Add(c, SegKind.Slope, -0.30f, ChunkPattern.Empty, 0f, 0f);
            Add(c, SegKind.Slope, -0.26f, ChunkPattern.CoinLine, 0f, 0f);
            Add(c, SegKind.Slope, -0.20f, ChunkPattern.BoxesScattered, 0f, 0f);

            int stanza = 0;
            while (c.Count < target)
            {
                bool special = i >= 2 && (World(i) == 1 ? stanza % 3 == 1 : stanza % 4 == 3);   // forest: a ravine jump from the second section on
                bool window = special && World(i) == 0;     // house windows only make sense in the city world
                bool ravine = special && World(i) == 1;     // forest: ramp, then a long jump over a ravine
                if (ravine)
                {
                    Valley(c, rng, allowed, 1, breath);
                    Add(c, SegKind.Slope, -0.04f, ChunkPattern.RampAtEnd, 0f, 0f);
                    Add(c, SegKind.Gap, -0.30f, ChunkPattern.Empty, Mathf.Lerp(9f, 13f, t), -(3f + rng.Next(2)));
                    Run(c, rng, allowed, 2, -0.16f, breath);
                }
                else if (window)
                {
                    Valley(c, rng, allowed, 1, breath);
                    float gapIn = Mathf.Lerp(12f, 20f, t);
                    WindowSet(c, rng, allowed, 1 + (i >= 8 ? 1 : 0), gapIn, 0f, 3f + rng.Next(2));   // exit: no void, just a drop-off ledge (a void let the cat slam into the far wall and die)
                    Run(c, rng, allowed, 2, -0.16f, breath);
                }
                else
                {
                    // long downhill, one pad now and then, a flat valley, then a single ramp
                    Run(c, rng, allowed, 3 + rng.Next(2), -0.16f, breath);
                    if (i >= 1 && rng.NextDouble() < (i < 8 ? 0.7 : 0.4)) Add(c, SegKind.Slope, -0.04f, ChunkPattern.BoostPad, 0f, 0f);
                    Valley(c, rng, allowed, i < 6 ? 1 : 2, breath);
                    BoostRamp(c);
                    Run(c, rng, allowed, 2, -0.16f, breath);
                }
                stanza++;
            }
            // last stretch + the empty run-out chunk after the finish line
            Add(c, SegKind.Slope, -0.10f, ChunkPattern.CoinLine, 0f, 0f);
            Add(c, SegKind.Slope, -0.05f, ChunkPattern.Empty, 0f, 0f);
            // breathing room: never more than two obstacle chunks in a row (long dodge-chains killed runs around 80-85%)
            int streak = 0;
            for (int k = 3; k < c.Count - 2; k++)
            {
                ChunkPattern cp = c[k].pat;
                bool obs = cp == ChunkPattern.BoxesScattered || cp == ChunkPattern.CarsParked || cp == ChunkPattern.Zigzag || cp == ChunkPattern.NarrowPassage;
                if (!obs || c[k].kind != SegKind.Slope) { streak = 0; continue; }
                if (++streak > 2) { CourseChunk cc = c[k]; cc.pat = ChunkPattern.CoinLine; c[k] = cc; streak = 0; }
            }
            int main = c.Count - 1;
            lv.lengthM = main * ChunkLayout.ChunkLen;
            lv.BuildCourse(c);
            lv.ApplyCurves(rng, i == 0 ? 0.6 : 0.75);
            lv.totalCoins = ChunkLayout.CountCoins(lv);
            return lv;
        }
    }
}
