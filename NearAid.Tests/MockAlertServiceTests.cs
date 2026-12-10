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
        svc.AlertChanged += a => seen.Add(a.Status);

        var created = await svc.CreateAlertAsync(30.1, 31.2);
        await Task.Delay(250);

        var final = await svc.GetAlertAsync(created.AlertId);
        Assert.NotNull(final);
        Assert.Equal(AlertStatus.Closed, final!.Status);
        Assert.Contains(AlertStatus.Accepted, seen);
        Assert.Contains(AlertStatus.EnRoute, seen);
        Assert.Contains(AlertStatus.Arrived, seen);
        Assert.Contains(AlertStatus.Closed, seen);
    }
}
