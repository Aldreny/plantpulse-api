using PlantPulse.Application.Alerts;
using PlantPulse.Application.Common.Interfaces;
using PlantPulse.Application.Devices;
using PlantPulse.Application.Ingest;
using PlantPulse.Domain.Enums;
using PlantPulse.Domain.Exceptions;

namespace PlantPulse.Application.Dashboard;

public sealed class DashboardService : IDashboardService
{
    private const int MaxSeriesPoints = 180;

    private readonly IDeviceRepository _devices;
    private readonly IReadingRepository _readings;
    private readonly IAlertRepository _alerts;
    private readonly IAlertService _alertService;
    private readonly IDateTimeProvider _clock;

    public DashboardService(
        IDeviceRepository devices,
        IReadingRepository readings,
        IAlertRepository alerts,
        IAlertService alertService,
        IDateTimeProvider clock)
    {
        _devices = devices;
        _readings = readings;
        _alerts = alerts;
        _alertService = alertService;
        _clock = clock;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var devices = await _devices.GetAllAsync(false, cancellationToken);

        var snapshots = new List<DeviceSnapshotDto>(devices.Count);
        var reporting = 0;
        var openAlerts = 0;

        foreach (var device in devices)
        {
            var latest = await _readings.GetLatestAsync(device.Id, cancellationToken);
            var deviceOpenAlerts = await _alerts.CountOpenAsync(device.Id, cancellationToken);
            openAlerts += deviceOpenAlerts;

            if (device.LastSeenAt is not null && device.LastSeenAt >= now.AddMinutes(-5))
            {
                reporting++;
            }

            snapshots.Add(new DeviceSnapshotDto(
                device.Id,
                device.Name,
                device.Location,
                device.Type,
                device.IsActive,
                device.LastSeenAt,
                latest?.RecordedAt,
                latest?.Temperature,
                latest?.Pressure,
                latest?.Running,
                deviceOpenAlerts));
        }

        var recentAlerts = await _alerts.GetRecentAsync(10, cancellationToken);
        var alertDtos = new List<AlertDto>(recentAlerts.Count);
        foreach (var alert in recentAlerts)
        {
            alertDtos.Add(await _alertService.GetByIdAsync(alert.Id, cancellationToken));
        }

        var critical = alertDtos.Count(alert => alert.Status != AlertStatus.Resolved && alert.Severity == AlertSeverity.Critical);

        return new DashboardSummaryDto(
            now,
            snapshots.Count,
            reporting,
            openAlerts,
            critical,
            snapshots.OrderBy(snapshot => snapshot.Name).ToList(),
            alertDtos);
    }

    public async Task<IReadOnlyList<SeriesPointDto>> GetSeriesAsync(Guid deviceId, int minutes, CancellationToken cancellationToken = default)
    {
        if (minutes is < 1 or > 60 * 24 * 7)
        {
            throw new DomainException("The series window must be between 1 minute and 7 days.");
        }

        var to = _clock.UtcNow;
        var from = to.AddMinutes(-minutes);
        var readings = await _readings.GetWindowAsync(deviceId, from, to, 5000, cancellationToken);

        if (readings.Count == 0)
        {
            // Raw rows may already have been rolled up; the hourly buckets still give a trend.
            var aggregates = await _readings.GetAggregatesAsync(deviceId, from, cancellationToken);
            return aggregates
                .Select(aggregate => new SeriesPointDto(aggregate.BucketStart, aggregate.AvgTemperature, aggregate.AvgPressure, null))
                .ToList();
        }

        if (readings.Count <= MaxSeriesPoints)
        {
            return readings
                .Select(reading => new SeriesPointDto(reading.RecordedAt, reading.Temperature, reading.Pressure, reading.Running))
                .ToList();
        }

        var chunkSize = (int)Math.Ceiling(readings.Count / (double)MaxSeriesPoints);
        var points = new List<SeriesPointDto>(MaxSeriesPoints);

        foreach (var chunk in readings.Chunk(chunkSize))
        {
            var temperatures = chunk.Where(reading => reading.Temperature.HasValue).Select(reading => reading.Temperature!.Value).ToList();
            var pressures = chunk.Where(reading => reading.Pressure.HasValue).Select(reading => reading.Pressure!.Value).ToList();

            points.Add(new SeriesPointDto(
                chunk[0].RecordedAt,
                temperatures.Count == 0 ? null : decimal.Round(temperatures.Average(), 2),
                pressures.Count == 0 ? null : decimal.Round(pressures.Average(), 2),
                chunk[^1].Running));
        }

        return points;
    }
}
