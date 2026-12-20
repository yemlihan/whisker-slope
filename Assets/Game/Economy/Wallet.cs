using System;
using UnityEngine;
using WhiskerSlope.Core;
using WhiskerSlope.Analytics;

namespace WhiskerSlope.Economy
{
    public sealed class Wallet : IWallet
    {
        private const int MaxBalance = 999999999;
        public event Action OnChanged;

        public int Coins { get { return Services.Save.Data.coins; } }
        public int Gems { get { return Services.Save.Data.gems; } }

        public void Add(CurrencyType type, int amount, string source)
        {
            if (amount <= 0) return;
            SaveData d = Services.Save.Data;
            if (type == CurrencyType.Coin) d.coins = (int)Math.Min((long)d.coins + amount, (long)MaxBalance);
            else d.gems = (int)Math.Min((long)d.gems + amount, (long)MaxBalance);
            Services.Save.Save();
            if (Services.Analytics != null)
                Services.Analytics.Event(AnalyticsEvents.CurrencyEarn, ("currency", Name(type)), ("amount", amount), ("source", source ?? ""));
            if (OnChanged != null) OnChanged();
        }

        public bool TrySpend(CurrencyType type, int amount, string sink)
        {
            if (amount < 0) return false;
            if (amount == 0) return true;
            SaveData d = Services.Save.Data;
            if (type == CurrencyType.Coin)
            {
                if (d.coins < amount) return false;
                d.coins -= amount;
            }
            else
            {
                if (d.gems < amount) return false;
                d.gems -= amount;
            }
            Services.Save.Save();
            if (Services.Analytics != null)
                Services.Analytics.Event(AnalyticsEvents.CurrencySpend, ("currency", Name(type)), ("amount", amount), ("sink", sink ?? ""));
            if (OnChanged != null) OnChanged();
            return true;
        }

        private static string Name(CurrencyType t) { return t == CurrencyType.Coin ? "coin" : "gem"; }
    }
}
