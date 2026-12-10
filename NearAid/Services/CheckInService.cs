namespace NearAid.Services;

/// <summary>
/// Cross-platform entry point for the hourly check-in cycle.
/// Persists active state so boot reschedule and app restarts are consistent.
/// </summary>
public class CheckInService : ICheckInService
{
    private const string ActiveKey = "checkin_active";

    public bool IsRunning => IsActive();

    public static bool IsActive() => Preferences.Default.Get(ActiveKey, false);

    public static void SetActive(bool active) => Preferences.Default.Set(ActiveKey, active);

    public void StartCheckIn()
    {
        SetActive(true);

#if ANDROID
        var context = global::Android.App.Application.Context;
        NearAid.Platforms.Android.CheckInNotificationHelper.Show(context);
        NearAid.Platforms.Android.CheckInAlarmHelper.ScheduleAlarm(context);
#endif
    }

    public void StopCheckIn()
    {
        SetActive(false);

#if ANDROID
        var context = global::Android.App.Application.Context;
        NearAid.Platforms.Android.CheckInNotificationHelper.Cancel(context);
        NearAid.Platforms.Android.CheckInAlarmHelper.CancelAlarm(context);
#endif
    }
}
