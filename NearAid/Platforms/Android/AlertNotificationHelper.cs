using Android.App;
using Android.Content;
using AndroidX.Core.App;

namespace NearAid.Platforms.Android;

/// <summary>
/// Student C – Milestone 3: High-priority emergency alert notification with
/// Accept / Decline actions that work even when the app is backgrounded or closed.
/// </summary>
public static class AlertNotificationHelper
{
    public const string ChannelId = "nearaid_alerts";
    public const string ActionAccept = "com.companyname.nearaid.ACTION_ALERT_ACCEPT";
    public const string ActionDecline = "com.companyname.nearaid.ACTION_ALERT_DECLINE";
    public const string ExtraAlertId = "alert_id";

    public static void ShowIncomingAlert(Context context, int alertId, string emergencyType, double distanceMeters)
    {
        var flags = CheckInNotificationHelper.GetPendingIntentFlags();

        var acceptIntent = new Intent(context, typeof(AlertActionReceiver))
            .SetAction(ActionAccept)
            .PutExtra(ExtraAlertId, alertId);
        var acceptPending = PendingIntent.GetBroadcast(context, alertId * 10 + 1, acceptIntent, flags);

        var declineIntent = new Intent(context, typeof(AlertActionReceiver))
            .SetAction(ActionDecline)
            .PutExtra(ExtraAlertId, alertId);
        var declinePending = PendingIntent.GetBroadcast(context, alertId * 10 + 2, declineIntent, flags);

        var tapIntent = new Intent(context, typeof(MainActivity))
            .SetFlags(ActivityFlags.SingleTop | ActivityFlags.ClearTop)
            .PutExtra(ExtraAlertId, alertId);
        var tapPending = PendingIntent.GetActivity(context, alertId * 10 + 3, tapIntent, flags);

        var distanceText = $"~{Math.Max(50, (int)Math.Round(distanceMeters))} m away";
        var builder = new NotificationCompat.Builder(context, ChannelId)
            .SetSmallIcon(global::Android.Resource.Drawable.IcDialogAlert)
            .SetContentTitle("Emergency Alert Nearby")
            .SetContentText($"{emergencyType} • {distanceText}")
            .SetPriority(NotificationCompat.PriorityHigh)
            .SetCategory(NotificationCompat.CategoryAlarm)
            .SetAutoCancel(true)
            .SetContentIntent(tapPending)
            .AddAction(global::Android.Resource.Drawable.IcMenuCall, "Accept", acceptPending)
            .AddAction(global::Android.Resource.Drawable.IcMenuCloseClearCancel, "Decline", declinePending);

        var notification = builder.Build();
        if (notification is not null)
        {
            NotificationManagerCompat.From(context).Notify(GetNotificationId(alertId), notification);
        }
    }

    public static void ShowActionResult(Context context, int alertId, string title, string message)
    {
        var builder = new NotificationCompat.Builder(context, ChannelId)
            .SetSmallIcon(global::Android.Resource.Drawable.IcDialogInfo)
            .SetContentTitle(title)
            .SetContentText(message)
            .SetPriority(NotificationCompat.PriorityHigh)
            .SetAutoCancel(true);

        var notification = builder.Build();
        if (notification is not null)
        {
            NotificationManagerCompat.From(context).Notify(GetNotificationId(alertId), notification);
        }
    }

    public static void Cancel(Context context, int alertId)
    {
        NotificationManagerCompat.From(context).Cancel(GetNotificationId(alertId));
    }

    private static int GetNotificationId(int alertId) => 3000 + (alertId % 10000);
}
