using PlantPulse.Domain.Enums;
using PlantPulse.Tests.Support;
using Xunit;

namespace PlantPulse.Tests.Application;

public class RuleEvaluationServiceTests
{
    [Fact]
    public async Task An_alert_opens_when_the_condition_holds_for_the_whole_window()
    {
        using var context = new TestContext();
        var device = await context.AddDeviceAsync();
        await context.AddRuleAsync(device.Id, threshold: 80m, windowSeconds: 60);

        var now = context.Clock.UtcNow;
        for (var seconds = 60; seconds >= 0; seconds -= 10)
        {
            await context.AddReadingAsync(device.Id, now.AddSeconds(-seconds), 82m + (60 - seconds) * 0.01m);
        }

        var result = await context.Evaluation.EvaluateAsync();

        Assert.Equal(1, result.AlertsOpened);
        Assert.Single(context.Db.Alerts);
        Assert.Single(context.Notifier.Alerts);
    }

    [Fact]
    public async Task No_alert_opens_when_the_window_is_not_covered_yet()
    {
        using var context = new TestContext();
        var device = await context.AddDeviceAsync();
        await context.AddRuleAsync(device.Id, threshold: 80m, windowSeconds: 60);

        // Only the last 20 seconds have data, so the condition cannot have held for a minute.
        var now = context.Clock.UtcNow;
        await context.AddReadingAsync(device.Id, now.AddSeconds(-20), 82m);
        await context.AddReadingAsync(device.Id, now.AddSeconds(-10), 82m);
        await context.AddReadingAsync(device.Id, now, 82m);

        var result = await context.Evaluation.EvaluateAsync();

        Assert.Equal(0, result.AlertsOpened);
        Assert.Empty(context.Db.Alerts);
    }

    [Fact]
    public async Task No_alert_opens_when_one_reading_in_the_window_is_below_the_threshold()
    {
        using var context = new TestContext();
        var device = await context.AddDeviceAsync();
        await context.AddRuleAsync(device.Id, threshold: 80m, windowSeconds: 60);

        var now = context.Clock.UtcNow;
        for (var seconds = 60; seconds >= 0; seconds -= 10)
        {
            var temperature = seconds == 30 ? 78m : 82m;
            await context.AddReadingAsync(device.Id, now.AddSeconds(-seconds), temperature);
        }

        var result = await context.Evaluation.EvaluateAsync();

        Assert.Equal(0, result.AlertsOpened);
    }

    [Fact]
    public async Task A_second_pass_does_not_open_a_second_alert_for_the_same_condition()
    {
        using var context = new TestContext();
        var device = await context.AddDeviceAsync();
        await context.AddRuleAsync(device.Id, threshold: 80m, windowSeconds: 60);

        var now = context.Clock.UtcNow;
        for (var seconds = 60; seconds >= 0; seconds -= 10)
        {
            await context.AddReadingAsync(device.Id, now.AddSeconds(-seconds), 82m);
        }

        await context.Evaluation.EvaluateAsync();
        var second = await context.Evaluation.EvaluateAsync();

        Assert.Equal(0, second.AlertsOpened);
        Assert.Single(context.Db.Alerts);
    }

    [Fact]
    public async Task The_alert_resolves_itself_when_the_temperature_drops()
    {
        using var context = new TestContext();
        var device = await context.AddDeviceAsync();
        await context.AddRuleAsync(device.Id, threshold: 80m, windowSeconds: 60);

        var now = context.Clock.UtcNow;
        for (var seconds = 60; seconds >= 0; seconds -= 10)
        {
            await context.AddReadingAsync(device.Id, now.AddSeconds(-seconds), 82m);
        }

        await context.Evaluation.EvaluateAsync();

        context.Clock.Advance(TimeSpan.FromSeconds(30));
        await context.AddReadingAsync(device.Id, context.Clock.UtcNow, 74m);

        var result = await context.Evaluation.EvaluateAsync();

        Assert.Equal(1, result.AlertsResolved);
        var alert = context.Db.Alerts.Single();
        Assert.Equal(AlertStatus.Resolved, alert.Status);
        Assert.Equal("system", alert.ResolvedBy);
    }

    [Fact]
    public async Task A_rule_for_a_device_type_only_evaluates_devices_of_that_type()
    {
        using var context = new TestContext();
        var sensor = await context.AddDeviceAsync("Kiln 1", DeviceType.Sensor);
        var meter = await context.AddDeviceAsync("Meter 1", DeviceType.Meter);
        await context.AddRuleAsync(null, threshold: 80m, windowSeconds: 60, type: DeviceType.Sensor);

        var now = context.Clock.UtcNow;
        foreach (var device in new[] { sensor, meter })
        {
            for (var seconds = 60; seconds >= 0; seconds -= 10)
            {
                await context.AddReadingAsync(device.Id, now.AddSeconds(-seconds), 82m);
            }
        }

        var result = await context.Evaluation.EvaluateAsync();

        Assert.Equal(1, result.AlertsOpened);
        Assert.Equal(sensor.Id, context.Db.Alerts.Single().DeviceId);
    }

    [Fact]
    public async Task A_disabled_rule_is_skipped()
    {
        using var context = new TestContext();
        var device = await context.AddDeviceAsync();
        var rule = await context.AddRuleAsync(device.Id, threshold: 80m, windowSeconds: 60);
        rule.Disable();
        await context.Db.SaveChangesAsync();

        var now = context.Clock.UtcNow;
        for (var seconds = 60; seconds >= 0; seconds -= 10)
        {
            await context.AddReadingAsync(device.Id, now.AddSeconds(-seconds), 82m);
        }

        var result = await context.Evaluation.EvaluateAsync();

        Assert.Equal(0, result.RulesEvaluated);
        Assert.Empty(context.Db.Alerts);
    }
}
