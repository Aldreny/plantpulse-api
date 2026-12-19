using PlantPulse.Application.Alerts;
using PlantPulse.Application.Common.Interfaces;
using PlantPulse.Application.Devices;
using PlantPulse.Application.Ingest;
using PlantPulse.Application.Rules;
using PlantPulse.Domain.Entities;

namespace PlantPulse.Application.Evaluation;

public sealed class RuleEvaluationService : IRuleEvaluationService
{
    /// <summary>How close the oldest reading must be to the start of the window to count as coverage.</summary>
    private static readonly TimeSpan CoverageTolerance = TimeSpan.FromSeconds(30);

    private readonly IRuleRepository _rules;
    private readonly IDeviceRepository _devices;
    private readonly IReadingRepository _readings;
    private readonly IAlertRepository _alerts;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITelemetryNotifier _notifier;
    private readonly IDateTimeProvider _clock;

    public RuleEvaluationService(
        IRuleRepository rules,
        IDeviceRepository devices,
        IReadingRepository readings,
        IAlertRepository alerts,
        IUnitOfWork unitOfWork,
        ITelemetryNotifier notifier,
        IDateTimeProvider clock)
    {
        _rules = rules;
        _devices = devices;
        _readings = readings;
        _alerts = alerts;
        _unitOfWork = unitOfWork;
        _notifier = notifier;
        _clock = clock;
    }

    public async Task<RuleEvaluationResult> EvaluateAsync(CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var rules = await _rules.GetAllAsync(false, cancellationToken);
        var devices = await _devices.GetAllAsync(false, cancellationToken);

        var evaluated = 0;
        var opened = 0;
        var resolved = 0;
        var openedIds = new List<Guid>();

        foreach (var rule in rules)
        {
            foreach (var device in devices.Where(rule.AppliesTo))
            {
                evaluated++;

                var window = TimeSpan.FromSeconds(rule.WindowSeconds);
                var from = now - window;
                var readings = await _readings.GetWindowAsync(device.Id, from, now, 2000, cancellationToken);

                // Only readings that carry the metric can prove or disprove the rule.
                var samples = readings
                    .Where(reading => reading.ValueFor(rule.Metric).HasValue)
                    .ToList();

                if (samples.Count == 0)
                {
                    continue;
                }

                var latestValue = samples[^1].ValueFor(rule.Metric)!.Value;
                var covered = samples[0].RecordedAt <= from + CoverageTolerance;
                var holdsForWholeWindow = covered && samples.All(reading => rule.IsSatisfiedBy(reading.ValueFor(rule.Metric)!.Value));

                var openAlert = await _alerts.FindOpenAsync(device.Id, rule.Id, cancellationToken);

                if (holdsForWholeWindow && openAlert is null)
                {
                    var alert = Alert.Open(rule, device, latestValue, now);
                    await _alerts.AddAsync(alert, cancellationToken);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);

                    opened++;
                    openedIds.Add(alert.Id);
                    await _notifier.AlertChangedAsync(ToDto(alert, device, rule), cancellationToken);
                }
                else if (openAlert is not null && !rule.IsSatisfiedBy(latestValue))
                {
                    openAlert.Resolve("system", now, "The condition cleared.");
                    await _unitOfWork.SaveChangesAsync(cancellationToken);

                    resolved++;
                    await _notifier.AlertChangedAsync(ToDto(openAlert, device, rule), cancellationToken);
                }
            }
        }

        return new RuleEvaluationResult(evaluated, opened, resolved, openedIds);
    }

    private static AlertDto ToDto(Alert alert, Device device, ThresholdRule rule) => new(
        alert.Id,
        alert.DeviceId,
        device.Name,
        device.Location,
        alert.RuleId,
        rule.Name,
        alert.Status,
        alert.Severity,
        alert.Message,
        alert.TriggerValue,
        alert.OpenedAt,
        alert.AcknowledgedAt,
        alert.AcknowledgedBy,
        alert.ResolvedAt,
        alert.ResolvedBy,
        alert.Events.Select(entry => new AlertEventDto(entry.Type, entry.At, entry.Actor, entry.Note)).ToList());
}
