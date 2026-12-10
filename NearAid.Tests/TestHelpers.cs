using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NearAid.Api.Data;
using NearAid.Api.Services;
using NearAid.Shared.Constants;

namespace NearAid.Tests;

internal static class TestHelpers
{
    public static (ServiceProvider Provider, AppDbContext Db, IConfiguration Config, string UploadsDir) CreateTestServices()
    {
        var uploadsDir = Path.Combine(Path.GetTempPath(), "NearAidTests", Guid.NewGuid().ToString("N"));
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "Test_Signing_Key_For_Unit_Tests_At_Least_32_Bytes!",
                ["Jwt:Issuer"] = "NearAid.Test",
                ["Jwt:Audience"] = "NearAid.TestClient",
                ["Storage:UploadsPath"] = uploadsDir
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(config);
        var dbName = $"NearAidTestDb_{Guid.NewGuid()}";
        services.AddDbContext<AppDbContext>(o =>
            o.UseInMemoryDatabase(dbName));

        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequiredLength = 8;
            options.User.RequireUniqueEmail = true;
        })
        .AddRoles<IdentityRole>()
        .AddEntityFrameworkStores<AppDbContext>();

        services.AddScoped<JwtTokenService>();
        services.AddSingleton<DocumentStorageService>();

        var provider = services.BuildServiceProvider();
        var db = provider.GetRequiredService<AppDbContext>();
        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (var role in new[] { AppRoles.Requester, AppRoles.Medic, AppRoles.Admin })
        {
            roleManager.CreateAsync(new IdentityRole(role)).GetAwaiter().GetResult();
        }

        return (provider, db, config, uploadsDir);
    }

    public static void SetUser(ControllerBase controller, string userId, string email, string role)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Email, email),
            new Claim(ClaimTypes.Role, role)
        };
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"))
            }
        };
    }

    public static void SetUser(Controller controller, string userId, string email, string role)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Email, email),
            new Claim(ClaimTypes.Role, role)
        };
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"))
            }
        };
    }
}
