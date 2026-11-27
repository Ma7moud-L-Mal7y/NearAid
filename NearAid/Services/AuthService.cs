namespace NearAid.Services;

/// <summary>
/// Calls the backend auth endpoints (register / login) and persists the
/// resulting session via <see cref="ISessionService"/>.
///
/// M2 implementation: validates fields locally and stores a placeholder token
/// until Student C's real auth endpoints are merged. Replace the TODO bodies
/// with actual HTTP calls when the backend is ready.
/// </summary>
public class AuthService : IAuthService
{
    private readonly ISessionService _session;

    public AuthService(ISessionService session)
    {
        _session = session;
    }

    public async Task<string?> SignUpAsync(string phone, string name, string email, string password, DateTime dateOfBirth)
    {
        // --- Local validation ---
        if (string.IsNullOrWhiteSpace(phone))
            return "Phone number is required.";
        if (string.IsNullOrWhiteSpace(name))
            return "Name is required.";
        if (string.IsNullOrWhiteSpace(email))
            return "Email is required.";
        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            return "Password must be at least 6 characters.";
        if (dateOfBirth >= DateTime.Today)
            return "Date of birth must be in the past.";

        // TODO: POST to /api/auth/register with { phone, name, email, password, dateOfBirth }.
        //       On success the server returns a JWT token and the user's display name.
        //       Replace the placeholder below with the real response.
        var placeholderToken = $"placeholder_{Guid.NewGuid():N}";
        await _session.SaveSessionAsync(placeholderToken, name);

        return null; // success
    }

    public async Task<string?> SignInAsync(string identifier, string password)
    {
        if (string.IsNullOrWhiteSpace(identifier))
            return "Email or phone number is required.";
        if (string.IsNullOrWhiteSpace(password))
            return "Password is required.";

        // TODO: POST to /api/auth/login with { identifier, password }.
        //       On success the server returns a JWT token and the user's display name.
        //       Replace the placeholder below with the real response.
        var placeholderToken = $"placeholder_{Guid.NewGuid():N}";
        var placeholderName = identifier.Contains('@')
            ? identifier.Split('@')[0]
            : identifier;
        await _session.SaveSessionAsync(placeholderToken, placeholderName);

        return null; // success
    }

    public async Task SignOutAsync()
    {
        await _session.ClearSessionAsync();
    }
}
