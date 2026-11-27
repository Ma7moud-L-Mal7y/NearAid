namespace NearAid.Shared.DTOs;

/// <summary>
/// Sent by the client when a new user signs up.
/// The API creates an Identity user and assigns the requested role.
/// </summary>
public class RegisterRequest
{
    public string FullName { get; set; } = string.Empty;
    public string Email    { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// "Requester" or "Medic" — admins are seeded, never self-registered.
    /// </summary>
    public string Role { get; set; } = "Requester";
}
