namespace NearAid.Services;

/// <summary>
/// Uses MAUI SecureStorage to persist the auth session across app restarts.
/// SecureStorage uses the Android KeyStore on Android.
/// </summary>
public class SessionService : ISessionService
{
    private const string TokenKey = "auth_token";
    private const string UserIdKey = "user_id";
    private const string UserNameKey = "user_name";
    private const string EmailKey = "user_email";
    private const string RoleKey = "user_role";

    public bool IsSignedIn => !string.IsNullOrWhiteSpace(Token);
    public string? UserId { get; private set; }
    public string? UserName { get; private set; }
    public string? Email { get; private set; }
    public string? Role { get; private set; }
    public string? Token { get; private set; }

    public async Task SaveSessionAsync(string token, string userId, string userName, string email, string role)
    {
        Token = token;
        UserId = userId;
        UserName = userName;
        Email = email;
        Role = role;

        await SecureStorage.Default.SetAsync(TokenKey, token);
        await SecureStorage.Default.SetAsync(UserIdKey, userId);
        await SecureStorage.Default.SetAsync(UserNameKey, userName);
        await SecureStorage.Default.SetAsync(EmailKey, email);
        await SecureStorage.Default.SetAsync(RoleKey, role);
    }

    public async Task LoadSessionAsync()
    {
        Token = await SecureStorage.Default.GetAsync(TokenKey);
        UserId = await SecureStorage.Default.GetAsync(UserIdKey);
        UserName = await SecureStorage.Default.GetAsync(UserNameKey);
        Email = await SecureStorage.Default.GetAsync(EmailKey);
        Role = await SecureStorage.Default.GetAsync(RoleKey);
    }

    public Task ClearSessionAsync()
    {
        Token = null;
        UserId = null;
        UserName = null;
        Email = null;
        Role = null;

        SecureStorage.Default.Remove(TokenKey);
        SecureStorage.Default.Remove(UserIdKey);
        SecureStorage.Default.Remove(UserNameKey);
        SecureStorage.Default.Remove(EmailKey);
        SecureStorage.Default.Remove(RoleKey);

        return Task.CompletedTask;
    }
}
