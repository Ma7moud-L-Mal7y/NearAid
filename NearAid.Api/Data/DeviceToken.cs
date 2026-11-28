namespace NearAid.Api.Data;

/// <summary>
/// Stores the FCM (Firebase Cloud Messaging) token for a user's device.
/// When the API needs to send a push notification (e.g. "you've been approved"),
/// it looks up the user's device tokens and sends via FCM.
///
/// A user may have multiple tokens if they use multiple devices.
/// </summary>
public class DeviceToken
{
    public int    Id       { get; set; }
    public string UserId   { get; set; } = string.Empty;

    /// <summary>The FCM registration token from the Android device.</summary>
    public string Token    { get; set; } = string.Empty;

    /// <summary>e.g. "Android" — future-proofing for multi-platform.</summary>
    public string Platform { get; set; } = "Android";

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // --- Navigation ---
    public ApplicationUser User { get; set; } = null!;
}
