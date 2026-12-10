using NearAid.Shared.DTOs;
using NearAid.Shared.Enums;

namespace NearAid.Shared.Services;

public interface IAlertService
{
    event Action<AlertResponse>? AlertChanged;

    Task<AlertResponse> CreateAlertAsync(double latitude, double longitude, string? notes = null, CancellationToken ct = default);
    Task<AlertResponse?> GetAlertAsync(int id, CancellationToken ct = default);
    Task<AlertResponse> AcceptAlertAsync(int id, CancellationToken ct = default);
    Task<AlertResponse> DeclineAlertAsync(int id, CancellationToken ct = default);
    Task<AlertResponse> MarkEnRouteAsync(int id, CancellationToken ct = default);
    Task<AlertResponse> MarkArrivedAsync(int id, CancellationToken ct = default);
    Task<AlertResponse> CompleteAsync(int id, string? reason = null, CancellationToken ct = default);
    Task<AlertResponse> CancelAsync(int id, string? reason = null, CancellationToken ct = default);
    Task<AlertResponse> ReportFalseAlarmAsync(int id, string? reason = null, CancellationToken ct = default);
}
