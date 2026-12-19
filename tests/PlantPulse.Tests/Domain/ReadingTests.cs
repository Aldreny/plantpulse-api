using PlantPulse.Domain.Entities;
using PlantPulse.Domain.Enums;
using PlantPulse.Domain.Exceptions;
using Xunit;

namespace PlantPulse.Tests.Domain;

public class ReadingTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_accepts_a_reading_with_one_measurement()
    {
        var reading = Reading.Create(Guid.NewGuid(), Guid.NewGuid(), Now.AddSeconds(-5), Now, 82.456m, null, null);

        Assert.Equal(82.46m, reading.Temperature);
        Assert.Null(reading.Pressure);
    }

    [Fact]
    public void Create_requires_a_client_reading_id()
    {
        Assert.Throws<DomainException>(() => Reading.Create(Guid.NewGuid(), Guid.Empty, Now, Now, 80m, null, null));
    }

    [Fact]
    public void Create_requires_at_least_one_measurement()
    {
        Assert.Throws<DomainException>(() => Reading.Create(Guid.NewGuid(), Guid.NewGuid(), Now, Now, null, null, null));
    }

    [Fact]
    public void Create_rejects_a_timestamp_far_in_the_future()
    {
        var recordedAt = Now + Reading.MaxClockSkew + TimeSpan.FromMinutes(1);

        Assert.Throws<DomainException>(() => Reading.Create(Guid.NewGuid(), Guid.NewGuid(), recordedAt, Now, 80m, null, null));
    }

    [Fact]
    public void Create_rejects_a_reading_older_than_the_maximum_age()
    {
        var recordedAt = Now - Reading.MaxAge - TimeSpan.FromDays(1);

        Assert.Throws<DomainException>(() => Reading.Create(Guid.NewGuid(), Guid.NewGuid(), recordedAt, Now, 80m, null, null));
    }

    [Fact]
    public void Create_tolerates_a_small_clock_skew()
    {
        var recordedAt = Now + TimeSpan.FromMinutes(2);

        var reading = Reading.Create(Guid.NewGuid(), Guid.NewGuid(), recordedAt, Now, 80m, null, null);

        Assert.Equal(recordedAt, reading.RecordedAt);
    }

    [Theory]
    [InlineData(Metric.Temperature, 81.5)]
    [InlineData(Metric.Pressure, 7.25)]
    public void ValueFor_returns_the_requested_metric(Metric metric, double expected)
    {
        var reading = Reading.Create(Guid.NewGuid(), Guid.NewGuid(), Now, Now, 81.5m, 7.25m, true);

        Assert.Equal((decimal)expected, reading.ValueFor(metric));
    }
}
