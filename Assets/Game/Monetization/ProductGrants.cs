using UnityEngine;
using WhiskerSlope.Core;

namespace WhiskerSlope.Monetization
{
    public static class ProductGrants
    {
        public const string StarterMarker = "iap_starter_pack";   // stored in SaveData.ownedItems

        /// True if the product can still be bought (starter pack once, remove_ads once).
        public static bool IsAvailable(string productId)
        {
            SaveData d = Services.Save.Data;
            if (productId == Products.StarterPack) return !d.ownedItems.Contains(StarterMarker);
            if (productId == Products.RemoveAds) return !d.removeAds;
            return IsKnown(productId);
        }

        public static bool IsKnown(string id)
        {
            return id == Products.GemsSmall || id == Products.GemsMedium || id == Products.GemsLarge || id == Products.GemsHuge
                || id == Products.CoinsSmall || id == Products.CoinsLarge || id == Products.StarterPack || id == Products.RemoveAds;
        }

        /// Grants the product locally. Returns false for unknown/unavailable products.
        public static bool Apply(string productId)
        {
            if (!IsKnown(productId) || !IsAvailable(productId)) return false;
            IWallet w = Services.Wallet;
            SaveData d = Services.Save.Data;
            switch (productId)
            {
                case Products.GemsSmall: w.Add(CurrencyType.Gem, 50, "iap"); break;
                case Products.GemsMedium: w.Add(CurrencyType.Gem, 110, "iap"); break;
                case Products.GemsLarge: w.Add(CurrencyType.Gem, 250, "iap"); break;
                case Products.GemsHuge: w.Add(CurrencyType.Gem, 600, "iap"); break;
                case Products.CoinsSmall: w.Add(CurrencyType.Coin, 2000, "iap"); break;
                case Products.CoinsLarge: w.Add(CurrencyType.Coin, 12000, "iap"); break;
                case Products.StarterPack:
                    w.Add(CurrencyType.Gem, 500, "iap");
                    w.Add(CurrencyType.Coin, 5000, "iap");
                    if (!d.ownedItems.Contains("tray_skate")) d.ownedItems.Add("tray_skate");
                    d.ownedItems.Add(StarterMarker);
                    break;
                case Products.RemoveAds: d.removeAds = true; break;
            }
            Services.Save.Save();
            return true;
        }
    }
}
