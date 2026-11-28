using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NearAid.Api.Controllers;
using NearAid.Api.Data;
using NearAid.Shared.Constants;

namespace NearAid.Tests;

/// <summary>
/// Student C – Milestone 2: Tests for FCM device-token registration endpoint.
/// </summary>
public class DeviceTokenTests
{
    [Fact]
    public async Task Register_NewToken_SavesSuccessfully()
    {
        var (provider, db, _, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();

        var user = new ApplicationUser { UserName = "user@test.com", Email = "user@test.com", FullName = "User" };
        await userManager.CreateAsync(user, "Password1");
        await userManager.AddToRoleAsync(user, AppRoles.Requester);

        var controller = new DeviceTokenController(db);
        TestHelpers.SetUser(controller, user.Id, user.Email!, AppRoles.Requester);

        var result = await controller.Register(
            new RegisterTokenRequest { Token = "fcm_token_abc123", Platform = "Android" },
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(result);

        var saved = await db.DeviceTokens.SingleAsync();
        Assert.Equal(user.Id, saved.UserId);
        Assert.Equal("fcm_token_abc123", saved.Token);
        Assert.Equal("Android", saved.Platform);
    }

    [Fact]
    public async Task Register_SameTokenTwice_UpdatesInsteadOfDuplicate()
    {
        var (provider, db, _, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();

        var user = new ApplicationUser { UserName = "user@test.com", Email = "user@test.com", FullName = "User" };
        await userManager.CreateAsync(user, "Password1");
        await userManager.AddToRoleAsync(user, AppRoles.Requester);

        var controller = new DeviceTokenController(db);
        TestHelpers.SetUser(controller, user.Id, user.Email!, AppRoles.Requester);

        // Register twice
        await controller.Register(new RegisterTokenRequest { Token = "fcm_token_xyz" }, CancellationToken.None);
        await controller.Register(new RegisterTokenRequest { Token = "fcm_token_xyz" }, CancellationToken.None);

        var count = await db.DeviceTokens.CountAsync();
        Assert.Equal(1, count); // No duplicate
    }

    [Fact]
    public async Task Register_TokenFromAnotherUser_ReassignsIt()
    {
        var (provider, db, _, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();

        var user1 = new ApplicationUser { UserName = "u1@test.com", Email = "u1@test.com", FullName = "User1" };
        var user2 = new ApplicationUser { UserName = "u2@test.com", Email = "u2@test.com", FullName = "User2" };
        await userManager.CreateAsync(user1, "Password1");
        await userManager.CreateAsync(user2, "Password1");

        var controller = new DeviceTokenController(db);

        // User1 registers the token
        TestHelpers.SetUser(controller, user1.Id, user1.Email!, AppRoles.Requester);
        await controller.Register(new RegisterTokenRequest { Token = "shared_device_token" }, CancellationToken.None);

        // User2 registers the same token (device changed hands)
        TestHelpers.SetUser(controller, user2.Id, user2.Email!, AppRoles.Requester);
        await controller.Register(new RegisterTokenRequest { Token = "shared_device_token" }, CancellationToken.None);

        var token = await db.DeviceTokens.SingleAsync();
        Assert.Equal(user2.Id, token.UserId); // Reassigned
    }

    [Fact]
    public async Task Unregister_RemovesToken()
    {
        var (provider, db, _, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();

        var user = new ApplicationUser { UserName = "user@test.com", Email = "user@test.com", FullName = "User" };
        await userManager.CreateAsync(user, "Password1");

        var controller = new DeviceTokenController(db);
        TestHelpers.SetUser(controller, user.Id, user.Email!, AppRoles.Requester);

        await controller.Register(new RegisterTokenRequest { Token = "token_to_remove" }, CancellationToken.None);
        Assert.Equal(1, await db.DeviceTokens.CountAsync());

        var result = await controller.Unregister(
            new UnregisterTokenRequest { Token = "token_to_remove" },
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(result);
        Assert.Equal(0, await db.DeviceTokens.CountAsync());
    }

    [Fact]
    public async Task Register_EmptyToken_ReturnsBadRequest()
    {
        var (_, db, _, _) = TestHelpers.CreateTestServices();
        var controller = new DeviceTokenController(db);
        TestHelpers.SetUser(controller, "user-1", "user@test.com", AppRoles.Requester);

        var result = await controller.Register(
            new RegisterTokenRequest { Token = "" },
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
    }
}
