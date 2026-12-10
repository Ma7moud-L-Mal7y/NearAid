using NearAid.Shared.DTOs;

namespace NearAid.Services;

public interface IAvailabilityApi
{
    Task<AvailabilityResult> UpdateAvailabilityAsync(double latitude, double longitude, bool isAvailable, CancellationToken ct = default);
}

public sealed class AvailabilityResult
{
    public bool Success { get; init; }
    public bool Unauthorized { get; init; }
    public string? ErrorMessage { get; init; }
    public AvailabilityResponse? Response { get; init; }

    public static AvailabilityResult Ok(AvailabilityResponse? response) => new() { Success = true, Response = response };
    public static AvailabilityResult Fail(string message, bool unauthorized = false) => new() { Success = false, ErrorMessage = message, Unauthorized = unauthorized };
}
