using PlantPulse.Domain.Common;
using PlantPulse.Domain.Enums;
using PlantPulse.Domain.Exceptions;

namespace PlantPulse.Domain.Entities;

/// <summary>
/// A condition that has to hold for a whole window before it becomes an alert, for example
/// "temperature above 80 for 5 minutes". A rule targets one device, or every device of a type.
/// </summary>
public class ThresholdRule : BaseEntity
{
    public const int MinWindowSeconds = 30;
    public const int MaxWindowSeconds = 24 * 60 * 60;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public Guid? DeviceId { get; private set; }

    public DeviceType? DeviceType { get; private set; }

    public Metric Metric { get; set; }

    public ComparisonOperator Operator { get; set; }

    public decimal Threshold { get; set; }

    public int WindowSeconds { get; set; }

    public AlertSeverity Severity { get; set; }

    public bool IsEnabled { get; private set; } = true;

    public static ThresholdRule Create(
        string name,
        Metric metric,
        ComparisonOperator comparison,
        decimal threshold,
        int windowSeconds,
        AlertSeverity severity,
        Guid? deviceId = null,
        DeviceType? deviceType = null,
        string? description = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Rule name is required.");
        }

        if (windowSeconds < MinWindowSeconds || windowSeconds > MaxWindowSeconds)
        {
            throw new DomainException($"The window must be between {MinWindowSeconds} and {MaxWindowSeconds} seconds.");
        }

        if (deviceId is null && deviceType is null)
        {
            throw new DomainException("A rule must target a device or a device type.");
        }

        if (deviceId is not null && deviceType is not null)
        {
            throw new DomainException("A rule targets either one device or a device type, not both.");
        }

        return new ThresholdRule
        {
            Name = name.Trim(),
            Description = description?.Trim(),
            Metric = metric,
            Operator = comparison,
            Threshold = decimal.Round(threshold, 2, MidpointRounding.AwayFromZero),
            WindowSeconds = windowSeconds,
            Severity = severity,
            DeviceId = deviceId,
            DeviceType = deviceType
        };
    }

    public void UpdateDetails(
        string name,
        Metric metric,
        ComparisonOperator comparison,
        decimal threshold,
        int windowSeconds,
        AlertSeverity severity,
        Guid? deviceId,
        DeviceType? deviceType,
        string? description)
    {
        var rebuilt = Create(name, metric, comparison, threshold, windowSeconds, severity, deviceId, deviceType, description);
        Name = rebuilt.Name;
        Description = rebuilt.Description;
        Metric = rebuilt.Metric;
        Operator = rebuilt.Operator;
        Threshold = rebuilt.Threshold;
        WindowSeconds = rebuilt.WindowSeconds;
        Severity = rebuilt.Severity;
        DeviceId = rebuilt.DeviceId;
        DeviceType = rebuilt.DeviceType;
        Touch();
    }

    public void Enable() => IsEnabled = true;

    public void Disable() => IsEnabled = false;

    public bool AppliesTo(Device device) =>
        IsEnabled &&
        ((DeviceId is not null && DeviceId == device.Id) ||
         (DeviceId is null && DeviceType is not null && device.Type == DeviceType));

    public bool IsSatisfiedBy(decimal value) => Operator switch
    {
        ComparisonOperator.GreaterThan => value > Threshold,
        ComparisonOperator.LessThan => value < Threshold,
        _ => false
    };

    public string Describe() =>
        $"{Name}: {Metric} {(Operator == ComparisonOperator.GreaterThan ? ">" : "<")} {Threshold} for {WindowSeconds}s";
}
