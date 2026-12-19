using PlantPulse.Application.Retention;
using PlantPulse.Domain.Entities;
using PlantPulse.Tests.Support;
using Xunit;

namespace PlantPulse.Tests.Application;

public class RetentionServiceTests
{
    [Fact]
    public async Task Old_readings_are_rolled_into_hourly_buckets_and_deleted()
    {
        using var context = new TestContext(new RetentionOptions { RawRetentionDays = 7 });
        var device = await context.AddDeviceAsync();
        var oldBucket = context.Clock.UtcNow.AddDays(-10);

        for (var minutes = 0; minutes < 60; minutes += 10)
        {
            await context.AddReadingAsync(device.Id, oldBucket.AddMinutes(minutes), 60m + minutes, 4m);
        }

        var recent = context.Clock.UtcNow.AddMinutes(-5);
        await context.AddReadingAsync(device.Id, recent, 70m, 5m);

        var result = await context.Retention.RunAsync();

        Assert.Equal(6, result.ReadingsDeleted);
        Assert.Equal(1, result.BucketsWritten);

        var aggregate = context.Db.ReadingAggregates.Single();
        Assert.Equal(6, aggregate.SampleCount);
        Assert.Equal(60m, aggregate.MinTemperature);
        Assert.Equal(110m, aggregate.MaxTemperature);

        var remaining = context.Db.Readings.Single();
        Assert.Equal(recent, remaining.RecordedAt);
    }

    [Fact]
    public async Task Running_twice_does_not_write_the_bucket_twice()
    {
        using var context = new TestContext(new RetentionOptions { RawRetentionDays = 7 });
        var device = await context.AddDeviceAsync();
        var oldBucket = context.Clock.UtcNow.AddDays(-10);

        for (var minutes = 0; minutes < 30; minutes += 10)
        {
            await context.AddReadingAsync(device.Id, oldBucket.AddMinutes(minutes), 61m, 4m);
        }

        await context.Retention.RunAsync();
        var second = await context.Retention.RunAsync();

        Assert.Equal(0, second.BucketsWritten);
        Assert.Single(context.Db.ReadingAggregates);
    }

    [Fact]
    public async Task A_bucket_that_is_still_open_is_left_alone()
    {
        using var context = new TestContext(new RetentionOptions { RawRetentionDays = 7 });
        var device = await context.AddDeviceAsync();

        // Twenty past the hour, so the hour bucket that holds the cutoff has not closed yet.
        context.Clock.Advance(TimeSpan.FromMinutes(20));
        var cutoff = context.Clock.UtcNow.AddDays(-7);
        await context.AddReadingAsync(device.Id, cutoff.AddMinutes(-5), 65m, 4m);

        var result = await context.Retention.RunAsync();

        Assert.True(
            result.ReadingsDeleted == 0,
            $"now={context.Clock.UtcNow:O} cutoff={cutoff:O} deleted={result.ReadingsDeleted}");
        Assert.Single(context.Db.Readings);
    }

    [Fact]
    public void Aggregate_build_computes_min_max_and_average()
    {
        var deviceId = Guid.NewGuid();
        var bucket = new DateTimeOffset(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);
        var readings = new List<Reading>
        {
            Reading.Create(deviceId, Guid.NewGuid(), bucket.AddMinutes(1), bucket.AddMinutes(1), 60m, 4m, true),
            Reading.Create(deviceId, Guid.NewGuid(), bucket.AddMinutes(2), bucket.AddMinutes(2), 70m, 6m, false),
            Reading.Create(deviceId, Guid.NewGuid(), bucket.AddMinutes(3), bucket.AddMinutes(3), 80m, 5m, true)
        };

        var aggregate = ReadingAggregate.Build(deviceId, bucket, readings);

        Assert.Equal(3, aggregate.SampleCount);
        Assert.Equal(60m, aggregate.MinTemperature);
        Assert.Equal(80m, aggregate.MaxTemperature);
        Assert.Equal(70m, aggregate.AvgTemperature);
        Assert.Equal(5m, aggregate.AvgPressure);
        Assert.Equal(2, aggregate.RunningSamples);
    }
}
