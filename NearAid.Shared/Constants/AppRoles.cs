namespace NearAid.Shared.Constants;

/// <summary>
/// String constants for ASP.NET Core Identity role names.
/// Used in [Authorize(Roles = AppRoles.Admin)] and when seeding roles.
/// Keeps role strings in one place so a typo doesn't break auth silently.
/// </summary>
public static class AppRoles
{
    public const string Requester = "Requester";
    public const string Medic     = "Medic";
    public const string Admin     = "Admin";
}
