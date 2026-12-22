// Whisker Slope - daily quests: 3 per UTC day, deterministic from the day number, progress counted across runs.
using System;
using UnityEngine;
using WhiskerSlope.Core;

namespace WhiskerSlope.Economy
{
    public static class Quests
    {
        public const int Count = 3;
        public const int TypeCoins = 0, TypeSpeed = 1, TypeLevels = 2, TypeAir = 3, TypeTurbo = 4;
        const int TypeCount = 5;

        public struct Def
        {
            public int type, target, reward;
            public bool gems;
        }

        /// Raised with the quest index when a quest reaches its target.
        public static event Action<int> OnCompleted;

        static bool hooked;
        static bool dirty;
        static int lastCoins;
        static float lastAir = -1f;
        static float airFrac;

        static long Today() { return DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 86400; }

        static SaveData Data { get { return Services.Save != null ? Services.Save.Data : null; } }

        /// Makes sure the save holds today's quests (re-rolls at UTC midnight).
        public static void EnsureToday()
        {
            SaveData d = Data;
            if (d == null) return;
            long day = Today();
            bool bad = d.questIds == null || d.questIds.Length != Count || d.questProgress == null || d.questProgress.Length != Count || d.questClaimed == null || d.questClaimed.Length != Count;
            if (d.questDay == day && !bad) return;
            d.questDay = day;
            d.questProgress = new int[Count];
            d.questClaimed = new bool[Count];
            d.questIds = new int[Count];
            int[] types = new int[TypeCount];
            for (int i = 0; i < TypeCount; i++) types[i] = i;
            System.Random r = new System.Random(unchecked((int)(day * 7919L + 13L)));
            for (int i = TypeCount - 1; i > 0; i--)
            {
                int j = r.Next(0, i + 1);
                int tmp = types[i]; types[i] = types[j]; types[j] = tmp;
            }
            for (int i = 0; i < Count; i++) d.questIds[i] = types[i];
            Services.Save.Save();
        }

        public static Def Get(int i)
        {
            EnsureToday();
            SaveData d = Data;
            Def q = new Def();
            if (d == null || i < 0 || i >= Count) return q;
            q.type = d.questIds[i];
            System.Random r = new System.Random(unchecked((int)(d.questDay * 104729L + i * 31L + q.type + 5L)));
            switch (q.type)
            {
                case TypeCoins: q.target = 150 + 50 * r.Next(0, 6); break;
                case TypeSpeed: q.target = 60 + 5 * r.Next(0, 8); break;
                case TypeLevels: q.target = 2 + r.Next(0, 3); break;
                case TypeAir: q.target = 6 + 2 * r.Next(0, 4); break;
                default: q.target = 2 + r.Next(0, 3); break;
            }
            q.gems = r.Next(0, 3) == 0;
            q.reward = q.gems ? 2 + r.Next(0, 4) : 100 + 50 * r.Next(0, 7);
            return q;
        }

        public static string IconFor(int type)
        {
            switch (type)
            {
                case TypeCoins: return "coin";
                case TypeSpeed: return "bolt";
                case TypeLevels: return "flag";
                case TypeAir: return "rocket";
                default: return "flame";
            }
        }

        public static string KeyFor(int type)
        {
            switch (type)
            {
                case TypeCoins: return "quest.coins";
                case TypeSpeed: return "quest.speed";
                case TypeLevels: return "quest.levels";
                case TypeAir: return "quest.air";
                default: return "quest.turbo";
            }
        }

        public static string Describe(int i)
        {
            Def q = Get(i);
            return Services.T(KeyFor(q.type), q.target);
        }

        public static int Progress(int i)
        {
            EnsureToday();
            SaveData d = Data;
            if (d == null || i < 0 || i >= Count) return 0;
            return Mathf.Min(d.questProgress[i], Get(i).target);
        }

        public static bool IsComplete(int i) { return Progress(i) >= Get(i).target; }
        public static bool IsClaimed(int i)
        {
            EnsureToday();
            SaveData d = Data;
            return d != null && i >= 0 && i < Count && d.questClaimed[i];
        }

        public static bool AnyClaimable
        {
            get
            {
                if (Data == null) return false;
                for (int i = 0; i < Count; i++) if (IsComplete(i) && !IsClaimed(i)) return true;
                return false;
            }
        }

        public static bool Claim(int i)
        {
            if (Data == null || Services.Wallet == null || !IsComplete(i) || IsClaimed(i)) return false;
            Def q = Get(i);
            Data.questClaimed[i] = true;
            Services.Wallet.Add(q.gems ? CurrencyType.Gem : CurrencyType.Coin, q.reward, "quest");
            Services.Save.Save();
            return true;
        }

        // ---- progress tracking ----
        static void Add(int type, int amount)
        {
            if (amount <= 0) return;
            EnsureToday();
            SaveData d = Data;
            if (d == null) return;
            for (int i = 0; i < Count; i++)
            {
                if (d.questIds[i] != type) continue;
                Def q = Get(i);
                if (d.questProgress[i] >= q.target) continue;
                d.questProgress[i] = Mathf.Min(q.target, d.questProgress[i] + amount);
                Touch(i, q);
            }
        }

        static void SetMax(int type, int value)
        {
            EnsureToday();
            SaveData d = Data;
            if (d == null) return;
            for (int i = 0; i < Count; i++)
            {
                if (d.questIds[i] != type) continue;
                Def q = Get(i);
                if (d.questProgress[i] >= q.target || value <= d.questProgress[i]) continue;
                d.questProgress[i] = Mathf.Min(q.target, value);
                Touch(i, q);
            }
        }

        static void Touch(int i, Def q)
        {
            dirty = true;
            if (Data.questProgress[i] >= q.target)
            {
                Services.Save.Save();
                dirty = false;
                if (OnCompleted != null) OnCompleted(i);
            }
        }

        static void Flush()
        {
            if (dirty && Services.Save != null) { dirty = false; Services.Save.Save(); }
        }

        public static void HookEvents()
        {
            if (hooked) return;
            hooked = true;
            GameEvents.LevelStarted += i => { lastCoins = 0; lastAir = -1f; };
            GameEvents.CoinCollected += total =>
            {
                int delta = total - lastCoins;
                lastCoins = total;
                if (delta > 0) Add(TypeCoins, delta);
            };
            GameEvents.SpeedChanged += kmh => SetMax(TypeSpeed, Mathf.FloorToInt(kmh));
            GameEvents.LevelCompleted += r => { Add(TypeLevels, 1); Flush(); };
            GameEvents.PlayerCrashed += r => { lastAir = -1f; Flush(); };
            GameEvents.GamePaused += Flush;
            GameEvents.TurboActiveChanged += a => { if (a) Add(TypeTurbo, 1); };
            GameEvents.AirTimeChanged += s =>
            {
                if (s < 0f) { lastAir = -1f; return; }
                float delta = lastAir < 0f ? s : s - lastAir;   // first report of a jump counts the time already in the air
                lastAir = s;
                if (delta <= 0f) return;
                airFrac += delta;
                int whole = Mathf.FloorToInt(airFrac);
                if (whole > 0) { airFrac -= whole; Add(TypeAir, whole); }
            };
        }
    }
}
