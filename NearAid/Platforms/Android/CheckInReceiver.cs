using Android.Content;

namespace NearAid.Platforms.Android;

/// <summary>
/// Receives the "Update location" and "Dismiss" actions from the check-in notification,
/// as well as the hourly <see cref="AlarmManager"/> alarm that re-shows the notification.
/// </summary>
[BroadcastReceiver(Exported = false)]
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

    private static void HandleUpdate(Context context)
    {
        // Get the GPS fix and post it to the availability endpoint.
        // We run this on the main thread via MainThread.BeginInvokeOnMainThread
        // so we can use the MAUI DI container.
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                var locationService = IPlatformApplication.Current?.Services
                    .GetService<Services.ILocationService>();

                if (locationService is null)
                    return;

                var location = await locationService.GetCurrentLocationAsync();
                if (location is not null)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"[NearAid.CheckIn] Location updated: {location.Value.Latitude}, {location.Value.Longitude}");

                    // TODO: POST to the availability endpoint with the new lat/lon + auth token.
                    //       var session = IPlatformApplication.Current?.Services
                    //           .GetService<Services.ISessionService>();
                    //       await httpClient.PostAsync($"/api/availability?lat={loc.Lat}&lon={loc.Lon}",
                    //           new StringContent(""), ...);
                }

                // Re-show the notification to confirm the action.
                CheckInNotificationHelper.Show(context);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[NearAid.CheckIn] Update error: {ex.Message}");
            }
        });
    }

    private static void HandleDismiss(Context context)
    {
        // Cancel notification and stop the alarm cycle.
        CheckInNotificationHelper.Cancel(context);
        CheckInAlarmHelper.CancelAlarm(context);

        // Also update the in-memory service if available.
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var checkIn = IPlatformApplication.Current?.Services
                .GetService<Services.ICheckInService>();
            (checkIn as Services.CheckInService)?.OnDismissedExternally();
        });
    }

    private static void HandleAlarm(Context context)
    {
        // The hourly alarm fired: re-show the check-in notification.
        CheckInNotificationHelper.Show(context);
    }
}
