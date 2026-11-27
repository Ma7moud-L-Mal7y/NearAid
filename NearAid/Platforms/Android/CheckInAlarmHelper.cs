using Android.App;
using Android.Content;

namespace NearAid.Platforms.Android;

/// <summary>
/// Schedules and cancels a repeating hourly alarm using <see cref="AlarmManager"/>.
/// Each alarm fires <see cref="CheckInReceiver"/> which re-shows the check-in notification.
/// 
/// Uses <c>SetInexactRepeating</c> with <c>IntervalHour</c> so the system can batch
/// alarms for battery efficiency (acceptable for the hourly-precision requirement).
/// </summary>
public static class CheckInAlarmHelper
{
    private const int AlarmRequestCode = 3001;

    /// <summary>
    /// Schedule the repeating hourly alarm. The first trigger is one hour from now.
    /// </summary>
    public static void ScheduleAlarm(Context context)
    {
        var alarmManager = (AlarmManager?)context.GetSystemService(Context.AlarmService);
        if (alarmManager is null)
            return;

        var intent = new Intent(context, typeof(CheckInReceiver));
        intent.SetAction(CheckInReceiver.ActionAlarm);

        var pending = PendingIntent.GetBroadcast(
            context, AlarmRequestCode, intent,
            CheckInNotificationHelper.GetPendingIntentFlags());

        if (pending is null)
            return;

        var triggerAtMillis = Java.Lang.JavaSystem.CurrentTimeMillis() + AlarmManager.IntervalHour;

        alarmManager.SetInexactRepeating(
            AlarmType.RtcWakeup,
            triggerAtMillis,
            AlarmManager.IntervalHour,
            pending);

        System.Diagnostics.Debug.WriteLine("[NearAid.CheckIn] Hourly alarm scheduled.");
    }

    /// <summary>
    /// Cancel the repeating hourly alarm.
    /// </summary>
    public static void CancelAlarm(Context context)
    {
        var alarmManager = (AlarmManager?)context.GetSystemService(Context.AlarmService);
        if (alarmManager is null)
            return;

        var intent = new Intent(context, typeof(CheckInReceiver));
        intent.SetAction(CheckInReceiver.ActionAlarm);

        var pending = PendingIntent.GetBroadcast(
            context, AlarmRequestCode, intent,
            CheckInNotificationHelper.GetPendingIntentFlags());

        if (pending is not null)
        {
            alarmManager.Cancel(pending);
            pending.Cancel();
        }

        System.Diagnostics.Debug.WriteLine("[NearAid.CheckIn] Hourly alarm cancelled.");
    }
}
