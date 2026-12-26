using System;
using System.Collections;
using UnityEngine;
using WhiskerSlope.Core;
using WhiskerSlope.Analytics;
#if WS_ADMOB && UNITY_IOS
using GoogleMobileAds.Api;
#endif

namespace WhiskerSlope.Monetization
{
    /// Ad service: real AdMob (iOS, define WS_ADMOB) or stub. Rewarded: succeeds after ~1s in Editor/development builds, fails in release builds (no SDK).
    /// Interstitial rules: never when removeAds; never before NoAdsUntilLevel levels completed; every Nth completion;
    /// min seconds between. onClosed is ALWAYS called.
    public sealed class AdService : MonoBehaviour, IAdService
    {
        private bool _initialized;
        private bool _busy;
        private float _activeSecs;   // focused play/menu time since the last interstitial
        public const float BreakEverySeconds = 240f;   // one timed ad break every ~4 min of active use

#if WS_ADMOB && UNITY_IOS
        private bool _sdkReady;
        private RewardedAd _rewarded;
        private InterstitialAd _inter;
        // Test ids in Editor/dev builds, real Whisker Slope ids in release.
        private static string RewardedId { get { return CanSimulate ? "ca-app-pub-3940256099942544/1712485313" : "ca-app-pub-2261802186277625/2280371214"; } }
        private static string InterId { get { return CanSimulate ? "ca-app-pub-3940256099942544/4411468910" : "ca-app-pub-2261802186277625/1677735983"; } }

        private void LoadRewarded()
        {
            if (_rewarded != null) { _rewarded.Destroy(); _rewarded = null; }
            RewardedAd.Load(RewardedId, new AdRequest(), (ad, err) =>
            {
                MainThread.Post(() => { if (err == null && ad != null) _rewarded = ad; else StartCoroutine(Retry(true)); });
            });
        }

        private void LoadInterstitial()
        {
            if (_inter != null) { _inter.Destroy(); _inter = null; }
            InterstitialAd.Load(InterId, new AdRequest(), (ad, err) =>
            {
                MainThread.Post(() => { if (err == null && ad != null) _inter = ad; else StartCoroutine(Retry(false)); });
            });
        }

        private IEnumerator Retry(bool rewarded)
        {
            yield return new WaitForSecondsRealtime(30f);
            if (rewarded) LoadRewarded(); else LoadInterstitial();
        }

        private void ShowRewardedReal(string placement, Action<bool> cb)
        {
            _busy = true;
            bool earned = false;
            RewardedAd ad = _rewarded; _rewarded = null;
            ad.OnAdFullScreenContentClosed += () => MainThread.Post(() => { _busy = false; Log(placement, "rewarded"); LoadRewarded(); if (cb != null) cb(earned); });
            ad.OnAdFullScreenContentFailed += e => MainThread.Post(() => { _busy = false; LoadRewarded(); if (cb != null) cb(false); });
            ad.Show(r => { earned = true; });
        }

        private void ShowInterReal(string placement, Action onClosed)
        {
            _busy = true;
            InterstitialAd ad = _inter; _inter = null;
            ad.OnAdFullScreenContentClosed += () => MainThread.Post(() => { _busy = false; MarkInterstitialShown(); Log(placement, "interstitial"); LoadInterstitial(); if (onClosed != null) onClosed(); });
            ad.OnAdFullScreenContentFailed += e => MainThread.Post(() => { _busy = false; LoadInterstitial(); if (onClosed != null) onClosed(); });
            ad.Show();
        }
#endif

        void Update() { if (Application.isFocused) _activeSecs += Time.unscaledDeltaTime; }

        private static bool CanSimulate { get { return Application.isEditor || Debug.isDebugBuild; } }

        public bool IsRewardedReady
        {
            get
            {
#if WS_ADMOB && UNITY_IOS
                return _initialized && !_busy && _rewarded != null && _rewarded.CanShowAd();
#else
                return _initialized && !_busy && CanSimulate;
#endif
            }
        }

        public void Initialize(Action onReady)
        {
            if (!_initialized)
            {
                _initialized = true;
#if WS_ADMOB && UNITY_IOS
                MobileAds.Initialize(status => MainThread.Post(() => { _sdkReady = true; LoadRewarded(); LoadInterstitial(); }));
#endif
            }
            if (onReady != null) onReady();
        }

        public void ShowRewarded(string placement, Action<bool> onComplete)
        {
#if WS_ADMOB && UNITY_IOS
            if (_busy || !_initialized || _rewarded == null || !_rewarded.CanShowAd()) { if (onComplete != null) onComplete(false); return; }
            ShowRewardedReal(placement ?? "", onComplete);
            return;
#else
            if (_busy || !_initialized || !CanSimulate || !isActiveAndEnabled)
            {
                if (onComplete != null) onComplete(false);
                return;
            }
            StartCoroutine(RewardedRoutine(placement ?? "", onComplete));
#endif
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
#if WS_ADMOB && UNITY_IOS
            if (_inter == null || !_inter.CanShowAd()) { if (onClosed != null) onClosed(); return; }
            ShowInterReal(placement ?? "", onClosed);
#else
            StartCoroutine(InterstitialRoutine(placement ?? "", onClosed));
#endif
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
            #if WS_ADMOB && UNITY_IOS
            if (!_initialized) return false;
#else
            if (!_initialized || !CanSimulate) return false;
#endif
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
