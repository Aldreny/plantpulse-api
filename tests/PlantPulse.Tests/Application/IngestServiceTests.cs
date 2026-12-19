using PlantPulse.Application.Ingest;
using PlantPulse.Domain.Entities;
using PlantPulse.Domain.Exceptions;
using PlantPulse.Tests.Support;
using Xunit;

namespace PlantPulse.Tests.Application;

public class IngestServiceTests
{
    [Fact]
    public async Task Ingest_stores_the_reading_and_touches_the_device()
    {
        using var context = new TestContext();
        var device = await context.AddDeviceAsync();
        var now = context.Clock.UtcNow;

        var result = await context.IngestService.IngestAsync(device.Id, new[]
        {
            new ReadingSubmission(Guid.NewGuid(), now, 82.5m, 3.1m, true)
        });

        Assert.Equal(1, result.Accepted);
        Assert.Equal(0, result.Duplicates);
        Assert.Single(context.Db.Readings);
        Assert.Equal(now, device.LastSeenAt);
        Assert.Single(context.Notifier.Readings);
    }

    [Fact]
    public async Task Resending_the_same_client_reading_id_is_a_duplicate_not_a_second_row()
    {
        using var context = new TestContext();
        var device = await context.AddDeviceAsync();
        var clientId = Guid.NewGuid();
        var now = context.Clock.UtcNow;

        await context.IngestService.IngestAsync(device.Id, new[] { new ReadingSubmission(clientId, now, 82m, null, null) });
        var second = await context.IngestService.IngestAsync(device.Id, new[] { new ReadingSubmission(clientId, now, 82m, null, null) });

        Assert.Equal(0, second.Accepted);
        Assert.Equal(1, second.Duplicates);
        Assert.Single(context.Db.Readings);
    }

    [Fact]
    public async Task A_batch_skips_duplicates_and_keeps_the_new_readings()
    {
        using var context = new TestContext();
        var device = await context.AddDeviceAsync();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var now = context.Clock.UtcNow;

        await context.IngestService.IngestAsync(device.Id, new[] { new ReadingSubmission(first, now, 81m, null, null) });
        var result = await context.IngestService.IngestAsync(device.Id, new[]
        {
            new ReadingSubmission(first, now, 81m, null, null),
            new ReadingSubmission(second, now, 82m, null, null)
        });

        Assert.Equal(1, result.Accepted);
        Assert.Equal(1, result.Duplicates);
        Assert.Equal(2, context.Db.Readings.Count());
    }

    [Fact]
    public async Task An_invalid_reading_is_rejected_without_failing_the_others()
    {
        using var context = new TestContext();
        var device = await context.AddDeviceAsync();
        var now = context.Clock.UtcNow;

        var result = await context.IngestService.IngestAsync(device.Id, new[]
        {
            new ReadingSubmission(Guid.NewGuid(), now, 81m, null, null),
            new ReadingSubmission(Guid.NewGuid(), now - Reading.MaxAge - TimeSpan.FromDays(2), 81m, null, null)
        });

        Assert.Equal(1, result.Accepted);
        Assert.Single(result.Rejected);
        Assert.Single(context.Db.Readings);
    }

    [Fact]
    public async Task A_deactivated_device_cannot_ingest()
    {
        using var context = new TestContext();
        var device = await context.AddDeviceAsync();
        device.Deactivate();
        await context.Db.SaveChangesAsync();

        await Assert.ThrowsAsync<ForbiddenException>(() => context.IngestService.IngestAsync(
            device.Id,
            new[] { new ReadingSubmission(Guid.NewGuid(), context.Clock.UtcNow, 80m, null, null) }));
    }

    [Fact]
    public async Task An_unknown_device_is_not_found()
    {
        using var context = new TestContext();

        await Assert.ThrowsAsync<NotFoundException>(() => context.IngestService.IngestAsync(
            Guid.NewGuid(),
            new[] { new ReadingSubmission(Guid.NewGuid(), context.Clock.UtcNow, 80m, null, null) }));
    }

    [Fact]
    public async Task An_empty_batch_is_rejected()
    {
        using var context = new TestContext();
        var device = await context.AddDeviceAsync();

        await Assert.ThrowsAsync<DomainException>(() => context.IngestService.IngestAsync(device.Id, Array.Empty<ReadingSubmission>()));
    }
}
