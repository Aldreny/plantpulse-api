using PlantPulse.Application.Common.Interfaces;
using PlantPulse.Application.Ingest;
using PlantPulse.Domain.Entities;

namespace PlantPulse.Application.Retention;

/// <summary>
/// Keeps the readings table bounded: complete hourly buckets older than the retention window are
/// rolled up into <see cref="ReadingAggregate"/> and the raw rows are deleted. Writing the bucket
/// first and deleting second makes a crash in between safe to retry.
/// </summary>
public sealed class RetentionService : IRetentionService
{
    private static readonly TimeSpan BucketSize = TimeSpan.FromHours(1);

    private readonly IReadingRepository _readings;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;
    private readonly RetentionOptions _options;

    public RetentionService(IReadingRepository readings, IUnitOfWork unitOfWork, IDateTimeProvider clock, RetentionOptions options)
    {
        _readings = readings;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _options = options;
    }

    public async Task<RetentionResult> RunAsync(CancellationToken cancellationToken = default)
    {
        var cutoff = _clock.UtcNow.AddDays(-_options.RawRetentionDays);
        var batch = await _readings.GetBatchOlderThanAsync(cutoff, _options.BatchSize, cancellationToken);

        // Only whole buckets are rolled up; a bucket that is still open waits for the next run.
        var complete = batch
            .Where(reading => BucketStart(reading.RecordedAt) + BucketSize <= cutoff)
            .ToList();

        if (complete.Count == 0)
        {
            return new RetentionResult(0, 0, 0);
        }

        var bucketsWritten = 0;

        foreach (var group in complete.GroupBy(reading => (reading.DeviceId, Bucket: BucketStart(reading.RecordedAt))))
        {
            if (await _readings.HasAggregateAsync(group.Key.DeviceId, group.Key.Bucket, cancellationToken))
            {
                continue;
            }

            var aggregate = ReadingAggregate.Build(group.Key.DeviceId, group.Key.Bucket, group.ToList());
            await _readings.AddAggregateAsync(aggregate, cancellationToken);
            bucketsWritten++;
        }

        _readings.RemoveRange(complete);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new RetentionResult(complete.Count, complete.Count, bucketsWritten);
    }

    private static DateTimeOffset BucketStart(DateTimeOffset at) =>
        new(at.UtcDateTime.Year, at.UtcDateTime.Month, at.UtcDateTime.Day, at.UtcDateTime.Hour, 0, 0, TimeSpan.Zero);
}
