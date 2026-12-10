using System.Net.Http.Headers;

namespace NearAid.Services;

public static class ApiHttpClientFactory
{
    public static HttpClient Create()
    {
        var handler = new HttpClientHandler();

#if DEBUG
        // Dev-only: allow local self-signed certs when HTTPS is used.
        handler.ServerCertificateCustomValidationCallback =
            HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;
#endif

        return new HttpClient(handler)
        {
            BaseAddress = new Uri(ApiConfig.BaseUrl),
            Timeout = TimeSpan.FromSeconds(20)
        };
    }

    public static void ApplyBearerToken(HttpClient client, string? token)
    {
        client.DefaultRequestHeaders.Authorization = string.IsNullOrWhiteSpace(token)
            ? null
            : new AuthenticationHeaderValue("Bearer", token);
    }
}
