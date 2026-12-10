using Android.App;
using Android.Content;

namespace NearAid.Platforms.Android;

/// <summary>
/// Schedules/cancels a battery-friendly inexact repeating check-in alarm.
/// </summary>
public static class CheckInAlarmHelper
{
    private const int AlarmRequestCode = 3001;

    public static void ScheduleAlarm(Context context)
    {
        var alarmManager = (AlarmManager?)context.GetSystemService(Context.AlarmService);
        if (alarmManager is null)
            return;

        var pending = CreatePendingIntent(context);
        if (pending is null)
            return;

        var triggerAtMillis = Java.Lang.JavaSystem.CurrentTimeMillis() + AlarmManager.IntervalHour;
        alarmManager.SetInexactRepeating(
            AlarmType.RtcWakeup,
            triggerAtMillis,
            AlarmManager.IntervalHour,
            pending);
    }

    public static void CancelAlarm(Context context)
    {
        var alarmManager = (AlarmManager?)context.GetSystemService(Context.AlarmService);
        if (alarmManager is null)
            return;

        var pending = CreatePendingIntent(context);
        if (pending is not null)
        {
            alarmManager.Cancel(pending);
            pending.Cancel();
        }
    }

    private static PendingIntent? CreatePendingIntent(Context context)
    {
        var intent = new Intent(context, typeof(CheckInReceiver)).SetAction(CheckInReceiver.ActionAlarm);
        return PendingIntent.GetBroadcast(
            context,
            AlarmRequestCode,
            intent,
            CheckInNotificationHelper.GetPendingIntentFlags());
    }
}
