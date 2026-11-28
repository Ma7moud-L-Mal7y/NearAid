namespace NearAid.Shared.DTOs;

/// <summary>
/// Returned to the client after a successful login or registration.
/// The client stores the Token and sends it as a Bearer header on every request.
/// </summary>
public class AuthResponse
{
    public string Token    { get; set; } = string.Empty;
    public string UserId   { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email    { get; set; } = string.Empty;
    public string Role     { get; set; } = string.Empty;
}
