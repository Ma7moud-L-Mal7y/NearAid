using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using NearAid.Shared.DTOs;

namespace NearAid.Services;

public class AvailabilityApi : IAvailabilityApi
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly ISessionService _session;
    private readonly HttpClient _http = ApiHttpClientFactory.Create();

    public AvailabilityApi(ISessionService session)
    {
        _session = session;
    }

    public async Task<AvailabilityResult> UpdateAvailabilityAsync(double latitude, double longitude, bool isAvailable, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_session.Token))
            return AvailabilityResult.Fail("You are not signed in.", unauthorized: true);

        var payload = new UpdateAvailabilityRequest
        {
            Latitude = latitude,
            Longitude = longitude,
            IsAvailable = isAvailable
        };

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/availability")
            {
                Content = JsonContent.Create(payload, options: JsonOptions)
            };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _session.Token);

            using var response = await _http.SendAsync(request, ct);
            var body = await response.Content.ReadAsStringAsync(ct);

            if (response.IsSuccessStatusCode)
            {
                var result = JsonSerializer.Deserialize<AvailabilityResponse>(body, JsonOptions);
                return AvailabilityResult.Ok(result);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return AvailabilityResult.Fail("Session expired. Please sign in again.", unauthorized: true);

            return AvailabilityResult.Fail($"Availability update failed ({(int)response.StatusCode}).");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AvailabilityApi] {ex}");
            return AvailabilityResult.Fail("Could not update availability. Check your connection.");
        }
    }
}
