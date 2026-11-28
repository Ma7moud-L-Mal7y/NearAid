using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NearAid.Api.Areas.Admin.Controllers;
using NearAid.Api.Controllers;
using NearAid.Api.Data;
using NearAid.Api.Services;
using NearAid.Shared.Constants;
using NearAid.Shared.DTOs;
using NearAid.Shared.Enums;

namespace NearAid.Tests;

public class AuthControllerTests
{
    [Fact]
    public async Task Register_Requester_Succeeds_HashesPassword_AndReturnsJwt()
    {
        var (provider, db, _, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var controller = new AuthController(userManager, db, provider.GetRequiredService<JwtTokenService>());

        var result = await controller.Register(new RegisterRequest
        {
            FullName = "Sara Ali",
            Email = "sara@example.com",
            Password = "Password1",
            Role = AppRoles.Requester
        });

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var auth = Assert.IsType<AuthResponse>(ok.Value);
        Assert.Equal(AppRoles.Requester, auth.Role);
        Assert.False(string.IsNullOrWhiteSpace(auth.Token));

        var savedUser = await userManager.FindByEmailAsync("sara@example.com");
        Assert.NotNull(savedUser);
        Assert.NotEqual("Password1", savedUser!.PasswordHash);
        Assert.Empty(await db.MedicProfiles.ToListAsync());

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(auth.Token);
        Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Role && c.Value == AppRoles.Requester);
    }

    [Fact]
    public async Task Register_Medic_CreatesPendingMedicProfile()
    {
        var (provider, db, _, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var controller = new AuthController(userManager, db, provider.GetRequiredService<JwtTokenService>());

        var result = await controller.Register(new RegisterRequest
        {
            FullName = "Dr. Omar",
            Email = "omar@example.com",
            Password = "Password1",
            Role = AppRoles.Medic
        });

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var auth = Assert.IsType<AuthResponse>(ok.Value);
        Assert.Equal(AppRoles.Medic, auth.Role);

        var profile = await db.MedicProfiles.SingleAsync(p => p.UserId == auth.UserId);
        Assert.Equal(VerificationStatus.Pending, profile.Status);
        Assert.Equal(MedicLevel.None, profile.Level);
    }

    [Fact]
    public async Task Register_AdminRole_ReturnsBadRequest()
    {
        var (provider, db, _, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var controller = new AuthController(userManager, db, provider.GetRequiredService<JwtTokenService>());

        var result = await controller.Register(new RegisterRequest
        {
            FullName = "Fake Admin",
            Email = "fake@example.com",
            Password = "Password1",
            Role = AppRoles.Admin
        });

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task Login_ValidAndInvalidPasswords_BehaveAsExpected()
    {
        var (provider, db, _, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var controller = new AuthController(userManager, db, provider.GetRequiredService<JwtTokenService>());

        await controller.Register(new RegisterRequest
        {
            FullName = "Test User",
            Email = "user@example.com",
            Password = "Password1",
            Role = AppRoles.Requester
        });

        var good = await controller.Login(new LoginRequest { Email = "user@example.com", Password = "Password1" });
        var ok = Assert.IsType<OkObjectResult>(good.Result);
        var auth = Assert.IsType<AuthResponse>(ok.Value);
        Assert.False(string.IsNullOrWhiteSpace(auth.Token));

        var bad = await controller.Login(new LoginRequest { Email = "user@example.com", Password = "WrongPassword1" });
        Assert.IsType<UnauthorizedObjectResult>(bad.Result);
    }

    [Fact]
    public void Controllers_EnforceExpectedRoleAuthorization()
    {
        var medicAttr = typeof(MedicController).GetCustomAttributes(typeof(AuthorizeAttribute), false)
            .Cast<AuthorizeAttribute>().SingleOrDefault();
        Assert.NotNull(medicAttr);
        Assert.Equal(AppRoles.Medic, medicAttr!.Roles);

        var adminAttr = typeof(MedicsController).GetCustomAttributes(typeof(AuthorizeAttribute), false)
            .Cast<AuthorizeAttribute>().SingleOrDefault();
        Assert.NotNull(adminAttr);
        Assert.Equal(AppRoles.Admin, adminAttr!.Roles);
    }
}
