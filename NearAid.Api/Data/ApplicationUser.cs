using Microsoft.AspNetCore.Identity;

namespace NearAid.Api.Data;

/// <summary>
/// Extends the built-in Identity user with app-specific fields.
/// Identity already gives us: Id (string/GUID), Email, UserName, PasswordHash, etc.
/// We add FullName and CreatedAt.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FullName  { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
