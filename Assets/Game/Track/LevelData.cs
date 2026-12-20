using System.Collections.Generic;
using UnityEngine;
using WhiskerSlope.Track;

namespace WhiskerSlope.Gameplay
{
    public enum ChunkPattern
    {
        Empty, BoxesScattered, CarsParked, RampWithCoins, LowBridge, JumpBarrier, Zigzag, CoinLine, CoinArc, NarrowPassage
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

        public float FinishZ { get { return lengthM; } }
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
        public static int World(int i) { return 0; }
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
                    menu.roadWidth = 10f;
                    menu.seed = 99;
                    menu.difficulty = 0;
                    menu.chunks = new ChunkPattern[41];
                    menu.totalCoins = 0;
                }
                return menu;
            }
        }

        static int Diff(int i)
        {
            if (IsHard(i)) return 3;
            if (i < 5) return 0;
            if (i < 10) return 1;
            return 2;
        }

        static LevelData Build(int i)
        {
            LevelData lv = new LevelData();
            lv.index = i;
            lv.seed = i;
            lv.difficulty = Diff(i);
            float t = i / 19f;
            lv.baseSpeed = Mathf.Lerp(14f, 24f, t);
            lv.roadWidth = Mathf.Lerp(11f, 8.5f, t);
            int main = Mathf.CeilToInt((450f + 40f * i) / ChunkLayout.ChunkLen);
            lv.lengthM = main * ChunkLayout.ChunkLen;
            lv.chunks = new ChunkPattern[main + 1];

            System.Random rng = new System.Random(i * 7919 + 17);
            List<ChunkPattern> allowed = new List<ChunkPattern>();
            allowed.Add(ChunkPattern.BoxesScattered);
            if (i >= 1) allowed.Add(ChunkPattern.JumpBarrier);
            if (i >= 2) allowed.Add(ChunkPattern.LowBridge);
            if (i >= 3) allowed.Add(ChunkPattern.RampWithCoins);
            if (i >= 4) allowed.Add(ChunkPattern.CarsParked);
            if (i >= 5) allowed.Add(ChunkPattern.Zigzag);
            if (i >= 6) allowed.Add(ChunkPattern.NarrowPassage);
            if (lv.difficulty >= 2)
            {
                allowed.Add(ChunkPattern.BoxesScattered);
                if (i >= 5) allowed.Add(ChunkPattern.Zigzag);
            }

            ChunkPattern[] intro =
            {
                ChunkPattern.BoxesScattered, ChunkPattern.JumpBarrier, ChunkPattern.LowBridge,
                ChunkPattern.RampWithCoins, ChunkPattern.CoinArc
            };

            double breath = 0.3;
            if (i < 5) breath = 0.5;
            else if (lv.difficulty == 3) breath = 0.15;
            else if (i < 10) breath = 0.35;

            ChunkPattern prev = ChunkPattern.Empty;
            for (int c = 0; c < lv.chunks.Length; c++)
            {
                ChunkPattern p;
                if (c == 0 || c >= main) p = ChunkPattern.Empty;
                else if (c == 1) p = ChunkPattern.CoinLine;
                else if (prev == ChunkPattern.RampWithCoins) p = ChunkPattern.CoinLine;
                else if (i < 5 && c % 3 == 2) p = intro[i];
                else if (rng.NextDouble() < breath)
                {
                    int r = rng.Next(4);
                    if (r == 0) p = ChunkPattern.Empty;
                    else if (r == 3 && i >= 1) p = ChunkPattern.CoinArc;
                    else p = ChunkPattern.CoinLine;
                }
                else p = allowed[rng.Next(allowed.Count)];
                lv.chunks[c] = p;
                prev = p;
            }
            lv.totalCoins = ChunkLayout.CountCoins(lv);
            return lv;
        }
    }
}
