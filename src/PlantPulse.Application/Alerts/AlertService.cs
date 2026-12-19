using PlantPulse.Application.Common.Interfaces;
using PlantPulse.Application.Common.Models;
using PlantPulse.Application.Devices;
using PlantPulse.Application.Rules;
using PlantPulse.Domain.Entities;
using PlantPulse.Domain.Exceptions;

namespace PlantPulse.Application.Alerts;

public sealed class AlertService : IAlertService
{
    private readonly IAlertRepository _alerts;
    private readonly IDeviceRepository _devices;
    private readonly IRuleRepository _rules;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITelemetryNotifier _notifier;
    private readonly IDateTimeProvider _clock;

    public AlertService(
        IAlertRepository alerts,
        IDeviceRepository devices,
        IRuleRepository rules,
        IUnitOfWork unitOfWork,
        ITelemetryNotifier notifier,
        IDateTimeProvider clock)
    {
        _alerts = alerts;
        _devices = devices;
        _rules = rules;
        _unitOfWork = unitOfWork;
        _notifier = notifier;
        _clock = clock;
    }

    public async Task<PagedResult<AlertDto>> GetPagedAsync(AlertQuery query, CancellationToken cancellationToken = default)
    {
        var (page, pageSize) = Paging.Normalize(query.Page, query.PageSize);
        var result = await _alerts.GetPagedAsync(query with { Page = page, PageSize = pageSize }, cancellationToken);
        var names = await LoadNamesAsync(result.Items, cancellationToken);
        var items = result.Items.Select(alert => Map(alert, names)).ToList();
        return new PagedResult<AlertDto>(items, result.Page, result.PageSize, result.TotalCount);
    }

    public async Task<AlertDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var alert = await _alerts.GetByIdAsync(id, cancellationToken)
                    ?? throw NotFoundException.For("Alert", id);
        var names = await LoadNamesAsync(new[] { alert }, cancellationToken);
        return Map(alert, names);
    }

    public async Task<AlertDto> AcknowledgeAsync(Guid id, string actor, AlertDecisionRequest request, CancellationToken cancellationToken = default)
    {
        var alert = await _alerts.GetByIdAsync(id, cancellationToken)
                    ?? throw NotFoundException.For("Alert", id);

        alert.Acknowledge(actor, _clock.UtcNow, request.Note);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var names = await LoadNamesAsync(new[] { alert }, cancellationToken);
        var dto = Map(alert, names);
        await _notifier.AlertChangedAsync(dto, cancellationToken);
        return dto;
    }

    public async Task<AlertDto> ResolveAsync(Guid id, string actor, AlertDecisionRequest request, CancellationToken cancellationToken = default)
    {
        var alert = await _alerts.GetByIdAsync(id, cancellationToken)
                    ?? throw NotFoundException.For("Alert", id);

        alert.Resolve(actor, _clock.UtcNow, request.Note);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var names = await LoadNamesAsync(new[] { alert }, cancellationToken);
        var dto = Map(alert, names);
        await _notifier.AlertChangedAsync(dto, cancellationToken);
        return dto;
    }

    private async Task<(Dictionary<Guid, Device> Devices, Dictionary<Guid, ThresholdRule> Rules)> LoadNamesAsync(
        IEnumerable<Alert> alerts,
        CancellationToken cancellationToken)
    {
        var alertList = alerts.ToList();
        var deviceIds = alertList.Select(alert => alert.DeviceId).Distinct().ToHashSet();
        var ruleIds = alertList.Select(alert => alert.RuleId).Distinct().ToHashSet();

        var devices = (await _devices.GetAllAsync(true, cancellationToken))
            .Where(device => deviceIds.Contains(device.Id))
            .ToDictionary(device => device.Id);

        var rules = (await _rules.GetAllAsync(true, cancellationToken))
            .Where(rule => ruleIds.Contains(rule.Id))
            .ToDictionary(rule => rule.Id);

        return (devices, rules);
    }

    private static AlertDto Map(Alert alert, (Dictionary<Guid, Device> Devices, Dictionary<Guid, ThresholdRule> Rules) names) => new(
        alert.Id,
        alert.DeviceId,
        names.Devices.TryGetValue(alert.DeviceId, out var device) ? device.Name : "unknown device",
        names.Devices.TryGetValue(alert.DeviceId, out var located) ? located.Location : string.Empty,
        alert.RuleId,
        names.Rules.TryGetValue(alert.RuleId, out var rule) ? rule.Name : "unknown rule",
        alert.Status,
        alert.Severity,
        alert.Message,
        alert.TriggerValue,
        alert.OpenedAt,
        alert.AcknowledgedAt,
        alert.AcknowledgedBy,
        alert.ResolvedAt,
        alert.ResolvedBy,
        alert.Events.OrderBy(entry => entry.At)
            .Select(entry => new AlertEventDto(entry.Type, entry.At, entry.Actor, entry.Note))
            .ToList());
}
