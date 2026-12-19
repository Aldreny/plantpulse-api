using PlantPulse.Application.Alerts;
using PlantPulse.Domain.Enums;
using PlantPulse.Domain.Exceptions;
using PlantPulse.Tests.Support;
using Xunit;

namespace PlantPulse.Tests.Application;

public class AlertServiceTests
{
    private static async Task<Guid> OpenAlertAsync(TestContext context)
    {
        var device = await context.AddDeviceAsync();
        await context.AddRuleAsync(device.Id, threshold: 80m, windowSeconds: 60);

        var now = context.Clock.UtcNow;
        for (var seconds = 60; seconds >= 0; seconds -= 10)
        {
            await context.AddReadingAsync(device.Id, now.AddSeconds(-seconds), 82m);
        }

        await context.Evaluation.EvaluateAsync();
        return context.Db.Alerts.Single().Id;
    }

    [Fact]
    public async Task Acknowledge_records_the_operator_and_the_time()
    {
        using var context = new TestContext();
        var alertId = await OpenAlertAsync(context);

        var alert = await context.AlertService.AcknowledgeAsync(alertId, "operator@plant.dev", new AlertDecisionRequest("on it"));

        Assert.Equal(AlertStatus.Acknowledged, alert.Status);
        Assert.Equal("operator@plant.dev", alert.AcknowledgedBy);
        Assert.Contains(alert.Events, entry => entry.Type == AlertEventType.Acknowledged);
    }

    [Fact]
    public async Task Resolve_closes_the_alert_and_keeps_the_history()
    {
        using var context = new TestContext();
        var alertId = await OpenAlertAsync(context);
        await context.AlertService.AcknowledgeAsync(alertId, "operator@plant.dev", new AlertDecisionRequest("on it"));

        var alert = await context.AlertService.ResolveAsync(alertId, "operator@plant.dev", new AlertDecisionRequest("cooled down"));

        Assert.Equal(AlertStatus.Resolved, alert.Status);
        Assert.Equal(3, alert.Events.Count);
        Assert.Equal("cooled down", alert.Events[^1].Note);
    }

    [Fact]
    public async Task Acknowledging_twice_is_a_conflict()
    {
        using var context = new TestContext();
        var alertId = await OpenAlertAsync(context);
        await context.AlertService.AcknowledgeAsync(alertId, "operator", new AlertDecisionRequest());

        await Assert.ThrowsAsync<ConflictException>(() =>
            context.AlertService.AcknowledgeAsync(alertId, "operator", new AlertDecisionRequest()));
    }

    [Fact]
    public async Task Resolving_an_unknown_alert_is_not_found()
    {
        using var context = new TestContext();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            context.AlertService.ResolveAsync(Guid.NewGuid(), "operator", new AlertDecisionRequest()));
    }

    [Fact]
    public async Task Listing_filters_by_status()
    {
        using var context = new TestContext();
        var alertId = await OpenAlertAsync(context);
        await context.AlertService.ResolveAsync(alertId, "operator", new AlertDecisionRequest());

        var open = await context.AlertService.GetPagedAsync(new AlertQuery(AlertStatus.Open));
        var resolved = await context.AlertService.GetPagedAsync(new AlertQuery(AlertStatus.Resolved));

        Assert.Empty(open.Items);
        Assert.Single(resolved.Items);
    }
}
