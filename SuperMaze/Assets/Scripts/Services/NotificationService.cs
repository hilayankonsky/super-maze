using System;
using System.Collections;
using UnityEngine;
#if UNITY_ANDROID
using Unity.Notifications.Android;
#endif

// NotificationService.cs: the code from the slides ("A channel at start, the question later"
// and "Cancel, then schedule one"), with Android-only calls guarded so the Editor still runs.
public class NotificationService : INotificationService
{
    const string ChannelId = "reminders";
    const string AskedKey = "reminders_asked";

    readonly ISaveService save;
    readonly ISettingsService settings;

    public NotificationService(ISaveService save, ISettingsService settings)
    {
        this.save = save;
        this.settings = settings;
    }

    public bool ShouldAsk => save.GetInt(AskedKey, 0) == 0;

    // In Bootstrap, once. No channel = nothing shows.
    public void Init()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidNotificationCenter.RegisterNotificationChannel(
            new AndroidNotificationChannel(
                ChannelId, "Reminders",
                "When your lives are full",
                Importance.Default));
#endif
    }

    // After your own "Want a reminder?" screen
    public IEnumerator AskForPermission()
    {
        save.SetInt(AskedKey, 1);

#if UNITY_ANDROID && !UNITY_EDITOR
        var request = new PermissionRequest();
        while (request.Status == PermissionStatus.RequestPending)
            yield return null;

        settings.RemindersOn =
            request.Status == PermissionStatus.Allowed;
        Debug.Log($"Notifications: permission {request.Status}");
#else
        settings.RemindersOn = true;   // Editor: no system dialog
        Debug.Log("Notifications: RemindersOn = true (Editor)");
        yield break;
#endif
    }

    public void Decline()
    {
        save.SetInt(AskedKey, 1);
        settings.RemindersOn = false;
    }

    public void ScheduleReminder() // from OnApplicationPause(true)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidNotificationCenter.CancelAllNotifications();
        if (!settings.RemindersOn)
            return;

        // "Your lives are full" must be true when it shows:
        //  - lives missing: fire at the moment the last life comes back
        //  - lives already full: fire 24 hours later (they are still full then)
        int secondsUntilFull = Services.Lives?.SecondsUntilFull ?? 0;
        DateTime fullAt = secondsUntilFull > 0
            ? DateTime.Now.AddSeconds(secondsUntilFull)
            : DateTime.Now.AddHours(24);

        // Development builds: no 24-hour wait and no awake-hours shift, so you can test it.
        DateTime fireTime = Debug.isDebugBuild
            ? (secondsUntilFull > 0 ? fullAt : DateTime.Now.AddSeconds(30))
            : AwakeHours(fullAt);

        var reminder = new AndroidNotification
        {
            Title = "Your lives are full",
            Text = "Your next maze is waiting for you",
            FireTime = fireTime,
            SmallIcon = "icon_0",   // white on transparent (Assets/Art/NotificationIcons/NotificationSmallIcon)
            LargeIcon = "icon_1",   // our colorful logo (Assets/Art/NotificationIcons/NotificationLargeIcon)
        };
        AndroidNotificationCenter.SendNotification(reminder, ChannelId);
        Debug.Log($"Notifications: reminder scheduled for {fireTime:HH:mm}");
#endif
    }

    // 09:00-22:00 only. Never wake anyone up.
    static DateTime AwakeHours(DateTime t) =>
        t.Hour < 9 ? t.Date.AddHours(9) :
        t.Hour >= 22 ? t.Date.AddDays(1).AddHours(9) : t;

    public void CancelAll() // on return
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidNotificationCenter.CancelAllNotifications();
#endif
    }
}
