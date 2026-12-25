using System;
using System.Collections;
using Alhaq.Core;
using UnityEngine;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
using Unity.Notifications;
#endif

namespace Alhaq.Game.Meta
{
    /// <summary>
    /// The phone's reminders (Core/Reminders says which and when), through Unity's Mobile Notifications package (2.5, its
    /// unified NotificationCenter). Everything is scheduled on the phone; nothing goes through a server. When the game goes
    /// to the background the reminders are set again from the save; when it comes back they are all taken off, so a player
    /// who is playing is never reminded. The system's permission is asked for only after the player said yes to the
    /// game's own question (Cards.AskReminders), never on the first launch (iOS: RequestAuthorizationOnAppLaunch is off).
    /// In the Editor it does nothing.
    /// </summary>
    public static class Notifications
    {
        static bool _ready;

        public static void Init()
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            try
            {
                var args = NotificationCenterArgs.Default;
                args.AndroidChannelId = "reminders";
                args.AndroidChannelName = "التذكيرات";
                args.AndroidChannelDescription = "الهدية اليومية والمهمات";
                NotificationCenter.Initialize(args);
                _ready = true;
            }
            catch (Exception e) { Debug.LogWarning("[Alhaq] notifications off: " + e.Message); }
#endif
        }

        /// <summary>Ask the system for permission (iOS's alert; Android 13's). done(true) when reminders may be shown.</summary>
        public static IEnumerator Ask(Action<bool> done)
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (!_ready) { done?.Invoke(false); yield break; }
            var req = NotificationCenter.RequestPermission();
            yield return req;
            done?.Invoke(req.Status == NotificationsPermissionStatus.Granted);
#else
            yield return null;
            done?.Invoke(true);
#endif
        }

        /// <summary>The game goes to the background: put the reminders on the phone (all off when the player turned them off).</summary>
        public static void Schedule(Profile p, DateTime now)
        {
            if (!_ready) return;
            Clear();
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            try
            {
                foreach (var r in Reminders.For(p, now))
                {
                    var n = new Notification { Title = r.title, Text = r.text, ShowInForeground = false };
                    NotificationCenter.ScheduleNotification(n, new NotificationDateTimeSchedule(r.at));
                }
            }
            catch (Exception e) { Debug.LogWarning("[Alhaq] reminders not set: " + e.Message); }
#endif
        }

        /// <summary>The game is in front again: no reminder left waiting or showing.</summary>
        public static void Clear()
        {
            if (!_ready) return;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            try
            {
                NotificationCenter.CancelAllScheduledNotifications();
                NotificationCenter.CancelAllDeliveredNotifications();
                NotificationCenter.ClearBadge();
            }
            catch (Exception e) { Debug.LogWarning("[Alhaq] reminders not cleared: " + e.Message); }
#endif
        }
    }
}
