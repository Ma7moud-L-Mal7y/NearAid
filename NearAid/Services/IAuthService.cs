using NearAid.Shared.DTOs;

namespace NearAid.Services;

public interface IAuthService
{
    Task<AuthResult> SignUpAsync(string fullName, string email, string password, string role);
    Task<AuthResult> SignInAsync(string email, string password);
    Task SignOutAsync();
}

public sealed class AuthResult
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public AuthResponse? Response { get; init; }

    public static AuthResult Ok(AuthResponse response) => new() { Success = true, Response = response };
    public static AuthResult Fail(string message) => new() { Success = false, ErrorMessage = message };
}
