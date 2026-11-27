namespace NearAid.Shared.DTOs;

/// <summary>
/// Sent by the client to log in.
/// The API validates credentials and returns a JWT token.
/// </summary>
public class LoginRequest
{
    public string Email    { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
