namespace NearAid.Services;

public interface IDeviceTokenService
{
    Task RegisterCurrentTokenAsync(string jwtToken);
    Task UnregisterCurrentTokenAsync(string jwtToken);
}
