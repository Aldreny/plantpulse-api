using PlantPulse.Domain.Enums;

namespace PlantPulse.Application.Alerts;

public sealed record AlertEventDto(AlertEventType Type, DateTimeOffset At, string Actor, string? Note);

public sealed record AlertDto(
    Guid Id,
    Guid DeviceId,
    string DeviceName,
    string DeviceLocation,
    Guid RuleId,
    string RuleName,
    AlertStatus Status,
    AlertSeverity Severity,
    string Message,
    decimal TriggerValue,
    DateTimeOffset OpenedAt,
    DateTimeOffset? AcknowledgedAt,
    string? AcknowledgedBy,
    DateTimeOffset? ResolvedAt,
    string? ResolvedBy,
    IReadOnlyList<AlertEventDto> Events);

public sealed record AlertQuery(AlertStatus? Status = null, Guid? DeviceId = null, int Page = 1, int PageSize = 25);

public sealed record AlertDecisionRequest(string? Note = null);
