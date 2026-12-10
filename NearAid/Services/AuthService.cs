using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using NearAid.Shared.Constants;
using NearAid.Shared.DTOs;

namespace NearAid.Services;

/// <summary>
/// Calls the backend auth endpoints and persists the real JWT session.
/// </summary>
public class AuthService : IAuthService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly ISessionService _session;
    private readonly ISignalRService _signalR;
    private readonly IDeviceTokenService _deviceTokens;
    private readonly ICheckInService _checkIn;
    private readonly HttpClient _http;

    public AuthService(
        ISessionService session,
        ISignalRService signalR,
        IDeviceTokenService deviceTokens,
        ICheckInService checkIn)
    {
        _session = session;
        _signalR = signalR;
        _deviceTokens = deviceTokens;
        _checkIn = checkIn;
        _http = ApiHttpClientFactory.Create();
    }

    public async Task<AuthResult> SignUpAsync(string fullName, string email, string password, string role)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return AuthResult.Fail("Full name is required.");
        if (string.IsNullOrWhiteSpace(email))
            return AuthResult.Fail("Email is required.");
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            return AuthResult.Fail("Password must be at least 8 characters.");
        if (role != AppRoles.Requester && role != AppRoles.Medic)
            return AuthResult.Fail("Please select a role.");

        var request = new RegisterRequest
        {
            FullName = fullName.Trim(),
            Email = email.Trim(),
            Password = password,
            Role = role
        };

        return await SendAuthRequestAsync("/api/auth/register", request);
    }

    public async Task<AuthResult> SignInAsync(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email))
            return AuthResult.Fail("Email is required.");
        if (string.IsNullOrWhiteSpace(password))
            return AuthResult.Fail("Password is required.");

        var request = new LoginRequest
        {
            Email = email.Trim(),
            Password = password
        };

        return await SendAuthRequestAsync("/api/auth/login", request);
    }

    public async Task SignOutAsync()
    {
        var token = _session.Token;
        _checkIn.StopCheckIn();

        try
        {
            if (!string.IsNullOrWhiteSpace(token))
                await _deviceTokens.UnregisterCurrentTokenAsync(token);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Auth] Token unregister failed: {ex.Message}");
        }

        try
        {
            await _signalR.DisconnectAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Auth] SignalR disconnect failed: {ex.Message}");
        }

        await _session.ClearSessionAsync();
    }

    private async Task<AuthResult> SendAuthRequestAsync<T>(string path, T payload)
    {
        try
        {
            using var response = await _http.PostAsJsonAsync(path, payload, JsonOptions);
            var body = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var auth = JsonSerializer.Deserialize<AuthResponse>(body, JsonOptions);
                if (auth is null || string.IsNullOrWhiteSpace(auth.Token))
                    return AuthResult.Fail("Server returned an invalid auth response.");

                await _session.SaveSessionAsync(auth.Token, auth.UserId, auth.FullName, auth.Email, auth.Role);
                await ConnectRealtimeAsync(auth.Token);
                return AuthResult.Ok(auth);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return AuthResult.Fail("Invalid email or password.");

            return AuthResult.Fail(ExtractErrorMessage(body) ?? "Authentication failed. Please try again.");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Auth] Request failed: {ex}");
            return AuthResult.Fail("Could not reach the server. Check your connection and API URL.");
        }
    }

    private async Task ConnectRealtimeAsync(string jwtToken)
    {
        try
        {
            await _signalR.ConnectAsync(jwtToken);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Auth] SignalR connect failed: {ex.Message}");
        }

        try
        {
            await _deviceTokens.RegisterCurrentTokenAsync(jwtToken);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Auth] FCM token register failed: {ex.Message}");
        }
    }

    private static string? ExtractErrorMessage(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return null;

        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("message", out var msg) && msg.ValueKind == JsonValueKind.String)
                return msg.GetString();
            if (doc.RootElement.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                return title.GetString();
        }
        catch
        {
            // ignore parse errors
        }

        return null;
    }
}
