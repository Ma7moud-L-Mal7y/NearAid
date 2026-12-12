using NearAid.Shared.Enums;
using NearAid.Shared.Services;

namespace NearAid.Tests;

public class MockAlertServiceTests
{
    [Fact]
    public async Task CreateAlertAsync_CreatesSearchingAlert()
    {
        var svc = new MockAlertService { StepDelay = TimeSpan.FromHours(1) };

        var alert = await svc.CreateAlertAsync(30.1, 31.2, "fall");

        Assert.True(alert.AlertId > 0);
        Assert.Equal(AlertStatus.Searching, alert.Status);
        Assert.Equal("fall", alert.Notes);
        Assert.Equal(30.1, alert.RequesterLat);
    }

    [Fact]
    public async Task CancelAsync_ClosesAlertAndDeletesLocation()
    {
        var svc = new MockAlertService { StepDelay = TimeSpan.FromHours(1) };
        var created = await svc.CreateAlertAsync(30.1, 31.2);

        var cancelled = await svc.CancelAsync(created.AlertId, "mistake");

        Assert.Equal(AlertStatus.Cancelled, cancelled.Status);
        Assert.Null(cancelled.RequesterLat);
        Assert.Null(cancelled.RequesterLon);
        Assert.True(cancelled.IsLocationDeleted);
        Assert.Equal("mistake", cancelled.CancellationReason);
    }

    [Fact]
    public async Task Progression_ReachesClosed()
    {
        var svc = new MockAlertService { StepDelay = TimeSpan.FromMilliseconds(20) };
        var seen = new List<AlertStatus>();
        var closedTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        svc.AlertChanged += a =>
        {
            lock (seen) seen.Add(a.Status);
            if (a.Status == AlertStatus.Closed)
                closedTcs.TrySetResult();
        };

        var created = await svc.CreateAlertAsync(30.1, 31.2);
        var completed = await Task.WhenAny(closedTcs.Task, Task.Delay(TimeSpan.FromSeconds(5)));
        Assert.Same(closedTcs.Task, completed);

        var final = await svc.GetAlertAsync(created.AlertId);
        Assert.NotNull(final);
        Assert.Equal(AlertStatus.Closed, final!.Status);
        lock (seen)
        {
            Assert.Contains(AlertStatus.Accepted, seen);
            Assert.Contains(AlertStatus.EnRoute, seen);
            Assert.Contains(AlertStatus.Arrived, seen);
            Assert.Contains(AlertStatus.Closed, seen);
        }
    }

    [Fact]
    public async Task AcceptAlertAsync_ReturnsSuccessAndSetsAccepted()
    {
        var svc = new MockAlertService { StepDelay = TimeSpan.FromHours(1) };
        var created = await svc.CreateAlertAsync(30.1, 31.2);

        var result = await svc.AcceptAlertAsync(created.AlertId);

        Assert.True(result.Success);
        Assert.Equal(AlertStatus.Accepted, result.Alert!.Status);
        Assert.Equal("mock-medic", result.Alert.AcceptedMedicId);
    }

    [Fact]
    public async Task AcceptAlertAsync_WhenTaken_ReturnsFailure()
    {
        var svc = new MockAlertService { StepDelay = TimeSpan.FromHours(1) };
        var created = await svc.CreateAlertAsync(30.1, 31.2);
        svc.SimulateAlertTaken(created.AlertId);

        var result = await svc.AcceptAlertAsync(created.AlertId);

        Assert.False(result.Success);
        Assert.Contains("another medic", result.Message!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AcceptAlertAsync_WhenCancelled_ReturnsFailure()
    {
        var svc = new MockAlertService { StepDelay = TimeSpan.FromHours(1) };
        var created = await svc.CreateAlertAsync(30.1, 31.2);
        svc.SimulateAlertCancelled(created.AlertId);

        var result = await svc.AcceptAlertAsync(created.AlertId);

        Assert.False(result.Success);
        Assert.Contains("no longer active", result.Message!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SimulateIncomingAlert_RaisesIncomingEvent()
    {
        var svc = new MockAlertService { StepDelay = TimeSpan.FromHours(1) };
        IncomingAlertEvent? received = null;
        svc.IncomingAlert += e => received = e;

        var alert = svc.SimulateIncomingAlert("Breathing", 150);

        Assert.NotNull(received);
        Assert.Equal(alert.AlertId, received!.AlertId);
        Assert.Equal("Breathing", received.EmergencyType);
        Assert.Equal(150, received.DistanceMeters);
    }

    [Fact]
    public async Task DeclineAlertAsync_WhenTaken_ReturnsFailure()
    {
        var svc = new MockAlertService { StepDelay = TimeSpan.FromHours(1) };
        var created = await svc.CreateAlertAsync(30.1, 31.2);
        svc.SimulateAlertTaken(created.AlertId);

        var result = await svc.DeclineAlertAsync(created.AlertId);

        Assert.False(result.Success);
    }
}
