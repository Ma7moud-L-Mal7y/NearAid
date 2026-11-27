using Android.App;
using Android.Content;
using AndroidX.Core.App;

namespace NearAid.Platforms.Android;

/// <summary>
/// Builds and shows/cancels the persistent hourly check-in notification.
/// The notification has two action buttons: "Update location" and "Dismiss".
/// Each action is handled by <see cref="CheckInReceiver"/>.
/// </summary>
public static class CheckInNotificationHelper
{
    public const string ChannelId = "nearaid_checkin";
    public const int NotificationId = 2001;

    public const string ActionUpdate = "com.companyname.nearaid.ACTION_CHECKIN_UPDATE";
    public const string ActionDismiss = "com.companyname.nearaid.ACTION_CHECKIN_DISMISS";

    /// <summary>
    /// Create the check-in notification channel (Android 8+).
    /// Called once from <see cref="MainActivity.OnCreate"/>.
    /// </summary>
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
            Description = "Reminds available medics to update their location every hour."
        };
        manager.CreateNotificationChannel(channel);
    }

    /// <summary>
    /// Returns <see cref="PendingIntentFlags.UpdateCurrent"/> with <see cref="PendingIntentFlags.Immutable"/>
    /// on Android 6.0 (API 23) and above.
    /// </summary>
    internal static PendingIntentFlags GetPendingIntentFlags() =>
        OperatingSystem.IsAndroidVersionAtLeast(23)
            ? PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable
            : PendingIntentFlags.UpdateCurrent;

    /// <summary>
    /// Show (or update) the persistent check-in notification.
    /// </summary>
    public static void Show(Context context)
    {
        var flags = GetPendingIntentFlags();

        var updateIntent = new Intent(context, typeof(CheckInReceiver));
        updateIntent.SetAction(ActionUpdate);
        var updatePending = PendingIntent.GetBroadcast(context, 0, updateIntent, flags);

        var dismissIntent = new Intent(context, typeof(CheckInReceiver));
        dismissIntent.SetAction(ActionDismiss);
        var dismissPending = PendingIntent.GetBroadcast(context, 1, dismissIntent, flags);

        var builder = new NotificationCompat.Builder(context, ChannelId);
        builder.SetSmallIcon(global::Android.Resource.Drawable.IcDialogInfo);
        builder.SetContentTitle("NearAid Check-in");
        builder.SetContentText("You are available. Tap Update to refresh your location.");
        builder.SetOngoing(true); // persistent until dismissed
        builder.SetAutoCancel(false);
        builder.AddAction(global::Android.Resource.Drawable.IcMenuMyPlaces, "Update location", updatePending);
        builder.AddAction(global::Android.Resource.Drawable.IcMenuCloseClearCancel, "Dismiss", dismissPending);
        builder.SetPriority(NotificationCompat.PriorityDefault);

        var notification = builder.Build();
        if (notification is not null)
        {
            NotificationManagerCompat.From(context)?.Notify(NotificationId, notification);
        }
    }

    /// <summary>
    /// Cancel the check-in notification.
    /// </summary>
    public static void Cancel(Context context)
    {
        NotificationManagerCompat.From(context).Cancel(NotificationId);
    }
}
