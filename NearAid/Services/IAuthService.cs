namespace NearAid.Services;

/// <summary>
/// Abstracts authentication calls so ViewModels don't depend on HTTP directly.
/// The real implementation calls the backend; in M2 we also persist the token
/// via <see cref="ISessionService"/>.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Register a new user. Returns an error message on failure, or null on success.
    /// </summary>
    Task<string?> SignUpAsync(string phone, string name, string email, string password, DateTime dateOfBirth);

    /// <summary>
    /// Sign in with email/phone + password. Returns an error message on failure, or null on success.
    /// </summary>
    Task<string?> SignInAsync(string identifier, string password);

    /// <summary>
    /// Sign the current user out and clear the stored session.
    /// </summary>
    Task SignOutAsync();
}
