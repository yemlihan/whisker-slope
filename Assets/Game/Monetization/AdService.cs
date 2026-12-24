using System;
using System.Collections;
using UnityEngine;
using WhiskerSlope.Core;
using WhiskerSlope.Analytics;

namespace WhiskerSlope.Monetization
{
    /// Stub ad service. Rewarded: succeeds after ~1s in Editor/development builds, fails in release builds (no SDK).
    /// Interstitial rules: never when removeAds; never before NoAdsUntilLevel levels completed; every Nth completion;
    /// min seconds between. onClosed is ALWAYS called.
    public sealed class AdService : MonoBehaviour, IAdService
    {
        private bool _initialized;
        private bool _busy;
        private float _activeSecs;   // focused play/menu time since the last interstitial
        public const float BreakEverySeconds = 240f;   // one timed ad break every ~4 min of active use

        void Update() { if (Application.isFocused) _activeSecs += Time.unscaledDeltaTime; }

        private static bool CanSimulate { get { return Application.isEditor || Debug.isDebugBuild; } }

        public bool IsRewardedReady { get { return _initialized && !_busy && CanSimulate; } }

        public void Initialize(Action onReady)
        {
            if (!_initialized)
            {
                _initialized = true;
#if WS_ADMOB
                // Skeleton for AppLovin MAX / AdMob (call AFTER Services.Consent.EnsureConsent):
                //  - init SDK, create rewarded + interstitial units, preload both.
                //  - IsRewardedReady => rewardedAd.IsReady
                //  - ShowRewarded: store callback, show; on reward earned set flag; on closed call
                //    MainThread.Post(() => cb(flag)); preload next.
                //  - MaybeShowInterstitial: use the same ShouldShowInterstitial() gate below, then show;
                //    on closed/failed MainThread.Post(onClosed); call MarkInterstitialShown().
                //  - All SDK callbacks may come from other threads: ALWAYS wrap in MainThread.Post.
#endif
            }
            if (onReady != null) onReady();
        }

        public void ShowRewarded(string placement, Action<bool> onComplete)
        {
            if (_busy || !_initialized || !CanSimulate || !isActiveAndEnabled)
            {
                if (onComplete != null) onComplete(false);
                return;
            }
            StartCoroutine(RewardedRoutine(placement ?? "", onComplete));
        }

        private IEnumerator RewardedRoutine(string placement, Action<bool> onComplete)
        {
            _busy = true;
            Debug.Log("[Ads stub] rewarded start: " + placement);
            yield return new WaitForSecondsRealtime(1f);
            _busy = false;
            Log(placement, "rewarded");
            if (onComplete != null) onComplete(true);
        }

        public void MaybeShowInterstitial(string placement, Action onClosed)
        {
            if (_busy || !isActiveAndEnabled || !ShouldShowInterstitial())
            {
                if (onClosed != null) onClosed();
                return;
            }
            StartCoroutine(InterstitialRoutine(placement ?? "", onClosed));
        }

        private IEnumerator InterstitialRoutine(string placement, Action onClosed)
        {
            _busy = true;
            Debug.Log("[Ads stub] interstitial: " + placement);
            yield return new WaitForSecondsRealtime(0.5f);
            _busy = false;
            MarkInterstitialShown();
            Log(placement, "interstitial");
            if (onClosed != null) onClosed();
        }

        private bool ShouldShowInterstitial()
        {
            if (!_initialized || !CanSimulate) return false;
            if (Services.Save == null || Services.Config == null) return false;
            SaveData d = Services.Save.Data;
            if (d.removeAds) return false;
            if (d.highestUnlockedLevel < Services.Config.NoAdsUntilLevel) return false;   // levels completed so far
            if (_activeSecs < BreakEverySeconds) return false;                          // timed: about every 4 minutes of active use
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (now - d.lastInterstitialUnix < Services.Config.InterstitialMinSeconds) return false;
            return true;
        }

        private void MarkInterstitialShown()
        {
            SaveData d = Services.Save.Data;
            d.runsSinceInterstitial = 0; _activeSecs = 0f;
            d.lastInterstitialUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            Services.Save.Save();
        }

        private static void Log(string placement, string type)
        {
            if (Services.Analytics != null)
                Services.Analytics.Event(AnalyticsEvents.AdShown, ("type", type), ("placement", placement));
        }
    }
}
