using System;
using System.Collections;
using UnityEngine;
using WhiskerSlope.Core;
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
#if UNITY_IOS
using Unity.Notifications.iOS;
#else
using Unity.Notifications.Android;
#endif
#endif

namespace WhiskerSlope.Meta
{
    /// Local (offline) reminders: "daily reward is ready" tomorrow evening and a comeback nudge after 3 days.
    /// Re-scheduled every time the app goes to the background, cleared when it comes back.
    public sealed class Notifier : MonoBehaviour
    {
        static Notifier inst;
        public static void Ensure()
        {
            if (inst != null) return;
            var go = new GameObject("WhiskerSlope.Notifier");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<Notifier>();
        }

#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
        IEnumerator Start()
        {
#if UNITY_ANDROID
            AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel
            { Id = "ws_default", Name = "Whisker Slope", Importance = Importance.Default, Description = "Reminders" });
            var req = new PermissionRequest();
            while (req.Status == PermissionStatus.RequestPending) yield return null;
#else
            using (var req = new AuthorizationRequest(AuthorizationOption.Alert | AuthorizationOption.Badge | AuthorizationOption.Sound, true))
            {
                while (!req.IsFinished) yield return null;
            }
#endif
            Cancel();
        }

        void OnApplicationPause(bool paused) { if (paused) Schedule(); else Cancel(); }
        void OnApplicationQuit() { Schedule(); }

        void Cancel()
        {
#if UNITY_ANDROID
            AndroidNotificationCenter.CancelAllScheduledNotifications();
#else
            iOSNotificationCenter.RemoveAllScheduledNotifications();
            iOSNotificationCenter.ApplicationBadge = 0;
#endif
        }

        void Schedule()
        {
            Cancel();
            DateTime now = DateTime.Now;
            DateTime tomorrow19 = now.Date.AddDays(1).AddHours(19);
            Send("daily", Services.T("notif.daily.title"), Services.T("notif.daily.body"), tomorrow19);
            Send("back", Services.T("notif.back.title"), Services.T("notif.back.body"), now.Date.AddDays(3).AddHours(18));
        }

        void Send(string id, string title, string body, DateTime when)
        {
            if (when <= DateTime.Now) return;
#if UNITY_ANDROID
            AndroidNotificationCenter.SendNotification(new AndroidNotification { Title = title, Text = body, FireTime = when }, "ws_default");
#else
            iOSNotificationCenter.ScheduleNotification(new iOSNotification
            {
                Identifier = "ws_" + id, Title = title, Body = body, ShowInForeground = false,
                Trigger = new iOSNotificationTimeIntervalTrigger { TimeInterval = when - DateTime.Now, Repeats = false }
            });
#endif
        }
#endif
    }
}
