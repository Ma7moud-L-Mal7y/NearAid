using System.Net;
using Android.Content;
using NearAid.Services;

namespace NearAid.Platforms.Android;

/// <summary>
/// Student C – Milestone 3: Handles Accept / Decline notification actions directly in the background
/// without requiring the UI activity to be open (no Android 12+ notification trampoline).
/// </summary>
[BroadcastReceiver(Enabled = true, Exported = false)]
public class AlertActionReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null)
            return;

        var action = intent.Action;
        var alertId = intent.GetIntExtra(AlertNotificationHelper.ExtraAlertId, 0);
        if (alertId <= 0 || (action != AlertNotificationHelper.ActionAccept && action != AlertNotificationHelper.ActionDecline))
            return;

        var pendingResult = GoAsync();
        _ = Task.Run(async () =>
        {
            try
            {
                var token = await SecureStorage.Default.GetAsync("auth_token");
                if (string.IsNullOrWhiteSpace(token))
                {
                    AlertNotificationHelper.ShowActionResult(context, alertId, "Sign in required", "Open NearAid to sign in before responding.");
                    return;
                }

                using var client = ApiHttpClientFactory.Create();
                ApiHttpClientFactory.ApplyBearerToken(client, token);

                var endpoint = action == AlertNotificationHelper.ActionAccept
                    ? $"/api/alerts/{alertId}/accept"
                    : $"/api/alerts/{alertId}/decline";

                var response = await client.PostAsync(endpoint, null);

                if (action == AlertNotificationHelper.ActionAccept)
                {
                    if (response.IsSuccessStatusCode)
                    {
                        AlertNotificationHelper.ShowActionResult(context, alertId, "Alert Accepted", "Open NearAid to view the requester's location.");
                    }
                    else if (response.StatusCode == HttpStatusCode.Conflict)
                    {
                        AlertNotificationHelper.ShowActionResult(context, alertId, "Alert Unavailable", "Another medic has already accepted this alert.");
                    }
                    else if (response.StatusCode == HttpStatusCode.Unauthorized)
                    {
                        AlertNotificationHelper.ShowActionResult(context, alertId, "Session Expired", "Open NearAid to sign in again.");
                    }
                    else
                    {
                        AlertNotificationHelper.ShowActionResult(context, alertId, "Accept Failed", $"Server returned {(int)response.StatusCode}.");
                    }
                }
                else
                {
                    AlertNotificationHelper.Cancel(context, alertId);
                }
            }
            catch (Exception ex)
            {
                global::Android.Util.Log.Error("NearAid.AlertAction", ex.ToString());
                AlertNotificationHelper.ShowActionResult(context, alertId, "Network Error", "Could not reach NearAid server.");
            }
            finally
            {
                pendingResult?.Finish();
            }
        });
    }
}
