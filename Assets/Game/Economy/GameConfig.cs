using System;
using UnityEngine;
using WhiskerSlope.Core;

namespace WhiskerSlope.Economy
{
    [Serializable]
    public class GameConfigValues
    {
        public int interstitialEveryNLevels = 3;
        public int interstitialMinSeconds = 90;
        public int noAdsUntilLevel = 5;
        public int failsBeforeHelp = 3;
        public int coinsPerPickup = 10;
    }

    /// Defaults from the contract. Remote Config stub: set RemoteJsonProvider (e.g. returning the Firebase
    /// Remote Config string) or call ApplyRemoteJson with {"interstitialEveryNLevels":4,...}. Missing fields keep current values.
    public sealed class GameConfig : IGameConfig
    {
        public static Func<string> RemoteJsonProvider;   // hook, null by default

        private readonly GameConfigValues _v = new GameConfigValues();

        public int InterstitialEveryNLevels { get { return Mathf.Max(1, _v.interstitialEveryNLevels); } }
        public int InterstitialMinSeconds { get { return Mathf.Max(0, _v.interstitialMinSeconds); } }
        public int NoAdsUntilLevel { get { return Mathf.Max(0, _v.noAdsUntilLevel); } }
        public int FailsBeforeHelp { get { return Mathf.Max(1, _v.failsBeforeHelp); } }
        public int CoinsPerPickup { get { return Mathf.Max(1, _v.coinsPerPickup); } }

        public void ApplyRemoteJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            try { JsonUtility.FromJsonOverwrite(json, _v); }
            catch (Exception e) { Debug.LogWarning("[Config] bad remote json: " + e.Message); }
        }

        public void RefreshFromProvider()
        {
            if (RemoteJsonProvider == null) return;
            try { ApplyRemoteJson(RemoteJsonProvider()); }
            catch (Exception e) { Debug.LogWarning("[Config] provider failed: " + e.Message); }
        }
    }
}
