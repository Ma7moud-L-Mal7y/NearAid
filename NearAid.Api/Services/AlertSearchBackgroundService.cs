using Microsoft.EntityFrameworkCore;
using NearAid.Shared.Enums;

namespace NearAid.Api.Services;

/// <summary>
/// Periodically expands active Searching alerts through the timed radius steps:
/// 300 m (Step 1) -> 600 m (Step 2) -> 1000 m (Step 3).
/// </summary>
public class AlertSearchBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<AlertSearchBackgroundService> _logger;

    public AlertSearchBackgroundService(
        IServiceScopeFactory scopeFactory,
        IConfiguration config,
        ILogger<AlertSearchBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _config = config;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var stepSeconds = int.TryParse(_config["Alerts:ExpandStepSeconds"], out var s) && s > 0 ? s : 15;
        var pollInterval = TimeSpan.FromSeconds(5);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ExpandDueAlertsAsync(TimeSpan.FromSeconds(stepSeconds), stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Error expanding active emergency alerts.");
            }

            await Task.Delay(pollInterval, stoppingToken);
        }
    }

    public async Task<int> ExpandDueAlertsAsync(TimeSpan stepInterval, CancellationToken ct = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var matching = scope.ServiceProvider.GetService<MedicMatchingService>();
        var lifecycle = scope.ServiceProvider.GetService<AlertLifecycleService>();

        var cutoff = DateTime.UtcNow - stepInterval;
        var maxStep = MedicMatchingService.SearchRadiusStepsMeters.Length;

        var dueAlerts = await db.EmergencyAlerts
            .Where(a => (a.Status == AlertStatus.Searching || a.Status == AlertStatus.Notified)
                && a.SearchStep < maxStep
                && a.LastExpandedAt <= cutoff)
            .ToListAsync(ct);

        if (dueAlerts.Count == 0)
            return 0;

        var now = DateTime.UtcNow;
        foreach (var alert in dueAlerts)
        {
            alert.SearchStep++;
            alert.CurrentRadiusMeters = MedicMatchingService.GetRadiusForStep(alert.SearchStep);
            alert.LastExpandedAt = now;
        }

        await db.SaveChangesAsync(ct);

        if (matching is not null && lifecycle is not null)
        {
            foreach (var alert in dueAlerts.Where(a => a.Location is not null))
            {
                var matches = await matching.FindNearbyMedicsAsync(
                    alert.Location!.Y, alert.Location.X, alert.CurrentRadiusMeters, now, ct);
                await lifecycle.DispatchNewMatchesAsync(alert, matches, ct);
            }
        }

        return dueAlerts.Count;
    }
}
