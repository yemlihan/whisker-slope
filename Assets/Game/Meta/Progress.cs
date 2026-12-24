using System;
using UnityEngine;
using WhiskerSlope.Core;
using WhiskerSlope.Analytics;

namespace WhiskerSlope.Meta
{
    public sealed class Progress : IProgress
    {
        public static int RewardForLevel(int level)
        {
            level = Mathf.Max(0, level);
            // first upgrade (300-400 coins) after about one level, then upgrades take several levels each
            return level < 10 ? 200 + 25 * level : 450 + 18 * (level - 10);
        }

        private static SaveData D { get { return Services.Save.Data; } }

        public int HighestUnlockedLevel { get { return D.highestUnlockedLevel; } }

        public int StarsFor(int level)
        {
            int[] s = D.levelStars;
            if (level < 0 || level >= s.Length) return 0;
            return s[level];
        }

        public int TotalStars
        {
            get
            {
                int t = 0;
                int[] s = D.levelStars;
                for (int i = 0; i < s.Length; i++) t += s[i];
                return t;
            }
        }

        public int ApplyResult(LevelResult r, bool doubled)
        {
            SaveData d = D;
            if (r.levelIndex < 0 || r.levelIndex >= d.levelStars.Length) return 0;
            int grant = Mathf.Max(0, r.coinsCollected);
            if (r.completed)
            {
                grant += r.baseReward > 0 ? r.baseReward : RewardForLevel(r.levelIndex);
                int stars = Mathf.Clamp(r.stars, 1, 3);
                if (stars > d.levelStars[r.levelIndex]) d.levelStars[r.levelIndex] = stars;
                int next = Mathf.Min(r.levelIndex + 1, d.levelStars.Length - 1);
                if (next > d.highestUnlockedLevel) d.highestUnlockedLevel = next;
            }
            WhiskerSlope.Economy.WeeklyAlbum.AddRun(r);
            if (doubled) grant *= 2;
            if (grant > 0) Services.Wallet.Add(CurrencyType.Coin, grant, "level_reward");
            Services.Save.Save();
            return grant;
        }

        public bool ShouldOfferHelp(int level)
        {
            SaveData d = D;
            return d.lastFailedLevel == level && d.consecutiveFailsOnLevel >= Services.Config.FailsBeforeHelp;
        }

        public void RegisterFail(int level)
        {
            SaveData d = D;
            if (d.lastFailedLevel == level) d.consecutiveFailsOnLevel++;
            else { d.lastFailedLevel = level; d.consecutiveFailsOnLevel = 1; }
            Services.Save.Save();
            if (Services.Analytics != null)
                Services.Analytics.Event(AnalyticsEvents.LevelFail, ("level", level), ("fails", d.consecutiveFailsOnLevel));
        }

        public void RegisterSuccess(int level)
        {
            SaveData d = D;
            d.consecutiveFailsOnLevel = 0;
            d.lastFailedLevel = -1;
            d.runsSinceInterstitial++;
            Services.Save.Save();
            if (Services.Analytics != null)
                Services.Analytics.Event(AnalyticsEvents.LevelComplete, ("level", level));
        }
    }
}
