using PlantPulse.Domain.Entities;
using PlantPulse.Domain.Enums;
using PlantPulse.Domain.Exceptions;
using Xunit;

namespace PlantPulse.Tests.Domain;

public class RuleAndAlertTests
{
    private static ThresholdRule Rule(decimal threshold = 80m, int window = 60) =>
        ThresholdRule.Create(
            "Kiln overheating",
            Metric.Temperature,
            ComparisonOperator.GreaterThan,
            threshold,
            window,
            AlertSeverity.Critical,
            deviceType: DeviceType.Sensor);

    [Fact]
    public void Create_rejects_a_window_outside_the_allowed_range()
    {
        Assert.Throws<DomainException>(() => Rule(window: ThresholdRule.MinWindowSeconds - 1));
        Assert.Throws<DomainException>(() => Rule(window: ThresholdRule.MaxWindowSeconds + 1));
    }

    [Fact]
    public void Create_requires_exactly_one_target()
    {
        var deviceId = Guid.NewGuid();

        Assert.Throws<DomainException>(() => ThresholdRule.Create(
            "No target", Metric.Temperature, ComparisonOperator.GreaterThan, 80m, 60, AlertSeverity.Warning));

        Assert.Throws<DomainException>(() => ThresholdRule.Create(
            "Two targets", Metric.Temperature, ComparisonOperator.GreaterThan, 80m, 60, AlertSeverity.Warning, deviceId, DeviceType.Sensor));
    }

    [Fact]
    public void AppliesTo_matches_a_specific_device()
    {
        var device = Device.Register("Kiln 1", "Kiln line A", DeviceType.Sensor);
        var rule = ThresholdRule.Create("Kiln only", Metric.Temperature, ComparisonOperator.GreaterThan, 80m, 60, AlertSeverity.Critical, device.Id);
        var other = Device.Register("Kiln 2", "Kiln line A", DeviceType.Sensor);

        Assert.True(rule.AppliesTo(device));
        Assert.False(rule.AppliesTo(other));
    }

    [Fact]
    public void AppliesTo_matches_every_device_of_a_type()
    {
        var rule = ThresholdRule.Create("Any sensor", Metric.Temperature, ComparisonOperator.GreaterThan, 80m, 60, AlertSeverity.Warning, deviceType: DeviceType.Sensor);

        Assert.True(rule.AppliesTo(Device.Register("Kiln 1", "A", DeviceType.Sensor)));
        Assert.False(rule.AppliesTo(Device.Register("Meter 1", "A", DeviceType.Meter)));
    }

    [Fact]
    public void Disabled_rules_never_apply()
    {
        var device = Device.Register("Kiln 1", "Kiln line A", DeviceType.Sensor);
        var rule = ThresholdRule.Create("Kiln only", Metric.Temperature, ComparisonOperator.GreaterThan, 80m, 60, AlertSeverity.Critical, device.Id);

        rule.Disable();

        Assert.False(rule.AppliesTo(device));
    }

    [Theory]
    [InlineData(81, true)]
    [InlineData(80, false)]
    [InlineData(79, false)]
    public void GreaterThan_is_strict(double value, bool expected)
    {
        Assert.Equal(expected, Rule().IsSatisfiedBy((decimal)value));
    }

    [Fact]
    public void LessThan_is_strict_too()
    {
        var rule = ThresholdRule.Create(
            "Low pressure",
            Metric.Pressure,
            ComparisonOperator.LessThan,
            4m,
            60,
            AlertSeverity.Warning,
            deviceType: DeviceType.Sensor);

        Assert.True(rule.IsSatisfiedBy(3.9m));
        Assert.False(rule.IsSatisfiedBy(4m));
    }

    [Fact]
    public void Alert_lifecycle_records_an_event_per_transition()
    {
        var device = Device.Register("Kiln 1", "Kiln line A", DeviceType.Sensor);
        var rule = Rule();
        var openedAt = new DateTimeOffset(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

        var alert = Alert.Open(rule, device, 84.2m, openedAt);

        Assert.Equal(AlertStatus.Open, alert.Status);
        Assert.Single(alert.Events);
        Assert.Contains("Kiln 1", alert.Message);

        alert.Acknowledge("operator@plant.dev", openedAt.AddMinutes(1), "looking into it");
        Assert.Equal(AlertStatus.Acknowledged, alert.Status);
        Assert.Equal(2, alert.Events.Count);

        alert.Resolve("operator@plant.dev", openedAt.AddMinutes(5), "kiln cooled");
        Assert.Equal(AlertStatus.Resolved, alert.Status);
        Assert.Equal(3, alert.Events.Count);
        Assert.False(alert.IsOpen);
    }

    [Fact]
    public void An_alert_can_only_be_acknowledged_while_open()
    {
        var device = Device.Register("Kiln 1", "Kiln line A", DeviceType.Sensor);
        var alert = Alert.Open(Rule(), device, 84m, DateTimeOffset.UtcNow);
        var now = DateTimeOffset.UtcNow;

        alert.Acknowledge("operator", now);

        Assert.Throws<ConflictException>(() => alert.Acknowledge("operator", now));
    }

    [Fact]
    public void A_resolved_alert_cannot_be_resolved_again()
    {
        var device = Device.Register("Kiln 1", "Kiln line A", DeviceType.Sensor);
        var alert = Alert.Open(Rule(), device, 84m, DateTimeOffset.UtcNow);

        alert.Resolve("operator", DateTimeOffset.UtcNow);

        Assert.Throws<ConflictException>(() => alert.Resolve("operator", DateTimeOffset.UtcNow));
    }
}
