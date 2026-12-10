namespace NearAid.Services;

/// <summary>
/// Abstracts FCM device-token registration with the backend API.
/// Student C – Milestone 2.
/// </summary>
public interface IDeviceTokenService
{
    /// <summary>
    /// Register the current device's FCM token with the backend.
    /// Called after sign-in and whenever the FCM token refreshes.
    /// </summary>
    Task RegisterTokenAsync(string fcmToken);

    /// <summary>
    /// Remove the current device's FCM token from the backend.
    /// Called on sign-out.
    /// </summary>
    Task UnregisterTokenAsync(string fcmToken);
}
