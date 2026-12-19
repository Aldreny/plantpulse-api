using PlantPulse.Domain.Enums;

namespace PlantPulse.Application.Rules;

public sealed record ThresholdRuleDto(
    Guid Id,
    string Name,
    string? Description,
    Guid? DeviceId,
    string? DeviceName,
    DeviceType? DeviceType,
    Metric Metric,
    ComparisonOperator Operator,
    decimal Threshold,
    int WindowSeconds,
    AlertSeverity Severity,
    bool IsEnabled);

public sealed record CreateThresholdRuleRequest(
    string Name,
    Metric Metric,
    ComparisonOperator Operator,
    decimal Threshold,
    int WindowSeconds,
    AlertSeverity Severity,
    Guid? DeviceId = null,
    DeviceType? DeviceType = null,
    string? Description = null);

public sealed record UpdateThresholdRuleRequest(
    string Name,
    Metric Metric,
    ComparisonOperator Operator,
    decimal Threshold,
    int WindowSeconds,
    AlertSeverity Severity,
    bool IsEnabled,
    Guid? DeviceId = null,
    DeviceType? DeviceType = null,
    string? Description = null);
