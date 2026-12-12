using System;
using System.Collections;
using UnityEngine;
#if UNITY_ANDROID
using Unity.Notifications.Android;
#endif

namespace ColorFusion.Services
{
    /// <summary>
    /// Schedules local on-device retention notifications for Color Fusion:
    /// 1. Morning New Daily Puzzle Alert (9:00 AM local time, repeating daily)
    /// 2. Evening Daily Puzzle & Streak Reminder (7:00 PM local time, repeating daily)
    /// 3. Daily Gift Ready (10:00 AM next day after claiming)
    /// 4. Inactivity Comeback Nudges (3 days and 7 days after last session)
    /// </summary>
    public class NotificationService : MonoBehaviour
    {
        public static NotificationService Instance { get; private set; }

        private const string ChannelId = "color_fusion_reminders";
        private const string RemindersPrefKey = "CF_DailyReminders";
        private const string PermissionAskedPrefKey = "CF_NotifPermissionAsked";
        private const string ExplicitIdsMigratedPrefKey = "CF_NotifExplicitIdsV1";
        private const string DailyLastDateKey = "CF_DailyCompletedDate";
        private const string DailyStreakKey = "CF_DailyStreak";
        private const string DailyGiftDateKey = "CF_DailyGiftLastDate";

        private const int MorningDailyNotificationId = 1001;
        private const int EveningDailyNotificationId = 1002;
        private const int DailyGiftNotificationId = 1003;
        private const int ComebackDay3NotificationId = 1004;
        private const int ComebackDay7NotificationId = 1005;

        private bool _initialized;

        public static NotificationService EnsureInstance()
        {
            if (Instance != null) return Instance;
            Instance = FindAnyObjectByType<NotificationService>(FindObjectsInactive.Include);
            if (Instance != null) return Instance;

            var go = new GameObject("NotificationService");
            DontDestroyOnLoad(go);
            return go.AddComponent<NotificationService>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Initialize();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            if (IsRemindersEnabled())
            {
                RequestPermissionIfNeededAndSchedule(promptIfFirstTime: true);
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            RefreshSchedules();
        }

        public bool IsRemindersEnabled()
        {
            return PlayerPrefs.GetInt(RemindersPrefKey, 1) == 1;
        }

        public void SetRemindersEnabled(bool enabled)
        {
            PlayerPrefs.SetInt(RemindersPrefKey, enabled ? 1 : 0);
            PlayerPrefs.Save();

            if (enabled)
            {
                RequestPermissionIfNeededAndSchedule(promptIfFirstTime: true, forcePromptIfDenied: true);
            }
            else
            {
                CancelAll();
            }
        }

        public void RefreshSchedules()
        {
            Initialize();
            if (!IsRemindersEnabled())
            {
                CancelAll();
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            if (AndroidNotificationCenter.UserPermissionToPost == PermissionStatus.Allowed)
            {
                ScheduleAll();
            }
#endif
        }

        private void Initialize()
        {
            if (_initialized) return;
            _initialized = true;

#if UNITY_ANDROID && !UNITY_EDITOR
            var channel = new AndroidNotificationChannel
            {
                Id = ChannelId,
                Name = "Daily Puzzle & Reminders",
                Importance = Importance.Default,
                Description = "Daily puzzle reminders, streak alerts, and gift notifications."
            };
            AndroidNotificationCenter.RegisterNotificationChannel(channel);
#endif
        }

        private void RequestPermissionIfNeededAndSchedule(bool promptIfFirstTime, bool forcePromptIfDenied = false)
        {
            Initialize();

#if UNITY_ANDROID && !UNITY_EDITOR
            var status = AndroidNotificationCenter.UserPermissionToPost;
            if (status == PermissionStatus.Allowed)
            {
                ScheduleAll();
                return;
            }

            bool alreadyAsked = PlayerPrefs.GetInt(PermissionAskedPrefKey, 0) == 1;
            if (status == PermissionStatus.NotRequested || (!alreadyAsked && promptIfFirstTime))
            {
                PlayerPrefs.SetInt(PermissionAskedPrefKey, 1);
                PlayerPrefs.Save();
                StartCoroutine(RequestPermissionCoroutine(openSettingsIfBlocked: forcePromptIfDenied));
            }
            else if (forcePromptIfDenied)
            {
                if (status == PermissionStatus.NotificationsBlockedForApp)
                {
                    AndroidNotificationCenter.OpenNotificationSettings(ChannelId);
                }
                else
                {
                    StartCoroutine(RequestPermissionCoroutine(openSettingsIfBlocked: true));
                }
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private IEnumerator RequestPermissionCoroutine(bool openSettingsIfBlocked = false)
        {
            var request = new PermissionRequest();
            while (request.Status == PermissionStatus.RequestPending)
            {
                yield return null;
            }

            if (request.Status == PermissionStatus.Allowed)
            {
                ScheduleAll();
            }
            else if (openSettingsIfBlocked)
            {
                AndroidNotificationCenter.OpenNotificationSettings();
            }
        }
#endif

        public void CancelAll()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidNotificationCenter.CancelAllScheduledNotifications();
            AndroidNotificationCenter.CancelScheduledNotification(MorningDailyNotificationId);
            AndroidNotificationCenter.CancelScheduledNotification(EveningDailyNotificationId);
            AndroidNotificationCenter.CancelScheduledNotification(DailyGiftNotificationId);
            AndroidNotificationCenter.CancelScheduledNotification(ComebackDay3NotificationId);
            AndroidNotificationCenter.CancelScheduledNotification(ComebackDay7NotificationId);
            AndroidNotificationCenter.CancelAllDisplayedNotifications();
#endif
        }

        private void ScheduleAll()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidNotificationCenter.CancelAllDisplayedNotifications();

            if (PlayerPrefs.GetInt(ExplicitIdsMigratedPrefKey, 0) == 0)
            {
                AndroidNotificationCenter.CancelAllScheduledNotifications();
                PlayerPrefs.SetInt(ExplicitIdsMigratedPrefKey, 1);
                PlayerPrefs.Save();
            }

            DateTime now = DateTime.Now;
            string todayUtc = DateTime.UtcNow.ToString("yyyyMMdd");
            bool dailyCompletedToday = PlayerPrefs.GetString(DailyLastDateKey, "") == todayUtc;
            int streak = PlayerPrefs.GetInt(DailyStreakKey, 0);

            DateTime morningTarget = new DateTime(now.Year, now.Month, now.Day, 9, 0, 0);
            if (dailyCompletedToday || now >= morningTarget)
            {
                morningTarget = morningTarget.AddDays(1);
            }

            ScheduleNotification(
                MorningDailyNotificationId,
                "New Daily Color Puzzle is Ready!",
                "Today's Color Fusion Daily Puzzle is live. Mix your way to the target!",
                morningTarget,
                TimeSpan.FromDays(1));

            DateTime eveningTarget = new DateTime(now.Year, now.Month, now.Day, 19, 0, 0);
            if (dailyCompletedToday || now >= eveningTarget)
            {
                eveningTarget = eveningTarget.AddDays(1);
            }

            string dailyTitle = streak >= 2
                ? $"Keep Your {streak}-Day Streak!"
                : "Don't Miss Today's Daily Puzzle!";
            string dailyBody = streak >= 2
                ? "Today's Color Puzzle is waiting — fuse colors to keep your streak alive."
                : "You still have time to beat today's Color Fusion Daily Puzzle!";

            ScheduleNotification(EveningDailyNotificationId, dailyTitle, dailyBody, eveningTarget, TimeSpan.FromDays(1));

            bool giftClaimedToday = PlayerPrefs.GetString(DailyGiftDateKey, "") == todayUtc;
            if (giftClaimedToday)
            {
                DateTime giftTarget = new DateTime(now.Year, now.Month, now.Day, 10, 0, 0).AddDays(1);
                ScheduleNotification(
                    DailyGiftNotificationId,
                    "Your Daily Gift is Ready!",
                    "Claim free boosters to power up your next Color Fusion run.",
                    giftTarget);
            }
            else
            {
                AndroidNotificationCenter.CancelScheduledNotification(DailyGiftNotificationId);
            }

            DateTime day3 = new DateTime(now.Year, now.Month, now.Day, 18, 0, 0).AddDays(3);
            ScheduleNotification(
                ComebackDay3NotificationId,
                "Ready for a Quick Puzzle?",
                "Jump back into Stage Adventure or beat your Classic Color Fusion best!",
                day3);

            DateTime day7 = new DateTime(now.Year, now.Month, now.Day, 18, 0, 0).AddDays(7);
            ScheduleNotification(
                ComebackDay7NotificationId,
                "Your Colors Miss You!",
                "Come back and trigger a Supernova in Color Fusion.",
                day7);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void ScheduleNotification(int id, string title, string text, DateTime fireTime, TimeSpan? repeatInterval = null)
        {
            if (fireTime <= DateTime.Now) return;

            var notification = new AndroidNotification
            {
                Title = title,
                Text = text,
                FireTime = fireTime,
                RepeatInterval = repeatInterval
            };
            AndroidNotificationCenter.SendNotificationWithExplicitID(notification, ChannelId, id);
        }
#endif
    }
}
