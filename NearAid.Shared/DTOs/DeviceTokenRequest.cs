namespace NearAid.Shared.DTOs;

/// <summary>
/// Sent by the mobile client to register its FCM device token with the API.
/// </summary>
public class DeviceTokenRequest
{
    public string Token { get; set; } = string.Empty;
    public string Platform { get; set; } = "Android";
}
