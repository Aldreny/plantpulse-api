using PlantPulse.Domain.Common;
using PlantPulse.Domain.Enums;
using PlantPulse.Domain.Exceptions;

namespace PlantPulse.Domain.Entities;

/// <summary>
/// One alert per rule and device while the condition holds. The entity owns the lifecycle
/// (open, acknowledged, resolved) and writes an event row for every transition, so the history
/// of what happened is kept even after the alert is resolved.
/// </summary>
public class Alert : BaseEntity
{
    public Guid DeviceId { get; private set; }

    public Guid RuleId { get; private set; }

    public AlertStatus Status { get; private set; } = AlertStatus.Open;

    public AlertSeverity Severity { get; private set; }

    public string Message { get; private set; } = string.Empty;

    public decimal TriggerValue { get; private set; }

    public DateTimeOffset OpenedAt { get; private set; }

    public DateTimeOffset? AcknowledgedAt { get; private set; }

    public string? AcknowledgedBy { get; private set; }

    public DateTimeOffset? ResolvedAt { get; private set; }

    public string? ResolvedBy { get; private set; }

    public List<AlertEvent> Events { get; private set; } = new();

    private Alert()
    {
    }

    public static Alert Open(ThresholdRule rule, Device device, decimal triggerValue, DateTimeOffset at)
    {
        var alert = new Alert
        {
            DeviceId = device.Id,
            RuleId = rule.Id,
            Severity = rule.Severity,
            TriggerValue = triggerValue,
            OpenedAt = at,
            Message = $"{device.Name} ({device.Location}) {rule.Describe()} and reached {triggerValue:0.##}."
        };

        alert.Events.Add(AlertEvent.Record(alert.Id, AlertEventType.Opened, at, "system", alert.Message));
        return alert;
    }

    public void Acknowledge(string actor, DateTimeOffset at, string? note = null)
    {
        if (Status != AlertStatus.Open)
        {
            throw new ConflictException($"Only an open alert can be acknowledged. This one is {Status}.");
        }

        Status = AlertStatus.Acknowledged;
        AcknowledgedAt = at;
        AcknowledgedBy = actor;
        Events.Add(AlertEvent.Record(Id, AlertEventType.Acknowledged, at, actor, note));
        Touch(at);
    }

    public void Resolve(string actor, DateTimeOffset at, string? note = null)
    {
        if (Status == AlertStatus.Resolved)
        {
            throw new ConflictException("This alert is already resolved.");
        }

        Status = AlertStatus.Resolved;
        ResolvedAt = at;
        ResolvedBy = actor;
        Events.Add(AlertEvent.Record(Id, AlertEventType.Resolved, at, actor, note));
        Touch(at);
    }

    public bool IsOpen => Status != AlertStatus.Resolved;
}
