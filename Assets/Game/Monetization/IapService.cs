using System;
using System.Collections.Generic;
using UnityEngine;
using WhiskerSlope.Core;
using WhiskerSlope.Analytics;
#if WS_UNITY_IAP
using UnityEngine.Purchasing;
#endif

namespace WhiskerSlope.Monetization
{
    /// Real store purchases through Unity IAP (App Store / Google Play) when WS_UNITY_IAP is defined.
    /// In the Editor / development builds purchases are granted locally; release builds without the SDK refuse them.
    public sealed class IapService : IIapService
    {
        private bool _ready;
        private Action<bool> _pending;
        private string _pendingId;

#if WS_UNITY_IAP
        private StoreController _store;
        private readonly Dictionary<string, string> _prices = new Dictionary<string, string>();
        private bool _connected;

        private static readonly string[] Consumables =
            { Products.GemsSmall, Products.GemsMedium, Products.GemsLarge, Products.GemsHuge, Products.CoinsSmall, Products.CoinsLarge };
        private static readonly string[] NonConsumables = { Products.StarterPack, Products.RemoveAds };
#endif

        public void Initialize(Action onReady)
        {
            if (!_ready)
            {
                _ready = true;
#if WS_UNITY_IAP && !UNITY_EDITOR
                Connect();
#endif
            }
            if (onReady != null) onReady();
        }

#if WS_UNITY_IAP
        private async void Connect()
        {
            try
            {
                _store = UnityIAPServices.StoreController();
                _store.OnProductsFetched += OnProducts;
                _store.OnProductsFetchFailed += f => Debug.LogWarning("[IAP] products failed: " + f.FailureReason);
                _store.OnPurchasePending += OnPending;
                _store.OnPurchaseFailed += OnFailed;
                _store.OnStoreDisconnected += d => { _connected = false; Debug.LogWarning("[IAP] disconnected: " + d.message); };
                await _store.Connect();
                _connected = true;
                var catalog = new CatalogProvider();
                foreach (var id in Consumables) catalog.AddProduct(id, ProductType.Consumable);
                foreach (var id in NonConsumables) catalog.AddProduct(id, ProductType.NonConsumable);
                catalog.FetchProducts(_store.FetchProductsWithNoRetries);
            }
            catch (Exception e) { Debug.LogWarning("[IAP] connect error: " + e.Message); }
        }

        private void OnProducts(List<Product> list)
        {
            MainThread.Post(delegate
            {
                foreach (var p in list)
                    if (p != null && p.metadata != null && !string.IsNullOrEmpty(p.metadata.localizedPriceString))
                        _prices[p.definition.id] = p.metadata.localizedPriceString;
            });
            _store.FetchPurchases();
        }

        private static string IdOf(Order order)
        {
            var items = order.CartOrdered.Items();
            return items != null && items.Count > 0 ? items[0].Product.definition.id : null;
        }

        private void OnPending(PendingOrder order)
        {
            string id = IdOf(order);
            MainThread.Post(delegate
            {
                bool ok = id != null && ProductGrants.Apply(id);
                // Always confirm so the store never re-delivers an order we already handled (or can't grant).
                _store.ConfirmPurchase(order);
                if (ok && Services.Analytics != null)
                    Services.Analytics.Event(AnalyticsEvents.IapPurchase, ("product", id));
                Finish(id, ok || (id != null && !ProductGrants.IsAvailable(id)));
            });
        }

        private void OnFailed(FailedOrder order)
        {
            string id = null;
            try { id = IdOf(order); } catch { }
            Debug.LogWarning("[IAP] purchase failed: " + id);
            MainThread.Post(delegate { Finish(id, false); });
        }

        private void Finish(string id, bool ok)
        {
            var cb = _pending; _pending = null; _pendingId = null;
            if (cb != null) cb(ok);
        }
#endif

        public string GetLocalizedPrice(string productId, string fallback)
        {
#if WS_UNITY_IAP
            string p;
            if (_prices.TryGetValue(productId, out p)) return p;
#endif
            return string.IsNullOrEmpty(fallback) ? "$0.99" : fallback;
        }

        public void Purchase(string productId, Action<bool> onResult)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            bool ok = ProductGrants.Apply(productId);
            Debug.Log("[IAP dev] granted " + productId + " = " + ok);
            Reply(onResult, ok);
#elif WS_UNITY_IAP
            if (_store == null || !_connected || !ProductGrants.IsAvailable(productId)) { Reply(onResult, false); return; }
            if (_pending != null) { Reply(onResult, false); return; }
            _pending = onResult; _pendingId = productId;
            _store.PurchaseProduct(productId);
#else
            Debug.LogWarning("[IAP] SDK not integrated; purchase refused: " + productId);
            Reply(onResult, false);
#endif
        }

        public void RestorePurchases(Action<bool> onResult)
        {
#if WS_UNITY_IAP && !UNITY_EDITOR
            if (_store == null || !_connected) { Reply(onResult, false); return; }
            _store.RestoreTransactions((ok, msg) => MainThread.Post(delegate { if (onResult != null) onResult(ok); }));
#else
            Reply(onResult, true);
#endif
        }

        private static void Reply(Action<bool> cb, bool ok)
        {
            if (cb == null) return;
            MainThread.Post(delegate { cb(ok); });
        }
    }
}
