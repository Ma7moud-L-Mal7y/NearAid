using Android.App;
using Android.Content;
using AndroidX.Core.App;
using NearAid.Services;

namespace NearAid.Platforms.Android;

/// <summary>
/// Handles check-in notification actions and hourly alarm reappearance.
/// </summary>
[BroadcastReceiver(Enabled = true, Exported = false)]
[IntentFilter(new[] { CheckInNotificationHelper.ActionUpdate, CheckInNotificationHelper.ActionDismiss, ActionAlarm })]
public class CheckInReceiver : BroadcastReceiver
{
    public const string ActionAlarm = "com.companyname.nearaid.ACTION_CHECKIN_ALARM";

    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent?.Action is null)
            return;

        switch (intent.Action)
        {
            case CheckInNotificationHelper.ActionUpdate:
                HandleUpdate(context);
                break;
            case CheckInNotificationHelper.ActionDismiss:
                HandleDismiss(context);
                break;
            case ActionAlarm:
                HandleAlarm(context);
                break;
        }
    }

    private void HandleUpdate(Context context)
    {
        var pendingResult = GoAsync();
        _ = Task.Run(async () =>
        {
            try
            {
                var services = IPlatformApplication.Current?.Services;
                var session = services?.GetService<ISessionService>();
                var locationService = services?.GetService<ILocationService>();
                var availabilityApi = services?.GetService<IAvailabilityApi>();

                if (session is null || locationService is null || availabilityApi is null)
                {
                    Notify(context, "NearAid Check-in", "App is not ready. Open NearAid and try again.");
                    return;
                }

                await session.LoadSessionAsync();
                if (!session.IsSignedIn || string.IsNullOrWhiteSpace(session.Token))
                {
                    Notify(context, "NearAid Check-in", "Session expired. Open NearAid and sign in again.");
                    CheckInService.SetActive(false);
                    CheckInNotificationHelper.Cancel(context);
                    CheckInAlarmHelper.CancelAlarm(context);
                    return;
                }

                var location = await locationService.GetCurrentLocationAsync();
                if (location is null)
                {
                    Notify(context, "NearAid Check-in", "Could not get your location. Turn on GPS and try again.");
                    CheckInNotificationHelper.Show(context);
                    return;
                }

                var result = await availabilityApi.UpdateAvailabilityAsync(location.Value.Latitude, location.Value.Longitude, true);
                if (result.Success)
                {
                    Notify(context, "NearAid Check-in", "Your location was updated. You are available for the current hour.");
                    CheckInNotificationHelper.Show(context);
                    return;
                }

                if (result.Unauthorized)
                {
                    await session.ClearSessionAsync();
                    CheckInService.SetActive(false);
                    CheckInNotificationHelper.Cancel(context);
                    CheckInAlarmHelper.CancelAlarm(context);
                    Notify(context, "NearAid Check-in", "Session expired. Open NearAid and sign in again.");
                    return;
                }

                Notify(context, "NearAid Check-in", result.ErrorMessage ?? "Could not update availability. Try again.");
                CheckInNotificationHelper.Show(context);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[NearAid.CheckIn] Update error: {ex}");
                Notify(context, "NearAid Check-in", "Could not update availability. Check your connection.");
                CheckInNotificationHelper.Show(context);
            }
            finally
            {
                pendingResult?.Finish();
            }
        });
    }

    private static void HandleDismiss(Context context)
    {
        CheckInNotificationHelper.Cancel(context);
        CheckInAlarmHelper.CancelAlarm(context);
        CheckInService.SetActive(false);

        // Best effort: mark unavailable on server (no blocking of dismiss UX).
        _ = Task.Run(async () =>
        {
            try
            {
                var services = IPlatformApplication.Current?.Services;
                var session = services?.GetService<ISessionService>();
                var availabilityApi = services?.GetService<IAvailabilityApi>();
                var locationService = services?.GetService<ILocationService>();
                if (session is null || availabilityApi is null) return;

                await session.LoadSessionAsync();
                if (!session.IsSignedIn) return;

                var loc = locationService is null ? null : await locationService.GetCurrentLocationAsync();
                var lat = loc?.Latitude ?? 0;
                var lon = loc?.Longitude ?? 0;
                await availabilityApi.UpdateAvailabilityAsync(lat, lon, false);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[NearAid.CheckIn] Dismiss update error: {ex.Message}");
            }
        });
    }

    private static void HandleAlarm(Context context)
    {
        if (!CheckInService.IsActive())
            return;

        if (IsInQuietHours(DateTime.Now.TimeOfDay))
        {
            CheckInNotificationHelper.Cancel(context);
            return;
        }

        CheckInNotificationHelper.Show(context);
    }

    private static bool IsInQuietHours(TimeSpan now)
    {
        if (!Preferences.Default.Get("quiet_hours_enabled", false))
            return false;

        var start = TimeSpan.FromMinutes(Preferences.Default.Get("quiet_hours_start_minutes", 22 * 60));
        var end = TimeSpan.FromMinutes(Preferences.Default.Get("quiet_hours_end_minutes", 8 * 60));

        // Handles overnight windows like 22:00 -> 08:00 as well as same-day windows.
        return start <= end
            ? now >= start && now < end
            : now >= start || now < end;
    }

    private static void Notify(Context context, string title, string message)
    {
        var builder = new NotificationCompat.Builder(context, CheckInNotificationHelper.ChannelId);
        builder.SetSmallIcon(global::Android.Resource.Drawable.IcDialogInfo);
        builder.SetContentTitle(title);
        builder.SetContentText(message);
        builder.SetStyle(new NotificationCompat.BigTextStyle().BigText(message));
        builder.SetAutoCancel(true);
        builder.SetPriority((int)NotificationCompat.PriorityDefault);

        var notification = builder.Build();
        if (notification is not null)
        {
            NotificationManagerCompat.From(context).Notify(CheckInNotificationHelper.StatusNotificationId, notification);
        }
    }
}
