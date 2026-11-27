namespace NearAid.Services;

/// <summary>
/// Cross-platform entry point for the hourly check-in cycle.
/// Delegates to Android-specific helpers on Android; on other platforms (future),
/// the platform code would differ.
/// </summary>
public class CheckInService : ICheckInService
{
    public bool IsRunning { get; private set; }

    public void StartCheckIn()
    {
        if (IsRunning)
            return;

        IsRunning = true;

#if ANDROID
        var context = global::Android.App.Application.Context;
        NearAid.Platforms.Android.CheckInNotificationHelper.Show(context);
        NearAid.Platforms.Android.CheckInAlarmHelper.ScheduleAlarm(context);
#endif
    }

    public void StopCheckIn()
    {
        if (!IsRunning)
            return;

        IsRunning = false;

#if ANDROID
        var context = global::Android.App.Application.Context;
        NearAid.Platforms.Android.CheckInNotificationHelper.Cancel(context);
        NearAid.Platforms.Android.CheckInAlarmHelper.CancelAlarm(context);
#endif
    }

    /// <summary>
    /// Called by <see cref="NearAid.Platforms.Android.CheckInReceiver"/> when the
    /// user taps "Dismiss" on the notification (external to the ViewModel).
    /// </summary>
    public void OnDismissedExternally()
    {
        IsRunning = false;
    }
}
