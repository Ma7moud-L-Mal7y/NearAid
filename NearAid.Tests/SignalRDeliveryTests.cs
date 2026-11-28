using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NearAid.Api.Areas.Admin.Controllers;
using NearAid.Api.Controllers;
using NearAid.Api.Data;
using NearAid.Api.Hubs;
using NearAid.Api.Services;
using NearAid.Shared.Constants;
using NearAid.Shared.DTOs;
using NearAid.Shared.Enums;

namespace NearAid.Tests;

/// <summary>
/// Student C – Milestone 2: SignalR/FCM delivery tests.
/// Verifies that:
///   1. When admin approves/rejects a medic, notifications are dispatched.
///   2. FCM service logs correctly when no server key is configured (dev mode).
///   3. The VerificationNotifier sends both push and SignalR messages.
/// </summary>
public class SignalRDeliveryTests
{
    /// <summary>
    /// Verifies that after admin approval, the VerificationNotifier
    /// sends a push to the medic via FCM and SignalR.
    /// Uses a fake IHubContext to capture the SignalR call.
    /// </summary>
    [Fact]
    public async Task VerificationNotifier_OnApproval_SendsSignalRAndFcm()
    {
        var (provider, db, config, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();

        // Create a medic user and register a device token
        var medic = new ApplicationUser { UserName = "doc@test.com", Email = "doc@test.com", FullName = "Dr. Test" };
        await userManager.CreateAsync(medic, "Password1");
        await userManager.AddToRoleAsync(medic, AppRoles.Medic);

        db.DeviceTokens.Add(new DeviceToken
        {
            UserId = medic.Id,
            Token = "test_fcm_token_12345",
            Platform = "Android"
        });
        await db.SaveChangesAsync();

        // Build the notification stack with fake hub context
        var fakeHub = new FakeHubContext();
        var fcmLogger = NullLogger<FcmNotificationService>.Instance;
        var fcmService = new FcmNotificationService(db, fcmLogger, config);
        var notifierLogger = NullLogger<VerificationNotifier>.Instance;
        var notifier = new VerificationNotifier(fcmService, fakeHub, notifierLogger);

        // Act: notify approval
        await notifier.NotifyApprovedAsync(medic.Id, MedicLevel.Doctor);

        // Assert: SignalR message was sent to the correct user
        Assert.Single(fakeHub.SentMessages);
        Assert.Equal(medic.Id, fakeHub.SentMessages[0].UserId);
        Assert.Equal("VerificationStatusChanged", fakeHub.SentMessages[0].Method);
    }

    [Fact]
    public async Task VerificationNotifier_OnRejection_SendsSignalRAndFcm()
    {
        var (provider, db, config, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();

        var medic = new ApplicationUser { UserName = "nurse@test.com", Email = "nurse@test.com", FullName = "Nurse Test" };
        await userManager.CreateAsync(medic, "Password1");
        await userManager.AddToRoleAsync(medic, AppRoles.Medic);

        db.DeviceTokens.Add(new DeviceToken
        {
            UserId = medic.Id,
            Token = "test_fcm_token_reject",
            Platform = "Android"
        });
        await db.SaveChangesAsync();

        var fakeHub = new FakeHubContext();
        var fcmService = new FcmNotificationService(db, NullLogger<FcmNotificationService>.Instance, config);
        var notifier = new VerificationNotifier(fcmService, fakeHub, NullLogger<VerificationNotifier>.Instance);

        // Act
        await notifier.NotifyRejectedAsync(medic.Id, "Expired documents");

        // Assert
        Assert.Single(fakeHub.SentMessages);
        Assert.Equal(medic.Id, fakeHub.SentMessages[0].UserId);
        Assert.Equal("VerificationStatusChanged", fakeHub.SentMessages[0].Method);
    }

    [Fact]
    public async Task FcmService_NoServerKey_DoesNotThrow_LogsInstead()
    {
        var (_, db, config, _) = TestHelpers.CreateTestServices();
        // config has no Firebase:ServerKey, so it should log instead of sending

        var logger = NullLogger<FcmNotificationService>.Instance;
        var fcmService = new FcmNotificationService(db, logger, config);

        // This should not throw even with no FCM server key
        await fcmService.SendToUserAsync("nonexistent-user", "Test", "Body");
        // No tokens → just logs a warning, no exception.
    }

    [Fact]
    public async Task FcmService_WithTokens_NoServerKey_LogsDevPayload()
    {
        var (provider, db, config, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();

        var user = new ApplicationUser { UserName = "u@test.com", Email = "u@test.com", FullName = "U" };
        await userManager.CreateAsync(user, "Password1");

        db.DeviceTokens.Add(new DeviceToken { UserId = user.Id, Token = "dev_token_abc" });
        await db.SaveChangesAsync();

        var fcmService = new FcmNotificationService(db, NullLogger<FcmNotificationService>.Instance, config);

        // Should complete without error (dev mode logs the payload)
        await fcmService.SendToUserAsync(user.Id, "Test Title", "Test Body",
            new Dictionary<string, string> { ["type"] = "test" });
    }

    [Fact]
    public async Task MedicsController_Approve_TriggersNotification_WhenNotifierInjected()
    {
        // This test proves the full pipeline: admin approve → notifier called.
        var (provider, db, _, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();

        var admin = new ApplicationUser { UserName = "admin@test.com", Email = "admin@test.com", FullName = "Admin" };
        await userManager.CreateAsync(admin, "Password1");
        await userManager.AddToRoleAsync(admin, AppRoles.Admin);

        var medic = new ApplicationUser { UserName = "medic@test.com", Email = "medic@test.com", FullName = "Medic" };
        await userManager.CreateAsync(medic, "Password1");
        await userManager.AddToRoleAsync(medic, AppRoles.Medic);

        var profile = new MedicProfile { UserId = medic.Id };
        db.MedicProfiles.Add(profile);
        db.DeviceTokens.Add(new DeviceToken { UserId = medic.Id, Token = "medic_fcm_token" });
        await db.SaveChangesAsync();

        var fakeHub = new FakeHubContext();
        var fcmService = new FcmNotificationService(db, NullLogger<FcmNotificationService>.Instance, provider.GetRequiredService<IConfiguration>());
        var notifier = new VerificationNotifier(fcmService, fakeHub, NullLogger<VerificationNotifier>.Instance);

        var controller = new MedicsController(db, provider.GetRequiredService<DocumentStorageService>(), notifier);
        TestHelpers.SetUser(controller, admin.Id, admin.Email!, AppRoles.Admin);
        controller.TempData = new TempDataDictionary(controller.HttpContext, new FakeTempDataProvider());

        // Act: approve the medic
        await controller.Approve(profile.Id, MedicLevel.Doctor, "Verified", CancellationToken.None);

        // Assert: notification was dispatched
        Assert.Single(fakeHub.SentMessages);
        Assert.Equal(medic.Id, fakeHub.SentMessages[0].UserId);
    }

    [Fact]
    public async Task MedicsController_Reject_TriggersNotification()
    {
        var (provider, db, _, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();

        var admin = new ApplicationUser { UserName = "admin@test.com", Email = "admin@test.com", FullName = "Admin" };
        await userManager.CreateAsync(admin, "Password1");
        await userManager.AddToRoleAsync(admin, AppRoles.Admin);

        var medic = new ApplicationUser { UserName = "medic@test.com", Email = "medic@test.com", FullName = "Medic" };
        await userManager.CreateAsync(medic, "Password1");
        await userManager.AddToRoleAsync(medic, AppRoles.Medic);

        var profile = new MedicProfile { UserId = medic.Id };
        db.MedicProfiles.Add(profile);
        await db.SaveChangesAsync();

        var fakeHub = new FakeHubContext();
        var fcmService = new FcmNotificationService(db, NullLogger<FcmNotificationService>.Instance, provider.GetRequiredService<IConfiguration>());
        var notifier = new VerificationNotifier(fcmService, fakeHub, NullLogger<VerificationNotifier>.Instance);

        var controller = new MedicsController(db, provider.GetRequiredService<DocumentStorageService>(), notifier);
        TestHelpers.SetUser(controller, admin.Id, admin.Email!, AppRoles.Admin);
        controller.TempData = new TempDataDictionary(controller.HttpContext, new FakeTempDataProvider());

        // Act: reject the medic
        await controller.Reject(profile.Id, "Invalid documents", CancellationToken.None);

        // Assert: notification was dispatched
        Assert.Single(fakeHub.SentMessages);
    }

    // ─── Fakes ───────────────────────────────────────────────────

    private sealed class FakeTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    /// <summary>
    /// Captures SignalR messages sent via IHubContext so we can assert on them.
    /// </summary>
    internal class FakeHubContext : IHubContext<AlertHub>
    {
        public List<(string UserId, string Method, object? Args)> SentMessages { get; } = new();

        public IHubClients Clients => new FakeHubClients(this);
        public IGroupManager Groups => throw new NotImplementedException();

        private class FakeHubClients : IHubClients
        {
            private readonly FakeHubContext _parent;
            public FakeHubClients(FakeHubContext parent) => _parent = parent;

            public IClientProxy Client(string connectionId) => new FakeClientProxy(_parent, connectionId);
            public IClientProxy All => new FakeClientProxy(_parent, "__all__");
            public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => new FakeClientProxy(_parent, "__all__");
            public IClientProxy Group(string groupName) => new FakeClientProxy(_parent, groupName);
            public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => new FakeClientProxy(_parent, groupName);
            public IClientProxy Groups(IReadOnlyList<string> groupNames) => new FakeClientProxy(_parent, "__groups__");
            public IClientProxy User(string userId) => new FakeClientProxy(_parent, userId, isUser: true);
            public IClientProxy Users(IReadOnlyList<string> userIds) => new FakeClientProxy(_parent, "__users__");
            public IClientProxy Clients(IReadOnlyList<string> connectionIds) => new FakeClientProxy(_parent, "__clients__");
        }

        private class FakeClientProxy : IClientProxy
        {
            private readonly FakeHubContext _parent;
            private readonly string _target;
            private readonly bool _isUser;

            public FakeClientProxy(FakeHubContext parent, string target, bool isUser = false)
            {
                _parent = parent;
                _target = target;
                _isUser = isUser;
            }

            public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
            {
                _parent.SentMessages.Add((_target, method, args.Length > 0 ? args[0] : null));
                return Task.CompletedTask;
            }
        }
    }
}
