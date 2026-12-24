// Whisker Slope - shared contracts. ALL modules code against these. Do not change signatures
// without telling the lead. Unity 6 (6000.x), C# 9, legacy UnityEngine.Input (Active Input Handling = Both).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace WhiskerSlope.Core
{
    // ---------- Data ----------
    public enum CurrencyType { Coin, Gem }

    [Serializable]
    public struct LevelResult
    {
        public int levelIndex;      // 0-based
        public bool completed;
        public float progress;      // 0..1 how far the player got
        public int coinsCollected;  // coins picked up during the run
        public int stars;           // 0..3 (3 only when completed)
        public int baseReward;      // coins granted for completion (before x2)
        public int airBonus;        // coins earned from air time (already included in coinsCollected)
    }

    [Serializable]
    public struct UpgradeEntry { public string id; public int level; }

    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int coins = 0;
        public int gems = 0;
        public int highestUnlockedLevel = 0;            // 0-based index, level 0 always unlocked
        public int[] levelStars = new int[20];          // best stars per level
        public string equippedTray = "tray_silver";
        public string equippedCostume = "";
        public List<string> ownedItems = new List<string> { "tray_silver" };
        public List<UpgradeEntry> upgradeLevels = new List<UpgradeEntry>();   // JsonUtility-friendly (no Dictionary)
        public bool removeAds = false;
        public bool musicOn = true, soundOn = true, vibrationOn = true;
        public float controlSensitivity = 0.5f;         // 0..1
        public string language = "";                    // "" = auto from system
        public long lastDailyClaimUtcDay = -1;          // days since epoch of last claim
        public int dailyStreakIndex = 0;                // 0..6 next reward day
        public int consecutiveFailsOnLevel = 0;
        public int lastFailedLevel = -1;
        public int runsSinceInterstitial = 0;
        public long lastInterstitialUnix = 0;
        public bool consentAsked = false;
        public bool tutorialDone = false;
        public int chestProgress = 0;
        public long calStartDay = -1;                   // epoch day the winter calendar began
        public int calOpenedMask = 0;                   // bit n = calendar day n+1 opened
        public bool calFinalClaimed = false;
        public float[] bestProgress = new float[20];   // best run progress per level (0..1)
        public long questDay = -1;                      // UTC epoch day the current daily quests belong to
        public int[] questProgress = new int[3];
        public int[] questIds = new int[3];             // quest type per slot
        public bool[] questClaimed = new bool[3];
        public long weekId = -1;                         // weekly climb: current week
        public int weekPoints = 0;
        public int weekClaimedMask = 0;
        public int albumClaimedMask = 0;
        public long offerStartUnix = 0;                 // when the starter offer was first shown
    }

    // ---------- Services (implemented by Economy/Monetization/Analytics/Localization modules) ----------
    public interface ISaveService
    {
        SaveData Data { get; }
        void Save();                 // write to disk (debounced is fine)
        event Action OnChanged;
    }

    public interface IWallet
    {
        int Coins { get; }
        int Gems { get; }
        void Add(CurrencyType type, int amount, string source);
        bool TrySpend(CurrencyType type, int amount, string sink);
        event Action OnChanged;
    }

    public interface IAdService
    {
        bool IsRewardedReady { get; }
        void ShowRewarded(string placement, Action<bool> onComplete);   // true = reward earned
        void MaybeShowInterstitial(string placement, Action onClosed);  // checks all frequency rules itself, always calls onClosed
        void Initialize(Action onReady);
    }

    public interface IIapService
    {
        void Initialize(Action onReady);
        string GetLocalizedPrice(string productId, string fallback);
        void Purchase(string productId, Action<bool> onResult);
        void RestorePurchases(Action<bool> onResult);
    }

    public interface IAnalytics
    {
        void Event(string name, params (string key, object value)[] parameters);
    }

    public interface ILocalization
    {
        string Language { get; }
        void SetLanguage(string code);                // e.g. "en","tr","es","pt-BR","de","fr","it","ru","ja","ko","zh-CN","zh-TW","id","pl","nl","vi","th","ar"
        string T(string key);                         // falls back to English then to the key itself
        string T(string key, params object[] args);   // string.Format
        bool IsRtl { get; }
        IReadOnlyList<string> SupportedLanguages { get; }
        event Action OnLanguageChanged;
    }

    public interface IConsentService
    {
        void EnsureConsent(Action onDone);            // ATT on iOS + GDPR/UMP stub; always calls onDone
    }

    /// Remote tunables with defaults (Remote Config later).
    public interface IGameConfig
    {
        int InterstitialEveryNLevels { get; }         // default 3
        int InterstitialMinSeconds { get; }           // default 90
        int NoAdsUntilLevel { get; }                  // default 5 (no interstitial for first 5 levels)
        int FailsBeforeHelp { get; }                  // default 3
        int CoinsPerPickup { get; }                   // default 5
    }

    // ---------- Gameplay surface used by UI / meta ----------
    public interface IGameFlow
    {
        int CurrentLevel { get; }
        void StartLevel(int levelIndex);              // loads gameplay, plays intro, starts run
        void Retry();                                 // restart current level immediately
        void ContinueAfterRewardedAd();               // resume from crash point with 2s shield
        void GoHome();
        void Pause(); void Resume();
        bool CanContinueThisRun { get; }              // 1 continue per level attempt
        void ActivateTurbo();                         // HUD turbo button; works only when charge == 1
        void SkipIntro();                             // tap during intro cutscene
        bool IsPlaying { get; }                       // true only while the run is live (not intro/paused/crashed)
        void ShowMenuStage();                         // idle cat on tray in snowy street behind menus (same as GoHome visuals)
    }

    // ---------- Events (static bus; Gameplay raises, UI/Meta listens) ----------
    public static class GameEvents
    {
        public static event Action<int> LevelStarted;                 // levelIndex
        public static event Action<LevelResult> LevelCompleted;
        public static event Action<LevelResult> PlayerCrashed;        // completed=false
        public static event Action<int> CoinCollected;                // total coins this run
        public static event Action<float> ProgressChanged;            // 0..1
        public static event Action<float> TurboChargeChanged;         // 0..1
        public static event Action<bool> TurboActiveChanged;
        public static event Action<float> SpeedChanged;               // km/h for HUD
        public static event Action GamePaused, GameResumed;
        public static event Action<float> AirTimeChanged;             // seconds in the air this jump, -1 when landed
        public static void RaiseAirTime(float s) => AirTimeChanged?.Invoke(s);

        public static void RaiseLevelStarted(int i) => LevelStarted?.Invoke(i);
        public static void RaiseLevelCompleted(LevelResult r) => LevelCompleted?.Invoke(r);
        public static void RaisePlayerCrashed(LevelResult r) => PlayerCrashed?.Invoke(r);
        public static void RaiseCoinCollected(int t) => CoinCollected?.Invoke(t);
        public static void RaiseProgress(float p) => ProgressChanged?.Invoke(p);
        public static void RaiseTurboCharge(float c) => TurboChargeChanged?.Invoke(c);
        public static void RaiseTurboActive(bool a) => TurboActiveChanged?.Invoke(a);
        public static void RaiseSpeed(float kmh) => SpeedChanged?.Invoke(kmh);
        public static void RaisePaused() => GamePaused?.Invoke();
        public static void RaiseResumed() => GameResumed?.Invoke();
    }

    // ---------- Service locator ----------
    public static class Services
    {
        public static ISaveService Save;
        public static IWallet Wallet;
        public static IAdService Ads;
        public static IIapService Iap;
        public static IAnalytics Analytics;
        public static ILocalization Loc;
        public static IConsentService Consent;
        public static IGameConfig Config;
        public static IGameFlow Flow;                 // set by Gameplay module (GameFlow)

        public static string T(string key) => Loc != null ? Loc.T(key) : key;
        public static string T(string key, params object[] a) => Loc != null ? Loc.T(key, a) : key;
    }
}
