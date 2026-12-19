using PlantPulse.Application.Alerts;
using PlantPulse.Domain.Enums;

namespace PlantPulse.Application.Dashboard;

public sealed record DeviceSnapshotDto(
    Guid Id,
    string Name,
    string Location,
    DeviceType Type,
    bool IsActive,
    DateTimeOffset? LastSeenAt,
    DateTimeOffset? LastReadingAt,
    decimal? Temperature,
    decimal? Pressure,
    bool? Running,
    int OpenAlerts);

public sealed record SeriesPointDto(DateTimeOffset At, decimal? Temperature, decimal? Pressure, bool? Running);

public sealed record DashboardSummaryDto(
    DateTimeOffset GeneratedAt,
    int DeviceCount,
    int DevicesReporting,
    int OpenAlerts,
    int CriticalAlerts,
    IReadOnlyList<DeviceSnapshotDto> Devices,
    IReadOnlyList<AlertDto> LatestAlerts);

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SeriesPointDto>> GetSeriesAsync(Guid deviceId, int minutes, CancellationToken cancellationToken = default);
}
