namespace NearAid.Services;

/// <summary>
/// Stores and retrieves the signed-in user's session (token + display name).
/// Backed by MAUI SecureStorage so credentials survive app restarts.
/// </summary>
public interface ISessionService
{
    /// <summary>Whether the user is currently signed in (has a stored token).</summary>
    bool IsSignedIn { get; }

    /// <summary>The signed-in user's display name (first letter used for the avatar).</summary>
    string? UserName { get; }

    /// <summary>The auth token to attach to API calls and SignalR.</summary>
    string? Token { get; }

    /// <summary>Persist a new session after sign-in or sign-up succeeds.</summary>
    Task SaveSessionAsync(string token, string userName);

    /// <summary>Load a previously persisted session (called once at startup).</summary>
    Task LoadSessionAsync();

    /// <summary>Clear the stored session on sign-out.</summary>
    Task ClearSessionAsync();
}
