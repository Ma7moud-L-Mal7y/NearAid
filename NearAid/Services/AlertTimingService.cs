using System.Text;

namespace NearAid.Services;

public interface IAlertTimingService
{
    void Record(int alertId, string role, string eventName, string? notes = null);
    string GetCsvPath();
    Task ExportCsvAsync();
}

/// <summary>
/// Student C – Milestone 3: records time-to-alert (<= 30 s target) and
/// accept/decline decision (<= 10 s target) timestamps and exports them as CSV.
/// </summary>
public class AlertTimingService : IAlertTimingService
{
    private readonly object _gate = new();
    private readonly Dictionary<int, DateTime> _alertStartUtc = new();
    private readonly string _csvPath;

    public AlertTimingService() : this(GetDefaultPath()) { }

    public AlertTimingService(string csvPath)
    {
        _csvPath = csvPath;
    }

    public string GetCsvPath() => _csvPath;

    public void Record(int alertId, string role, string eventName, string? notes = null)
    {
        var now = DateTime.UtcNow;
        double elapsedMs = 0;

        lock (_gate)
        {
            if (!_alertStartUtc.TryGetValue(alertId, out var start))
            {
                _alertStartUtc[alertId] = now;
            }
            else
            {
                elapsedMs = Math.Max(0, (now - start).TotalMilliseconds);
            }

            var dir = Path.GetDirectoryName(_csvPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var writeHeader = !File.Exists(_csvPath);
            var sb = new StringBuilder();
            if (writeHeader)
                sb.AppendLine("alert_id,role,event_name,utc_timestamp,elapsed_ms,notes");

            var safeNotes = (notes ?? string.Empty).Replace("\"", "\"\"");
            sb.AppendLine($"{alertId},{role},{eventName},{now:O},{elapsedMs:F1},\"{safeNotes}\"");
            File.AppendAllText(_csvPath, sb.ToString());
        }
    }

    public async Task ExportCsvAsync()
    {
        if (!File.Exists(_csvPath))
            return;

        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = "NearAid Alert Timings (CSV)",
            File = new ShareFile(_csvPath)
        });
    }

    private static string GetDefaultPath()
    {
        try
        {
            return Path.Combine(FileSystem.AppDataDirectory, "alert_timings.csv");
        }
        catch
        {
            return Path.Combine(Path.GetTempPath(), "nearaid_alert_timings.csv");
        }
    }
}
