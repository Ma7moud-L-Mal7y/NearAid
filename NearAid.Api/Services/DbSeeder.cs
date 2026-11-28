using Microsoft.AspNetCore.Identity;
using NearAid.Api.Data;
using NearAid.Shared.Constants;

namespace NearAid.Api.Services;

/// <summary>
/// Seeds the three Identity roles and, in Development, a default admin account.
/// </summary>
public static class DbSeeder
{
    private static readonly string[] AllRoles = [AppRoles.Requester, AppRoles.Medic, AppRoles.Admin];

    public static async Task SeedAsync(IServiceProvider services, IConfiguration config, IHostEnvironment env)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in AllRoles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        if (!env.IsDevelopment())
            return;

        var adminEmail = config["AdminSeed:Email"] ?? "admin@nearaid.local";
        var adminPassword = config["AdminSeed:Password"] ?? "Admin123!";

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        if (await userManager.FindByEmailAsync(adminEmail) is not null)
            return;

        var admin = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            FullName = "NearAid Admin",
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(admin, adminPassword);
        if (result.Succeeded)
            await userManager.AddToRoleAsync(admin, AppRoles.Admin);
    }
}
