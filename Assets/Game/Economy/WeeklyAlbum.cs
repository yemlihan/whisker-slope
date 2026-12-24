// Whisker Slope - weekly climb event (points from runs, 3 milestones, resets every Monday UTC) and the paw album (one card per level, stars from the save).
using System;
using UnityEngine;
using WhiskerSlope.Core;

namespace WhiskerSlope.Economy
{
    public static class WeeklyAlbum
    {
        public struct Mile { public int need, reward; public bool gems; }

        public static readonly Mile[] Weekly =
        {
            new Mile { need = 300,  reward = 400,  gems = false },
            new Mile { need = 900,  reward = 25,   gems = true  },
            new Mile { need = 2000, reward = 2000, gems = false },
        };
        public static readonly Mile[] Album =
        {
            new Mile { need = 5,  reward = 500,  gems = false },
            new Mile { need = 10, reward = 30,   gems = true  },
            new Mile { need = 15, reward = 1500, gems = false },
            new Mile { need = 20, reward = 80,   gems = true  },
        };

        static SaveData D { get { return Services.Save != null ? Services.Save.Data : null; } }
        static long Day() { return DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 86400; }
        static long WeekId() { return (Day() + 3) / 7; }   // epoch day 0 was a Thursday, so weeks start on Monday

        public static int SecondsLeft()
        {
            long end = (WeekId() + 1) * 7 * 86400 - 3 * 86400;
            return (int)Math.Max(0, end - DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        }

        public static void EnsureWeek()
        {
            SaveData d = D;
            if (d == null) return;
            long w = WeekId();
            if (d.weekId == w) return;
            d.weekId = w; d.weekPoints = 0; d.weekClaimedMask = 0;
            Services.Save.Save();
        }

        public static int Points { get { EnsureWeek(); return D != null ? D.weekPoints : 0; } }

        /// Called once per finished run (win or crash).
        public static void AddRun(LevelResult r)
        {
            SaveData d = D;
            if (d == null || r == null) return;
            EnsureWeek();
            d.weekPoints += Mathf.Max(0, r.coinsCollected) + (r.completed ? 40 : 0);
        }

        public static bool WeeklyDone(int i) { return Points >= Weekly[i].need; }
        public static bool WeeklyClaimed(int i) { return D != null && (D.weekClaimedMask & (1 << i)) != 0; }

        public static bool ClaimWeekly(int i)
        {
            if (D == null || Services.Wallet == null || !WeeklyDone(i) || WeeklyClaimed(i)) return false;
            D.weekClaimedMask |= 1 << i;
            Services.Wallet.Add(Weekly[i].gems ? CurrencyType.Gem : CurrencyType.Coin, Weekly[i].reward, "weekly");
            Services.Save.Save();
            return true;
        }

        public static int Cards
        {
            get
            {
                SaveData d = D;
                if (d == null || d.levelStars == null) return 0;
                int n = 0;
                for (int i = 0; i < d.levelStars.Length; i++) if (d.levelStars[i] > 0) n++;
                return n;
            }
        }
        public static int StarsOf(int level) { SaveData d = D; return d != null && d.levelStars != null && level < d.levelStars.Length ? d.levelStars[level] : 0; }

        public static bool AlbumDone(int i) { return Cards >= Album[i].need; }
        public static bool AlbumClaimed(int i) { return D != null && (D.albumClaimedMask & (1 << i)) != 0; }

        public static bool ClaimAlbum(int i)
        {
            if (D == null || Services.Wallet == null || !AlbumDone(i) || AlbumClaimed(i)) return false;
            D.albumClaimedMask |= 1 << i;
            Services.Wallet.Add(Album[i].gems ? CurrencyType.Gem : CurrencyType.Coin, Album[i].reward, "album");
            Services.Save.Save();
            return true;
        }

        public static bool AnyClaimable
        {
            get
            {
                if (D == null) return false;
                for (int i = 0; i < Weekly.Length; i++) if (WeeklyDone(i) && !WeeklyClaimed(i)) return true;
                for (int i = 0; i < Album.Length; i++) if (AlbumDone(i) && !AlbumClaimed(i)) return true;
                return false;
            }
        }
    }
}
