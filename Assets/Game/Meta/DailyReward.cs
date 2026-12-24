using System;
using UnityEngine;
using WhiskerSlope.Core;
using WhiskerSlope.Analytics;

namespace WhiskerSlope.Meta
{
    public sealed class DailyReward : IDailyReward
    {
        public const int BigPrizeBonusCoins = 800;

        public static long UtcDay() { return DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 86400L; }

        public bool CanClaim { get { return Services.Save.Data.lastDailyClaimUtcDay < UtcDay(); } }

        public int TodayIndex
        {
            get
            {
                SaveData d = Services.Save.Data;
                if (d.lastDailyClaimUtcDay >= 0 && UtcDay() - d.lastDailyClaimUtcDay >= 3) return 0;  // missed 2+ days: streak reset
                return Mathf.Clamp(d.dailyStreakIndex, 0, 6);
            }
        }

        public (CurrencyType type, int amount) RewardFor(int dayIndex)
        {
            switch (Mathf.Clamp(dayIndex, 0, 6))
            {
                case 0: return (CurrencyType.Coin, 150);
                case 1: return (CurrencyType.Coin, 250);
                case 2: return (CurrencyType.Coin, 300);
                case 3: return (CurrencyType.Gem, 1);
                case 4: return (CurrencyType.Coin, 400);
                case 5: return (CurrencyType.Coin, 500);
                default: return (CurrencyType.Gem, 3);   // big prize (+2000 coins inside Claim)
            }
        }

        public void Claim(bool doubled)
        {
            if (!CanClaim) return;
            int idx = TodayIndex;
            int mult = doubled ? 2 : 1;
            var reward = RewardFor(idx);
            Services.Wallet.Add(reward.type, reward.type == CurrencyType.Gem ? reward.amount : reward.amount * mult, "daily");   // gems are never doubled
            if (idx == 6) Services.Wallet.Add(CurrencyType.Coin, BigPrizeBonusCoins * mult, "daily");
            SaveData d = Services.Save.Data;
            d.dailyStreakIndex = (idx + 1) % 7;
            d.lastDailyClaimUtcDay = UtcDay();
            Services.Save.Save();
            if (Services.Analytics != null)
                Services.Analytics.Event(AnalyticsEvents.DailyClaim, ("day", idx), ("doubled", doubled));
        }
    }
}
