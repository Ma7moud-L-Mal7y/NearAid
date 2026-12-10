using Android.App;
using Android.Content;
using AndroidX.Core.App;

namespace NearAid.Platforms.Android;

public static class CheckInNotificationHelper
{
    public const string ChannelId = "nearaid_checkin";
    public const int NotificationId = 2001;
    public const int StatusNotificationId = 2002;

    public const string ActionUpdate = "com.companyname.nearaid.ACTION_CHECKIN_UPDATE";
    public const string ActionDismiss = "com.companyname.nearaid.ACTION_CHECKIN_DISMISS";

    public static void CreateChannel(Context context)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26))
            return;

        var manager = (NotificationManager?)context.GetSystemService(Context.NotificationService);
        if (manager is null || manager.GetNotificationChannel(ChannelId) is not null)
            return;

        var channel = new NotificationChannel(
            ChannelId,
            "Hourly Check-in",
            NotificationImportance.Default)
        {
            Description = "Reminds available medics to update their location."
        };
        manager.CreateNotificationChannel(channel);
    }

    internal static PendingIntentFlags GetPendingIntentFlags() =>
        OperatingSystem.IsAndroidVersionAtLeast(23)
            ? PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable
            : PendingIntentFlags.UpdateCurrent;

    public static void Show(Context context)
    {
        var flags = GetPendingIntentFlags();

        var updateIntent = new Intent(context, typeof(CheckInReceiver)).SetAction(ActionUpdate);
        var updatePending = PendingIntent.GetBroadcast(context, 0, updateIntent, flags);

        var dismissIntent = new Intent(context, typeof(CheckInReceiver)).SetAction(ActionDismiss);
        var dismissPending = PendingIntent.GetBroadcast(context, 1, dismissIntent, flags);

        var builder = new NotificationCompat.Builder(context, ChannelId)
            .SetSmallIcon(global::Android.Resource.Drawable.IcDialogInfo)
            .SetContentTitle("NearAid Check-in")
            .SetContentText("You are available. Tap Update to refresh your location.")
            .SetOngoing(true)
            .SetAutoCancel(false)
            .AddAction(global::Android.Resource.Drawable.IcMenuMyPlaces, "Update location", updatePending)
            .AddAction(global::Android.Resource.Drawable.IcMenuCloseClearCancel, "Dismiss", dismissPending)
            .SetPriority(NotificationCompat.PriorityDefault);

        var notification = builder.Build();
        if (notification is not null)
        {
            NotificationManagerCompat.From(context).Notify(NotificationId, notification);
        }
    }

    public static void Cancel(Context context)
    {
        NotificationManagerCompat.From(context).Cancel(NotificationId);
    }
}
