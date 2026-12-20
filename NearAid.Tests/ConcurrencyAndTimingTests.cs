using System.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NearAid.Api.Data;
using NearAid.Api.Services;
using NearAid.Shared.Constants;
using NearAid.Shared.Enums;
using NetTopologySuite.Geometries;

namespace NearAid.Tests;

/// <summary>
/// Student C – Milestone 3: Concurrency (first-accept-wins, release of other medics),
/// real-time status event broadcasts, and time-to-alert (&lt; 30 s target) measurements.
/// </summary>
public class ConcurrencyAndTimingTests
{
    [Fact]
    public async Task SimultaneousAccepts_ExactlyOneWinner_AndAllOthersRejected()
    {
        var (provider, db, _, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var requester = await CreateUserAsync(userManager, "req-conc@test.com", "Requester", AppRoles.Requester);

        const int medicCount = 10;
        var medics = new List<ApplicationUser>();
        for (var i = 0; i < medicCount; i++)
        {
            medics.Add(await CreateUserAsync(userManager, $"m{i}@test.com", $"Medic {i}", AppRoles.Medic));
        }

        var setupLifecycle = new AlertLifecycleService(db, new MedicMatchingService(db));
        var created = await setupLifecycle.CreateAlertAsync(requester.Id, 30.0444, 31.2357, "Cardiac arrest");

        // Launch 10 simultaneous AcceptAlertAsync calls behind a barrier
        var barrier = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = medics.Select(m => Task.Run(async () =>
        {
            await barrier.Task;
            using var scope = provider.CreateScope();
            var scopedDb = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var svc = new AlertLifecycleService(scopedDb, new MedicMatchingService(scopedDb));
            return await svc.AcceptAlertAsync(created.AlertId, m.Id);
        })).ToArray();

        barrier.SetResult();
        var results = await Task.WhenAll(tasks);

        var winners = results.Where(r => r.Accepted).ToList();
        var losers = results.Where(r => !r.Accepted).ToList();

        Assert.Single(winners);
        Assert.Equal(medicCount - 1, losers.Count);
        Assert.All(losers, l => Assert.True(l.Found));
    }

    [Fact]
    public async Task CreateAlert_NotifiesNearbyMedics_AndAcceptReleasesOtherMedics()
    {
        var (provider, db, config, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var now = DateTime.UtcNow;

        var requester = await CreateUserAsync(userManager, "req-rel@test.com", "Requester", AppRoles.Requester);
        var m1 = await SeedAvailableMedicAsync(userManager, db, "rel1@test.com", "Medic 1", 30.0445, 31.2357, now);
        var m2 = await SeedAvailableMedicAsync(userManager, db, "rel2@test.com", "Medic 2", 30.0446, 31.2357, now);
        var m3 = await SeedAvailableMedicAsync(userManager, db, "rel3@test.com", "Medic 3", 30.0447, 31.2357, now);

        var fakeHub = new SignalRDeliveryTests.FakeHubContext();
        var fcm = new FcmNotificationService(db, NullLogger<FcmNotificationService>.Instance, config);
        var notifier = new AlertNotifier(fcm, fakeHub, NullLogger<AlertNotifier>.Instance);
        var lifecycle = new AlertLifecycleService(db, new MedicMatchingService(db), notifier);

        // Act 1: Create alert -> notifies all 3 medics via SignalR IncomingAlert
        var sw = Stopwatch.StartNew();
        var created = await lifecycle.CreateAlertAsync(requester.Id, 30.0444, 31.2357, "Breathing difficulty");
        sw.Stop();

        Assert.Equal(AlertStatus.Notified, created.Status);
        Assert.Equal(3, created.MatchedMedics.Count);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(30), $"Time-to-alert {sw.Elapsed} exceeded 30 s target.");

        var incomingMessages = fakeHub.SentMessages.Where(m => m.Method == "IncomingAlert").ToList();
        Assert.Equal(3, incomingMessages.Count);

        // Act 2: Medic 1 accepts -> Medic 2 and Medic 3 receive AlertReleased
        var (_, accepted, _, _) = await lifecycle.AcceptAlertAsync(created.AlertId, m1.Id);
        Assert.True(accepted);

        var releasedMessages = fakeHub.SentMessages.Where(m => m.Method == "AlertReleased").ToList();
        Assert.Equal(2, releasedMessages.Count);
        Assert.Contains(releasedMessages, r => r.UserId == m2.Id);
        Assert.Contains(releasedMessages, r => r.UserId == m3.Id);
        Assert.DoesNotContain(releasedMessages, r => r.UserId == m1.Id);

        var recipientStates = await db.AlertRecipients
            .Where(r => r.AlertId == created.AlertId)
            .ToDictionaryAsync(r => r.MedicUserId, r => r.Response);

        Assert.Equal(AlertRecipientResponse.Accepted, recipientStates[m1.Id]);
        Assert.Equal(AlertRecipientResponse.Released, recipientStates[m2.Id]);
        Assert.Equal(AlertRecipientResponse.Released, recipientStates[m3.Id]);
    }

    [Fact]
    public async Task FullLifecycle_EmitsSignalRStatusEvents_AndDeclineExcludesFromIncoming()
    {
        var (provider, db, config, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var now = DateTime.UtcNow;

        var requester = await CreateUserAsync(userManager, "req-st@test.com", "Requester", AppRoles.Requester);
        var m1 = await SeedAvailableMedicAsync(userManager, db, "st1@test.com", "Medic A", 30.0445, 31.2357, now);
        var m2 = await SeedAvailableMedicAsync(userManager, db, "st2@test.com", "Medic B", 30.0446, 31.2357, now);

        var fakeHub = new SignalRDeliveryTests.FakeHubContext();
        var fcm = new FcmNotificationService(db, NullLogger<FcmNotificationService>.Instance, config);
        var notifier = new AlertNotifier(fcm, fakeHub, NullLogger<AlertNotifier>.Instance);
        var lifecycle = new AlertLifecycleService(db, new MedicMatchingService(db), notifier);

        var created = await lifecycle.CreateAlertAsync(requester.Id, 30.0444, 31.2357, "Severe bleeding");

        // Medic B declines -> no longer appears in Medic B's incoming list
        var (foundDecline, declined) = await lifecycle.DeclineAlertAsync(created.AlertId, m2.Id);
        Assert.True(foundDecline && declined);
        Assert.Empty(await lifecycle.GetIncomingAlertsForMedicAsync(m2.Id));
        Assert.Single(await lifecycle.GetIncomingAlertsForMedicAsync(m1.Id));

        // Medic A accepts -> EnRoute -> Arrived -> Closed
        await lifecycle.AcceptAlertAsync(created.AlertId, m1.Id);
        var enRoute = await lifecycle.UpdateProgressStatusAsync(created.AlertId, m1.Id, AlertStatus.EnRoute);
        Assert.Equal(AlertStatus.EnRoute, enRoute.Response!.Status);
        Assert.NotNull(enRoute.Response.RequesterLat); // Still visible to accepted medic while EnRoute

        var arrived = await lifecycle.UpdateProgressStatusAsync(created.AlertId, m1.Id, AlertStatus.Arrived);
        Assert.Equal(AlertStatus.Arrived, arrived.Response!.Status);

        var (_, _, closed) = await lifecycle.CloseAndDeleteLocationAsync(created.AlertId, m1.Id, AlertStatus.Closed, null);
        Assert.Equal(AlertStatus.Closed, closed!.Status);
        Assert.True(closed.IsLocationDeleted);

        var groupEvents = fakeHub.SentMessages
            .Where(m => m.UserId == $"alert-{created.AlertId}" && m.Method == "AlertStatusChanged")
            .ToList();
        Assert.Equal(5, groupEvents.Count); // Notified, Accepted, EnRoute, Arrived, Closed
    }

    [Fact]
    public async Task MedicCancel_RedispatchesToReleasedAndNewMedics_AndExcludesCancellingAndDeclined()
    {
        var (provider, db, config, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var now = DateTime.UtcNow;

        var requester = await CreateUserAsync(userManager, "req-rd@test.com", "Requester RD", AppRoles.Requester);
        var m1 = await SeedAvailableMedicAsync(userManager, db, "rd1@test.com", "Medic 1", 30.0445, 31.2357, now);
        var m2 = await SeedAvailableMedicAsync(userManager, db, "rd2@test.com", "Medic 2", 30.0446, 31.2357, now);
        var m3 = await SeedAvailableMedicAsync(userManager, db, "rd3@test.com", "Medic 3", 30.0447, 31.2357, now);

        var fakeHub = new SignalRDeliveryTests.FakeHubContext();
        var fcm = new FcmNotificationService(db, NullLogger<FcmNotificationService>.Instance, config);
        var notifier = new AlertNotifier(fcm, fakeHub, NullLogger<AlertNotifier>.Instance);
        var lifecycle = new AlertLifecycleService(db, new MedicMatchingService(db), notifier);

        var created = await lifecycle.CreateAlertAsync(requester.Id, 30.0444, 31.2357, "Unconscious");

        // Medic 3 explicitly declines
        await lifecycle.DeclineAlertAsync(created.AlertId, m3.Id);

        // Medic 1 accepts -> Medic 2 is released
        var (_, accepted1, _, _) = await lifecycle.AcceptAlertAsync(created.AlertId, m1.Id);
        Assert.True(accepted1);
        Assert.Empty(await lifecycle.GetIncomingAlertsForMedicAsync(m2.Id));

        // Medic 4 becomes available nearby while Medic 1 was handling the alert
        var m4 = await SeedAvailableMedicAsync(userManager, db, "rd4@test.com", "Medic 4", 30.0448, 31.2357, now);

        fakeHub.SentMessages.Clear();

        // Medic 1 cancels -> alert re-dispatches to Medic 2 (previously Released) and Medic 4 (new),
        // but NOT Medic 1 (cancelled) and NOT Medic 3 (declined)
        var (found, allowed, response) = await lifecycle.MedicCancelAlertAsync(created.AlertId, m1.Id, "Cannot make it");
        Assert.True(found);
        Assert.True(allowed);
        Assert.Equal(AlertStatus.Notified, response!.Status);
        Assert.Null(response.AcceptedMedicId);

        var redispatchedIncoming = fakeHub.SentMessages
            .Where(m => m.Method == "IncomingAlert")
            .Select(m => m.UserId)
            .ToList();

        Assert.Contains(m2.Id, redispatchedIncoming);
        Assert.Contains(m4.Id, redispatchedIncoming);
        Assert.DoesNotContain(m1.Id, redispatchedIncoming);
        Assert.DoesNotContain(m3.Id, redispatchedIncoming);

        // Incoming alerts endpoint reflects the re-dispatch accurately
        Assert.Single(await lifecycle.GetIncomingAlertsForMedicAsync(m2.Id));
        Assert.Single(await lifecycle.GetIncomingAlertsForMedicAsync(m4.Id));
        Assert.Empty(await lifecycle.GetIncomingAlertsForMedicAsync(m1.Id));
        Assert.Empty(await lifecycle.GetIncomingAlertsForMedicAsync(m3.Id));

        // Medic 2 can now accept the re-dispatched emergency and receive coordinates
        var (_, accepted2, _, resp2) = await lifecycle.AcceptAlertAsync(created.AlertId, m2.Id);
        Assert.True(accepted2);
        Assert.Equal(AlertStatus.Accepted, resp2!.Status);
        Assert.Equal(m2.Id, resp2.AcceptedMedicId);
        Assert.Equal(30.0444, resp2.RequesterLat);
        Assert.Equal(31.2357, resp2.RequesterLon);
    }

    private static async Task<ApplicationUser> CreateUserAsync(
        UserManager<ApplicationUser> userManager, string email, string fullName, string role)
    {
        var user = new ApplicationUser { UserName = email, Email = email, FullName = fullName };
        await userManager.CreateAsync(user, "Password1");
        await userManager.AddToRoleAsync(user, role);
        return user;
    }

    private static async Task<ApplicationUser> SeedAvailableMedicAsync(
        UserManager<ApplicationUser> userManager,
        AppDbContext db,
        string email,
        string fullName,
        double lat,
        double lon,
        DateTime now)
    {
        var user = await CreateUserAsync(userManager, email, fullName, AppRoles.Medic);
        db.MedicProfiles.Add(new MedicProfile
        {
            UserId = user.Id,
            Status = VerificationStatus.Approved,
            Level = MedicLevel.Doctor
        });
        db.MedicLocations.Add(new MedicLocation
        {
            UserId = user.Id,
            Location = new Point(lon, lat) { SRID = 4326 },
            IsAvailable = true,
            RecordedAt = now,
            ExpiresAt = now.AddHours(1)
        });
        db.DeviceTokens.Add(new DeviceToken
        {
            UserId = user.Id,
            Token = $"fcm_{user.Id}",
            Platform = "Android"
        });
        await db.SaveChangesAsync();
        return user;
    }
}
