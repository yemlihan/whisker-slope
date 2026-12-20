using System.Text;
using UnityEngine;
using WhiskerSlope.Core;

namespace WhiskerSlope.Analytics
{
    public static class AnalyticsEvents
    {
        public const string LevelStart = "level_start";
        public const string LevelComplete = "level_complete";
        public const string LevelFail = "level_fail";
        public const string AdShown = "ad_shown";
        public const string IapPurchase = "iap_purchase";
        public const string DailyClaim = "daily_claim";
        public const string CurrencyEarn = "currency_earn";
        public const string CurrencySpend = "currency_spend";
        public const string TutorialStep = "tutorial_step";
    }

    public sealed class AnalyticsService : IAnalytics
    {
        public void Event(string name, params (string key, object value)[] parameters)
        {
            if (string.IsNullOrEmpty(name)) return;
#if WS_FIREBASE
            // Real SDK (needs Firebase Analytics package + google-services files):
            // var list = new System.Collections.Generic.List<Firebase.Analytics.Parameter>();
            // if (parameters != null) foreach (var p in parameters) {
            //     if (p.value is int i) list.Add(new Firebase.Analytics.Parameter(p.key, (long)i));
            //     else if (p.value is long l) list.Add(new Firebase.Analytics.Parameter(p.key, l));
            //     else if (p.value is float f) list.Add(new Firebase.Analytics.Parameter(p.key, (double)f));
            //     else if (p.value is double db) list.Add(new Firebase.Analytics.Parameter(p.key, db));
            //     else list.Add(new Firebase.Analytics.Parameter(p.key, p.value == null ? "" : p.value.ToString()));
            // }
            // Firebase.Analytics.FirebaseAnalytics.LogEvent(name, list.ToArray());
#endif
            if (Application.isEditor || Debug.isDebugBuild)
            {
                StringBuilder sb = new StringBuilder("[Analytics] ").Append(name);
                if (parameters != null)
                    for (int i = 0; i < parameters.Length; i++)
                        sb.Append(i == 0 ? " { " : ", ").Append(parameters[i].key).Append('=').Append(parameters[i].value);
                if (parameters != null && parameters.Length > 0) sb.Append(" }");
                Debug.Log(sb.ToString());
            }
        }
    }

    /// Raises level_start from the shared event bus (level_complete/level_fail are logged by Meta.Progress).
    public sealed class AnalyticsHooks : MonoBehaviour
    {
        private void OnEnable() { GameEvents.LevelStarted += OnLevelStarted; }
        private void OnDisable() { GameEvents.LevelStarted -= OnLevelStarted; }
        private static void OnLevelStarted(int level)
        {
            if (Services.Analytics != null) Services.Analytics.Event(AnalyticsEvents.LevelStart, ("level", level));
        }
    }
}
