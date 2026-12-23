// Whisker Slope - home-screen upgrades (glide, power, income, rocket start) and the run chest.
using UnityEngine;
using WhiskerSlope.Core;

namespace WhiskerSlope.Economy
{
    public static class HomeUpgrades
    {
        public const string Glide = "up_glide", Power = "up_power", Income = "up_income", Rocket = "up_rocket";
        public const int Max = TrayStats.MaxUpgrade;
        public const int ChestNeeded = 3;

        public static int Level(string id) { var inv = ServicesExt.Inventory; return inv != null ? inv.UpgradeLevel(id) : 0; }
        static float Costume(string id) { var inv = ServicesExt.Inventory; return inv != null && inv.EquippedCostume == id ? 1f : 0f; }
        public static float GlideBonus { get { return Level(Glide) * 0.05f + Costume("cos_scarf_blue") * 0.03f + Costume("cos_goggles") * 0.04f; } }
        public static float PowerBonus { get { return Level(Power) * 0.06f + Costume("cos_sunglasses") * 0.03f; } }
        public static float IncomeMul { get { return 1f + Level(Income) * 0.15f + Costume("cos_chef") * 0.05f + Costume("cos_pirate") * 0.08f; } }
        public static float RocketSpeed { get { return Level(Rocket) * 1.5f; } }

        static readonly int[] CoinCosts = { 250, 600, 1200, 2500 };
        /// Coin cost of the next level for glide/power/income, -1 at max.
        public static int CoinCost(string id) { int l = Level(id); return l >= Max ? -1 : CoinCosts[l]; }
        public static bool BuyCoin(string id)
        {
            int c = CoinCost(id);
            if (c < 0 || Services.Wallet == null) return false;
            if (!Services.Wallet.TrySpend(CurrencyType.Coin, c, "upgrade")) return false;
            SetLevel(id, Level(id) + 1);
            return true;
        }
        static void SetLevel(string id, int lv)
        {
            SaveData d = Services.Save.Data;
            bool found = false;
            for (int i = 0; i < d.upgradeLevels.Count; i++)
                if (d.upgradeLevels[i].id == id) { var e = d.upgradeLevels[i]; e.level = lv; d.upgradeLevels[i] = e; found = true; break; }
            if (!found) { var n = new UpgradeEntry(); n.id = id; n.level = lv; d.upgradeLevels.Add(n); }
            Services.Save.Save();
        }

        /// The rocket costs gems: 1, 2, 3, 4.
        public static int RocketCost { get { int l = Level(Rocket); return l >= Max ? -1 : l + 1; } }
        public static bool BuyRocket()
        {
            int c = RocketCost;
            SaveData d = Services.Save != null ? Services.Save.Data : null;
            if (c < 0 || d == null || Services.Wallet == null) return false;
            if (!Services.Wallet.TrySpend(CurrencyType.Gem, c, "upgrade")) return false;
            SetLevel(Rocket, Level(Rocket) + 1);
            return true;
        }

        // ---- chest: fills by one per finished level ----
        public static float Best(int level)
        {
            var sd = Services.Save != null ? Services.Save.Data : null;
            return sd != null && sd.bestProgress != null && level >= 0 && level < sd.bestProgress.Length ? sd.bestProgress[level] : 0f;
        }
        public static int ChestProgress { get { return Services.Save != null ? Services.Save.Data.chestProgress : 0; } }
        public static bool ChestReady { get { return ChestProgress >= ChestNeeded; } }
        static bool hooked;
        public static void HookEvents()
        {
            if (hooked) return;
            hooked = true;
            System.Action<LevelResult> best = r =>
            {
                var sd = Services.Save != null ? Services.Save.Data : null;
                if (sd == null || r.levelIndex < 0) return;
                if (sd.bestProgress == null || sd.bestProgress.Length < 20) System.Array.Resize(ref sd.bestProgress, 20);
                if (r.levelIndex < sd.bestProgress.Length && r.progress > sd.bestProgress[r.levelIndex]) { sd.bestProgress[r.levelIndex] = r.progress; Services.Save.Save(); }
            };
            GameEvents.PlayerCrashed += best;
            GameEvents.LevelCompleted += best;
            GameEvents.LevelCompleted += r =>
            {
                if (Services.Save == null) return;
                var d = Services.Save.Data;
                d.chestProgress = Mathf.Min(ChestNeeded, d.chestProgress + 1);
                Services.Save.Save();
            };
        }
        /// Opens the chest; returns coins granted (0 if not ready). Also gives a few gems.
        public static int OpenChest(out int gems)
        {
            gems = 0;
            if (!ChestReady || Services.Wallet == null) return 0;
            int coins = Random.Range(4, 9) * 100;
            gems = Random.Range(0, 3) == 0 ? 5 : 2;
            Services.Wallet.Add(CurrencyType.Coin, coins, "chest");
            Services.Wallet.Add(CurrencyType.Gem, gems, "chest");
            Services.Save.Data.chestProgress = 0;
            Services.Save.Save();
            return coins;
        }
    }
}
