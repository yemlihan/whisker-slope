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
        public const string SessionStart = "session_start";
        public const string ScreenView = "screen_view";
        public const string PopupView = "popup_view";
        public const string Tap = "tap";
    }

    /// Own, minimal analytics: events are queued and sent as one JSON batch to Endpoint (empty = nothing is sent).
    public sealed class AnalyticsService : IAnalytics
    {
        /// Set to the URL of your own collector (e.g. an Apps Script / worker URL). Empty keeps events on the device only.
        public const string Endpoint = "";
        static readonly System.Collections.Generic.List<string> queue = new System.Collections.Generic.List<string>();
        static string deviceId;
        static float t0;

        static string Esc(string v)
        {
            if (v == null) return "";
            return v.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", " ");
        }

        static string DeviceId()
        {
            if (deviceId == null)
            {
                deviceId = PlayerPrefs.GetString("ws_aid", "");
                if (deviceId.Length == 0) { deviceId = System.Guid.NewGuid().ToString("N"); PlayerPrefs.SetString("ws_aid", deviceId); }
            }
            return deviceId;
        }

        // ---- local stats: counters kept on the device only (Settings -> tap the title 7 times to read them) ----
        static System.Collections.Generic.Dictionary<string, int> stats;
        static int unsaved;
        static void LoadStats()
        {
            stats = new System.Collections.Generic.Dictionary<string, int>();
            foreach (string line in PlayerPrefs.GetString("ws_stats", "").Split('\n'))
            {
                int c = line.LastIndexOf('='); int n;
                if (c > 0 && int.TryParse(line.Substring(c + 1), out n)) stats[line.Substring(0, c)] = n;
            }
        }
        public static void SaveStats()
        {
            if (stats == null || unsaved == 0) return;
            var sb = new StringBuilder();
            foreach (var kv in stats) sb.Append(kv.Key).Append('=').Append(kv.Value).Append('\n');
            PlayerPrefs.SetString("ws_stats", sb.ToString()); PlayerPrefs.Save(); unsaved = 0;
        }
        static void Count(string name, (string key, object value)[] parameters)
        {
            if (stats == null) LoadStats();
            string k = name;
            if (parameters != null)
                for (int i = 0; i < parameters.Length; i++)
                {
                    string pk = parameters[i].key;
                    if (pk == "level" || pk == "screen" || pk == "button" || pk == "product" || pk == "type" || pk == "step" || pk == "source") { k += "|" + pk + "=" + parameters[i].value; break; }
                }
            k = k.Replace("=", ":").Replace("\n", " ");
            int v; stats.TryGetValue(k, out v); stats[k] = v + 1;
            if (++unsaved >= 15) SaveStats();
        }
        public static string Report()
        {
            if (stats == null) LoadStats();
            var list = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, int>>(stats);
            list.Sort((a, b) => b.Value.CompareTo(a.Value));
            var sb = new StringBuilder();
            for (int i = 0; i < list.Count && i < 34; i++) sb.Append(list[i].Value).Append("  ").Append(list[i].Key.Replace("|", "  ")).Append('\n');
            return sb.Length == 0 ? "-" : sb.ToString();
        }

        static void Enqueue(string name, (string key, object value)[] parameters)
        {
            Count(name, parameters);
            if (Endpoint.Length == 0) return;
            if (queue.Count > 500) queue.RemoveRange(0, 100);
            var sb = new StringBuilder("{\"e\":\"").Append(Esc(name)).Append("\",\"t\":").Append(System.DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            if (parameters != null)
                for (int i = 0; i < parameters.Length; i++)
                    sb.Append(",\"").Append(Esc(parameters[i].key)).Append("\":\"").Append(Esc(parameters[i].value == null ? "" : parameters[i].value.ToString())).Append('"');
            queue.Add(sb.Append('}').ToString());
        }

        public static System.Collections.IEnumerator Flush()
        {
            if (Endpoint.Length == 0 || queue.Count == 0) yield break;
            string batch = "{\"id\":\"" + DeviceId() + "\",\"app\":\"" + Esc(Application.version) + "\",\"os\":\"" + Esc(Application.platform.ToString()) + "\",\"lang\":\"" + Esc(Application.systemLanguage.ToString()) + "\",\"events\":[" + string.Join(",", queue) + "]}";
            int n = queue.Count;
            using (var req = new UnityEngine.Networking.UnityWebRequest(Endpoint, "POST"))
            {
                req.uploadHandler = new UnityEngine.Networking.UploadHandlerRaw(Encoding.UTF8.GetBytes(batch));
                req.SetRequestHeader("Content-Type", "text/plain");
                req.timeout = 15;
                yield return req.SendWebRequest();
                if (req.result == UnityEngine.Networking.UnityWebRequest.Result.Success) queue.RemoveRange(0, Mathf.Min(n, queue.Count));
            }
        }

        public void Event(string name, params (string key, object value)[] parameters)
        {
            if (string.IsNullOrEmpty(name)) return;
            Enqueue(name, parameters);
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
        private float nextFlush = 30f;
        private void Start() { if (Services.Analytics != null) Services.Analytics.Event(AnalyticsEvents.SessionStart); }
        private void Update()
        {
            if (Time.unscaledTime < nextFlush) return;
            nextFlush = Time.unscaledTime + 30f;
            StartCoroutine(AnalyticsService.Flush());
        }
        private void OnApplicationPause(bool paused) { if (paused) { AnalyticsService.SaveStats(); StartCoroutine(AnalyticsService.Flush()); } }
        private static void OnLevelStarted(int level)
        {
            if (Services.Analytics != null) Services.Analytics.Event(AnalyticsEvents.LevelStart, ("level", level));
        }
    }
}
