// Whisker Slope - shared contracts part 2 (meta/economy facades used by UI). Implemented by Economy module (Agent B).
using System;
using System.Collections.Generic;

namespace WhiskerSlope.Core
{
    public enum ItemType { Tray, Costume }

    public class ShopItemDef
    {
        public string id;            // e.g. "tray_skate"
        public ItemType type;
        public string nameKey;       // localization key, e.g. "item.tray_skate"
        public int gemPrice;         // 0 = not for gems
        public int coinPrice;        // 0 = not for coins
        public int unlockLevel;      // level index required, 0 = none
        public bool free;            // owned from start
    }

    public interface IInventory
    {
        IReadOnlyList<ShopItemDef> Items { get; }                  // all trays + costumes in display order
        bool Owns(string id);
        bool TryBuy(string id);                                     // spends gems or coins per def (gems first if both)
        void Equip(string id);                                      // tray or costume by type; "" unequips costume
        string EquippedTray { get; }
        string EquippedCostume { get; }
        int UpgradeLevel(string trayId);                            // 0..4
        int UpgradeCost(string trayId);                             // coins for next level, -1 if max
        bool TryUpgrade(string trayId);
        event Action OnChanged;
    }

    public interface IDailyReward
    {
        bool CanClaim { get; }
        int TodayIndex { get; }                                     // 0..6
        (CurrencyType type, int amount) RewardFor(int dayIndex);    // day 7 (index 6) = big prize: gems + coins
        void Claim(bool doubled);                                   // grants reward, advances streak, saves
    }

    public interface IProgress
    {
        int HighestUnlockedLevel { get; }
        int StarsFor(int level);
        int TotalStars { get; }
        /// Grants completion reward, saves best stars, unlocks next level. Returns coins granted.
        int ApplyResult(LevelResult r, bool doubled);
        /// Offer logic for the OOPS panel: true after N consecutive fails on same level (config.FailsBeforeHelp).
        bool ShouldOfferHelp(int level);
        void RegisterFail(int level);
        void RegisterSuccess(int level);
    }

    public static class Products
    {
        public const string GemsSmall = "ws_gems_small";     // 50 gems
        public const string GemsMedium = "ws_gems_medium";   // 110
        public const string GemsLarge = "ws_gems_large";     // 250
        public const string GemsHuge = "ws_gems_huge";       // 600
        public const string StarterPack = "ws_starter_pack"; // one-time, non-consumable
        public const string RemoveAds = "ws_remove_ads";     // non-consumable
        public const string CoinsSmall = "ws_coins_small";
        public const string CoinsLarge = "ws_coins_large";
    }

    public static class ServicesExt
    {
        public static IInventory Inventory;
        public static IDailyReward Daily;
        public static IProgress Progress;
    }
}
