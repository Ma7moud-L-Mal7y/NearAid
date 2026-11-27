namespace NearAid.Services;

/// <summary>
/// Uses MAUI <see cref="SecureStorage"/> to persist the auth token and user name
/// across app restarts. SecureStorage uses the Android KeyStore on Android.
/// </summary>
public class SessionService : ISessionService
{
    private const string TokenKey = "auth_token";
    private const string UserNameKey = "user_name";

    public bool IsSignedIn => !string.IsNullOrEmpty(Token);
    public string? UserName { get; private set; }
    public string? Token { get; private set; }

    public async Task SaveSessionAsync(string token, string userName)
    {
        Token = token;
        UserName = userName;

        await SecureStorage.Default.SetAsync(TokenKey, token);
        await SecureStorage.Default.SetAsync(UserNameKey, userName);
    }

    public async Task LoadSessionAsync()
    {
        Token = await SecureStorage.Default.GetAsync(TokenKey);
        UserName = await SecureStorage.Default.GetAsync(UserNameKey);
    }

    public Task ClearSessionAsync()
    {
        Token = null;
        UserName = null;

        SecureStorage.Default.Remove(TokenKey);
        SecureStorage.Default.Remove(UserNameKey);

        return Task.CompletedTask;
    }
}
