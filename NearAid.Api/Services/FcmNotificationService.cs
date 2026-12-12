using Microsoft.EntityFrameworkCore;
using NearAid.Api.Data;

namespace NearAid.Api.Services;

/// <summary>
/// Sends push notifications via Firebase Cloud Messaging (FCM) HTTP v1 API.
/// In development/testing, this logs to the console instead of calling Firebase,
/// so the team can work without real FCM credentials.
///
/// Student C – Milestone 2: push on verification decision + status changes.
/// </summary>
public class FcmNotificationService
{
    private readonly AppDbContext _db;
    private readonly ILogger<FcmNotificationService> _logger;
    private readonly IConfiguration _config;

    public FcmNotificationService(AppDbContext db, ILogger<FcmNotificationService> logger, IConfiguration config)
    {
        _db = db;
        _logger = logger;
        _config = config;
    }

    /// <summary>
    /// Send a push notification to all registered devices of a given user.
    /// </summary>
    public async Task SendToUserAsync(string userId, string title, string body, Dictionary<string, string>? data = null, bool highPriority = false)
    {
        var tokens = await _db.DeviceTokens
            .Where(t => t.UserId == userId)
            .Select(t => t.Token)
            .ToListAsync();

        if (tokens.Count == 0)
        {
            _logger.LogWarning("[FCM] No device tokens found for user {UserId}, skipping push.", userId);
            return;
        }

        foreach (var token in tokens)
        {
            await SendToTokenAsync(token, title, body, data, highPriority);
        }
    }

    /// <summary>
    /// Send a push notification to a specific FCM token.
    /// In development, logs the payload instead of calling the real FCM API.
    /// </summary>
    private async Task SendToTokenAsync(string fcmToken, string title, string body, Dictionary<string, string>? data = null, bool highPriority = false)
    {
        var serverKey = _config["Firebase:ServerKey"];

        if (string.IsNullOrWhiteSpace(serverKey))
        {
            // Development mode: log instead of sending
            _logger.LogInformation(
                "[FCM-DEV] Would send {Priority} push to token={Token}: title=\"{Title}\", body=\"{Body}\", data={@Data}",
                highPriority ? "high-priority" : "normal",
                fcmToken[..Math.Min(12, fcmToken.Length)] + "...", title, body, data);
            return;
        }

        // Production: send via FCM legacy HTTP API
        // (In a real production app, switch to FCM HTTP v1 with service account credentials)
        using var client = new HttpClient();
        var payload = new
        {
            to = fcmToken,
            priority = highPriority ? "high" : "normal",
            notification = string.IsNullOrEmpty(title) && string.IsNullOrEmpty(body) ? null : new { title, body },
            data = data ?? new Dictionary<string, string>()
        };

        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", $"key={serverKey}");
        var response = await client.PostAsJsonAsync("https://fcm.googleapis.com/fcm/send", payload);

        if (response.IsSuccessStatusCode)
        {
            _logger.LogInformation("[FCM] Push sent successfully to token {Token}", fcmToken[..Math.Min(12, fcmToken.Length)] + "...");
        }
        else
        {
            var error = await response.Content.ReadAsStringAsync();
            _logger.LogError("[FCM] Push failed for token {Token}: {StatusCode} {Error}",
                fcmToken[..Math.Min(12, fcmToken.Length)] + "...", response.StatusCode, error);
        }
    }
}
