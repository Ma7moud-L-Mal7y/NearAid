using Android.App;
using Android.Content;
using NearAid.Services;

namespace NearAid.Platforms.Android;

[BroadcastReceiver(Enabled = true, Exported = true, DirectBootAware = true)]
[IntentFilter(new[] { Intent.ActionBootCompleted, Intent.ActionLockedBootCompleted })]
public class BootReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent?.Action is null)
            return;

        if (intent.Action != Intent.ActionBootCompleted && intent.Action != Intent.ActionLockedBootCompleted)
            return;

        if (!CheckInService.IsActive())
            return;

        CheckInNotificationHelper.CreateChannel(context);
        CheckInNotificationHelper.Show(context);
        CheckInAlarmHelper.ScheduleAlarm(context);
    }
}
