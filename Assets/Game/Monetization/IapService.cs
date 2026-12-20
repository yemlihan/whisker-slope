using System;
using UnityEngine;
using WhiskerSlope.Core;
using WhiskerSlope.Analytics;

namespace WhiskerSlope.Monetization
{
    /// Stub IAP: grants locally in the Editor / development builds only (release builds without WS_UNITY_IAP fail purchases,
    /// so a build without the real SDK can never hand out free goods).
    public sealed class IapService : IIapService
    {
        private bool _ready;

        public void Initialize(Action onReady)
        {
            if (!_ready)
            {
                _ready = true;
#if WS_UNITY_IAP
                // Real SDK skeleton (com.unity.purchasing):
                // var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
                // builder.AddProduct(Products.GemsSmall, ProductType.Consumable); ... (coins/gems consumable;
                //   StarterPack + RemoveAds NonConsumable)
                // UnityPurchasing.Initialize(listener, builder);
                // In IStoreListener callbacks wrap everything with MainThread.Post(...), then on ProcessPurchase:
                //   ProductGrants.Apply(id); fire AnalyticsEvents.IapPurchase; call pending Purchase callback.
                // GetLocalizedPrice -> controller.products.WithID(id).metadata.localizedPriceString
#endif
            }
            if (onReady != null) onReady();
        }

        public string GetLocalizedPrice(string productId, string fallback)
        {
#if WS_UNITY_IAP
            // return real localized price here when store is initialized
#endif
            return string.IsNullOrEmpty(fallback) ? "$0.99" : fallback;
        }

        public void Purchase(string productId, Action<bool> onResult)
        {
            bool ok = false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            ok = ProductGrants.Apply(productId);
            if (ok) Debug.Log("[IAP stub] granted " + productId);
#else
            Debug.LogWarning("[IAP stub] real IAP SDK not integrated (define WS_UNITY_IAP); purchase refused: " + productId);
#endif
            if (ok && Services.Analytics != null)
                Services.Analytics.Event(AnalyticsEvents.IapPurchase, ("product", productId ?? ""), ("stub", true));
            Reply(onResult, ok);
        }

        public void RestorePurchases(Action<bool> onResult)
        {
            // Stub: non-consumables (remove_ads, starter pack marker) are already stored in the local save.
            Reply(onResult, true);
        }

        private static void Reply(Action<bool> cb, bool ok)
        {
            if (cb == null) return;
            MainThread.Post(delegate { cb(ok); });
        }
    }
}
