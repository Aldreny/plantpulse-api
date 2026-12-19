using PlantPulse.Application.Dashboard;
using PlantPulse.Application.Devices;
using PlantPulse.Application.Ingest;
using PlantPulse.Application.Rules;
using PlantPulse.Domain.Enums;
using PlantPulse.Domain.Exceptions;
using PlantPulse.Tests.Support;
using Xunit;
using Reading = PlantPulse.Domain.Entities.Reading;
using ReadingAggregate = PlantPulse.Domain.Entities.ReadingAggregate;

namespace PlantPulse.Tests.Application;

public class DashboardServiceTests
{
    [Fact]
    public async Task Summary_reports_device_counts_and_open_alerts()
    {
        using var context = new TestContext();
        var kiln = await context.AddDeviceAsync("Kiln 1");
        await context.AddDeviceAsync("Meter 1", DeviceType.Meter);
        await context.AddRuleAsync(kiln.Id, threshold: 80m, windowSeconds: 60);

        var now = context.Clock.UtcNow;
        for (var seconds = 60; seconds >= 0; seconds -= 10)
        {
            await context.AddReadingAsync(kiln.Id, now.AddSeconds(-seconds), 82m);
        }

        kiln.RecordContact(now);
        await context.Db.SaveChangesAsync();

        await context.Evaluation.EvaluateAsync();

        var summary = await context.Dashboard.GetSummaryAsync();

        Assert.Equal(2, summary.DeviceCount);
        Assert.Equal(1, summary.DevicesReporting);
        Assert.Equal(1, summary.OpenAlerts);
        Assert.Equal(1, summary.CriticalAlerts);
        Assert.Single(summary.LatestAlerts);
        Assert.Equal(82m, summary.Devices.Single(device => device.Name == "Kiln 1").Temperature);
    }

    [Fact]
    public async Task Series_returns_the_readings_in_the_window()
    {
        using var context = new TestContext();
        var device = await context.AddDeviceAsync();
        var now = context.Clock.UtcNow;

        await context.AddReadingAsync(device.Id, now.AddMinutes(-5), 70m);
        await context.AddReadingAsync(device.Id, now.AddMinutes(-3), 71m);
        await context.AddReadingAsync(device.Id, now.AddMinutes(-1), 72m);

        var series = await context.Dashboard.GetSeriesAsync(device.Id, 15);

        Assert.Equal(3, series.Count);
        Assert.Equal(72m, series[^1].Temperature);
    }

    [Fact]
    public async Task Series_downsampled_to_the_point_limit()
    {
        using var context = new TestContext();
        var device = await context.AddDeviceAsync();
        var now = context.Clock.UtcNow;

        for (var index = 0; index < 400; index++)
        {
            await context.AddReadingAsync(device.Id, now.AddSeconds(-400 + index), 70m);
        }

        var series = await context.Dashboard.GetSeriesAsync(device.Id, 15);

        Assert.InRange(series.Count, 1, 180);
        Assert.True(series.Count < 400);
    }

    [Fact]
    public async Task Series_rejects_an_out_of_range_window()
    {
        using var context = new TestContext();
        var device = await context.AddDeviceAsync();

        await Assert.ThrowsAsync<DomainException>(() => context.Dashboard.GetSeriesAsync(device.Id, 0));
        await Assert.ThrowsAsync<DomainException>(() => context.Dashboard.GetSeriesAsync(device.Id, 60 * 24 * 30));
    }

    [Fact]
    public async Task Series_falls_back_to_hourly_buckets_when_raw_rows_are_gone()
    {
        using var context = new TestContext();
        var device = await context.AddDeviceAsync();
        var bucket = context.Clock.UtcNow.AddHours(-3);

        context.Db.ReadingAggregates.Add(ReadingAggregate.Build(device.Id, bucket, new List<Reading>
        {
            Reading.Create(device.Id, Guid.NewGuid(), bucket, bucket, 68m, 4m, true)
        }));
        await context.Db.SaveChangesAsync();

        var series = await context.Dashboard.GetSeriesAsync(device.Id, 60 * 6);

        Assert.Single(series);
        Assert.Equal(68m, series[0].Temperature);
    }
}

public class ValidatorTests
{
    [Fact]
    public void Ingest_rejects_a_reading_with_no_measurement()
    {
        var validator = new IngestRequestValidator();

        var result = validator.Validate(new IngestRequest(new[]
        {
            new ReadingSubmission(Guid.NewGuid(), DateTimeOffset.UtcNow)
        }));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Ingest_rejects_a_batch_over_the_limit()
    {
        var validator = new IngestRequestValidator();
        var readings = Enumerable.Range(0, 501)
            .Select(_ => new ReadingSubmission(Guid.NewGuid(), DateTimeOffset.UtcNow, 70m))
            .ToList();

        var result = validator.Validate(new IngestRequest(readings));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Ingest_accepts_a_normal_batch()
    {
        var validator = new IngestRequestValidator();

        var result = validator.Validate(new IngestRequest(new[]
        {
            new ReadingSubmission(Guid.NewGuid(), DateTimeOffset.UtcNow, 70m, 4m, true)
        }));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Rule_validator_requires_exactly_one_target()
    {
        var validator = new CreateThresholdRuleRequestValidator();

        var none = validator.Validate(new CreateThresholdRuleRequest(
            "No target", Metric.Temperature, ComparisonOperator.GreaterThan, 80m, 60, AlertSeverity.Warning));
        var both = validator.Validate(new CreateThresholdRuleRequest(
            "Two targets", Metric.Temperature, ComparisonOperator.GreaterThan, 80m, 60, AlertSeverity.Warning, Guid.NewGuid(), DeviceType.Sensor));

        Assert.False(none.IsValid);
        Assert.False(both.IsValid);
    }

    [Fact]
    public void Rule_validator_rejects_a_too_short_window()
    {
        var validator = new CreateThresholdRuleRequestValidator();

        var result = validator.Validate(new CreateThresholdRuleRequest(
            "Too short", Metric.Temperature, ComparisonOperator.GreaterThan, 80m, 5, AlertSeverity.Warning, Guid.NewGuid()));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Device_validator_requires_a_name_and_location()
    {
        var validator = new CreateDeviceRequestValidator();

        var result = validator.Validate(new CreateDeviceRequest("K", string.Empty, DeviceType.Sensor));

        Assert.False(result.IsValid);
    }
}
