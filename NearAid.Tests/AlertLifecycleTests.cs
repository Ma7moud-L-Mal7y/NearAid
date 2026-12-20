using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NearAid.Api.Controllers;
using NearAid.Api.Data;
using NearAid.Api.Services;
using NearAid.Shared.Constants;
using NearAid.Shared.DTOs;
using NearAid.Shared.Enums;

namespace NearAid.Tests;

public class AlertLifecycleTests
{
    [Fact]
    public async Task CreateAndAccept_HidesLocationUntilAccepted_AndEnforcesFirstAcceptWins()
    {
        var (provider, db, _, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();

        var requester = await CreateUserAsync(userManager, "req@test.com", "Requester", AppRoles.Requester);
        var medic1 = await CreateUserAsync(userManager, "m1@test.com", "Medic One", AppRoles.Medic);
        var medic2 = await CreateUserAsync(userManager, "m2@test.com", "Medic Two", AppRoles.Medic);

        var lifecycle = new AlertLifecycleService(db, new MedicMatchingService(db));
        var created = await lifecycle.CreateAlertAsync(requester.Id, 30.0444, 31.2357, "Chest pain");

        Assert.Equal(AlertStatus.Searching, created.Status);
        Assert.Equal(300, created.CurrentRadiusMeters);
        Assert.Equal(1, created.SearchStep);

        // Before acceptance: another medic cannot see requester's coordinates
        var beforeAccept = await lifecycle.GetAlertAsync(created.AlertId, medic1.Id);
        Assert.NotNull(beforeAccept);
        Assert.Null(beforeAccept!.RequesterLat);
        Assert.Null(beforeAccept.RequesterLon);

        // First medic accepts -> succeeds and now sees requester's coordinates
        var (found1, accepted1, _, resp1) = await lifecycle.AcceptAlertAsync(created.AlertId, medic1.Id);
        Assert.True(found1);
        Assert.True(accepted1);
        Assert.Equal(AlertStatus.Accepted, resp1!.Status);
        Assert.Equal(medic1.Id, resp1.AcceptedMedicId);
        Assert.Equal(30.0444, resp1.RequesterLat);
        Assert.Equal(31.2357, resp1.RequesterLon);

        // Second medic tries to accept -> rejected (first-accept-wins)
        var (found2, accepted2, error2, _) = await lifecycle.AcceptAlertAsync(created.AlertId, medic2.Id);
        Assert.True(found2);
        Assert.False(accepted2);
        Assert.NotNull(error2);
    }

    [Theory]
    [InlineData(AlertStatus.Closed)]
    [InlineData(AlertStatus.Cancelled)]
    [InlineData(AlertStatus.FalseAlarm)]
    public async Task TerminalStates_DeleteIncidentLocationData(AlertStatus terminalStatus)
    {
        var (provider, db, _, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var requester = await CreateUserAsync(userManager, "req2@test.com", "Requester 2", AppRoles.Requester);

        var lifecycle = new AlertLifecycleService(db, new MedicMatchingService(db));
        var created = await lifecycle.CreateAlertAsync(requester.Id, 30.0444, 31.2357, null);

        var (found, allowed, closed) = await lifecycle.CloseAndDeleteLocationAsync(
            created.AlertId, requester.Id, terminalStatus, "Done");

        Assert.True(found);
        Assert.True(allowed);
        Assert.Equal(terminalStatus, closed!.Status);
        Assert.True(closed.IsLocationDeleted);
        Assert.Null(closed.RequesterLat);
        Assert.Null(closed.RequesterLon);

        var dbAlert = await db.EmergencyAlerts.SingleAsync(a => a.Id == created.AlertId);
        Assert.Null(dbAlert.Location);
        Assert.NotNull(dbAlert.LocationDeletedAt);
    }

    [Fact]
    public async Task BackgroundExpander_AdvancesDueAlerts_From300_To600_To1000()
    {
        var (provider, db, config, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var requester = await CreateUserAsync(userManager, "req3@test.com", "Requester 3", AppRoles.Requester);

        db.EmergencyAlerts.Add(new EmergencyAlert
        {
            RequesterId = requester.Id,
            Status = AlertStatus.Searching,
            SearchStep = 1,
            CurrentRadiusMeters = 300,
            LastExpandedAt = DateTime.UtcNow.AddSeconds(-30)
        });
        await db.SaveChangesAsync();

        var expander = new AlertSearchBackgroundService(
            provider.GetRequiredService<IServiceScopeFactory>(),
            config,
            NullLogger<AlertSearchBackgroundService>.Instance);

        var count1 = await expander.ExpandDueAlertsAsync(TimeSpan.FromSeconds(15));
        Assert.Equal(1, count1);
        var alert = await db.EmergencyAlerts.AsNoTracking().SingleAsync();
        Assert.Equal(2, alert.SearchStep);
        Assert.Equal(600, alert.CurrentRadiusMeters);

        // Simulate another 30 seconds passing
        var tracked = await db.EmergencyAlerts.SingleAsync();
        tracked.LastExpandedAt = DateTime.UtcNow.AddSeconds(-30);
        await db.SaveChangesAsync();

        var count2 = await expander.ExpandDueAlertsAsync(TimeSpan.FromSeconds(15));
        Assert.Equal(1, count2);
        alert = await db.EmergencyAlerts.AsNoTracking().SingleAsync();
        Assert.Equal(3, alert.SearchStep);
        Assert.Equal(1000, alert.CurrentRadiusMeters);

        // Step 3 is max -> should not expand further
        tracked.LastExpandedAt = DateTime.UtcNow.AddSeconds(-30);
        await db.SaveChangesAsync();
        var count3 = await expander.ExpandDueAlertsAsync(TimeSpan.FromSeconds(15));
        Assert.Equal(0, count3);
    }

    [Fact]
    public async Task AvailabilityController_SetsHourlyWindow_AndTogglesOff()
    {
        var (provider, db, _, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var medic = await CreateUserAsync(userManager, "avail@test.com", "Medic Avail", AppRoles.Medic);

        var controller = new AvailabilityController(db);
        TestHelpers.SetUser(controller, medic.Id, medic.Email!, AppRoles.Medic);

        var onResult = await controller.UpdateAvailability(
            new UpdateAvailabilityRequest { Latitude = 30.0444, Longitude = 31.2357, IsAvailable = true },
            CancellationToken.None);

        var okOn = Assert.IsType<OkObjectResult>(onResult.Result);
        var availOn = Assert.IsType<AvailabilityResponse>(okOn.Value);
        Assert.True(availOn.IsAvailable);
        Assert.NotNull(availOn.AvailableUntilUtc);

        var offResult = await controller.UpdateAvailability(
            new UpdateAvailabilityRequest { IsAvailable = false },
            CancellationToken.None);

        var okOff = Assert.IsType<OkObjectResult>(offResult.Result);
        var availOff = Assert.IsType<AvailabilityResponse>(okOff.Value);
        Assert.False(availOff.IsAvailable);
        Assert.Null(availOff.AvailableUntilUtc);
    }

    [Fact]
    public async Task MedicCancel_ReopensAlertForSearch_PreservesLocation_AndNotifiesRequester()
    {
        var (provider, db, config, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var requester = await CreateUserAsync(userManager, "req-mc@test.com", "Requester MC", AppRoles.Requester);
        var medic = await CreateUserAsync(userManager, "med-mc@test.com", "Medic MC", AppRoles.Medic);

        var fakeHub = new SignalRDeliveryTests.FakeHubContext();
        var fcm = new FcmNotificationService(db, NullLogger<FcmNotificationService>.Instance, config);
        var notifier = new AlertNotifier(fcm, fakeHub, NullLogger<AlertNotifier>.Instance);
        var lifecycle = new AlertLifecycleService(db, new MedicMatchingService(db), notifier);

        var created = await lifecycle.CreateAlertAsync(requester.Id, 30.0444, 31.2357, "Injury");
        var (_, accepted, _, _) = await lifecycle.AcceptAlertAsync(created.AlertId, medic.Id);
        Assert.True(accepted);

        fakeHub.SentMessages.Clear();

        // Medic cancels via AlertsController.Cancel
        var controller = new AlertsController(lifecycle);
        TestHelpers.SetUser(controller, medic.Id, medic.Email!, AppRoles.Medic);

        var cancelResult = await controller.Cancel(
            created.AlertId,
            new CancelAlertRequest { Reason = "Cancelled by medic (no penalty)" },
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(cancelResult.Result);
        var response = Assert.IsType<AlertResponse>(ok.Value);
        Assert.Equal(AlertStatus.Searching, response.Status);
        Assert.Null(response.AcceptedMedicId);
        Assert.False(response.IsLocationDeleted);

        // Location is preserved in DB for the ongoing emergency
        var dbAlert = await db.EmergencyAlerts.SingleAsync(a => a.Id == created.AlertId);
        Assert.NotNull(dbAlert.Location);
        Assert.Null(dbAlert.AcceptedMedicId);

        // Requester receives AlertStatusChanged both via alert group and direct user channel
        Assert.Contains(fakeHub.SentMessages, m => m.UserId == $"alert-{created.AlertId}" && m.Method == "AlertStatusChanged");
        Assert.Contains(fakeHub.SentMessages, m => m.UserId == requester.Id && m.Method == "AlertStatusChanged");
    }

    [Fact]
    public async Task RequesterCancel_AfterMedicAccepts_NotifiesMedic_AndBlocksProgressUpdates()
    {
        var (provider, db, config, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var requester = await CreateUserAsync(userManager, "req-bc@test.com", "Requester BC", AppRoles.Requester);
        var medic = await CreateUserAsync(userManager, "med-bc@test.com", "Medic BC", AppRoles.Medic);

        var fakeHub = new SignalRDeliveryTests.FakeHubContext();
        var fcm = new FcmNotificationService(db, NullLogger<FcmNotificationService>.Instance, config);
        var notifier = new AlertNotifier(fcm, fakeHub, NullLogger<AlertNotifier>.Instance);
        var lifecycle = new AlertLifecycleService(db, new MedicMatchingService(db), notifier);

        var created = await lifecycle.CreateAlertAsync(requester.Id, 30.0444, 31.2357, "Breathing");
        var (_, accepted, _, _) = await lifecycle.AcceptAlertAsync(created.AlertId, medic.Id);
        Assert.True(accepted);

        fakeHub.SentMessages.Clear();

        // Requester cancels the alert after medic accepted
        var (found, allowed, cancelled) = await lifecycle.CloseAndDeleteLocationAsync(
            created.AlertId, requester.Id, AlertStatus.Cancelled, "Cancelled by requester");

        Assert.True(found);
        Assert.True(allowed);
        Assert.Equal(AlertStatus.Cancelled, cancelled!.Status);

        // Accepted medic is notified via both alert group and direct user channel
        Assert.Contains(fakeHub.SentMessages, m => m.UserId == $"alert-{created.AlertId}" && m.Method == "AlertStatusChanged");
        Assert.Contains(fakeHub.SentMessages, m => m.UserId == medic.Id && m.Method == "AlertStatusChanged");

        // Subsequent medic progress buttons fail gracefully with BadRequest (never throw)
        var controller = new AlertsController(lifecycle);
        TestHelpers.SetUser(controller, medic.Id, medic.Email!, AppRoles.Medic);

        var enRouteResult = await controller.MarkEnRoute(created.AlertId, CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(enRouteResult.Result);

        var arrivedResult = await controller.MarkArrived(created.AlertId, CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(arrivedResult.Result);
    }

    private static async Task<ApplicationUser> CreateUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string name,
        string role)
    {
        var user = new ApplicationUser { UserName = email, Email = email, FullName = name };
        await userManager.CreateAsync(user, "Password1");
        await userManager.AddToRoleAsync(user, role);
        return user;
    }
}
