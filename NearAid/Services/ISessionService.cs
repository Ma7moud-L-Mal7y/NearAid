namespace NearAid.Services;

/// <summary>
/// Stores and retrieves the signed-in user's session (token + identity fields).
/// Backed by MAUI SecureStorage so credentials survive app restarts.
/// </summary>
public interface ISessionService
{
    bool IsSignedIn { get; }
    string? UserId { get; }
    string? UserName { get; }
    string? Email { get; }
    string? Role { get; }
    string? Token { get; }

    Task SaveSessionAsync(string token, string userId, string userName, string email, string role);
    Task LoadSessionAsync();
    Task ClearSessionAsync();
}
