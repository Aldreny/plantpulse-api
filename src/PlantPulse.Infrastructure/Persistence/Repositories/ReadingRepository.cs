using Microsoft.EntityFrameworkCore;
using PlantPulse.Application.Ingest;
using PlantPulse.Domain.Entities;

namespace PlantPulse.Infrastructure.Persistence.Repositories;

public sealed class ReadingRepository : IReadingRepository
{
    private readonly PlantPulseDbContext _db;

    public ReadingRepository(PlantPulseDbContext db) => _db = db;

    public async Task<HashSet<Guid>> GetExistingClientIdsAsync(Guid deviceId, IEnumerable<Guid> clientReadingIds, CancellationToken cancellationToken = default)
    {
        var ids = clientReadingIds.Distinct().ToList();

        var found = await _db.Readings
            .AsNoTracking()
            .Where(reading => reading.DeviceId == deviceId && ids.Contains(reading.ClientReadingId))
            .Select(reading => reading.ClientReadingId)
            .ToListAsync(cancellationToken);

        return found.ToHashSet();
    }

    public async Task AddRangeAsync(IReadOnlyList<Reading> readings, CancellationToken cancellationToken = default) =>
        await _db.Readings.AddRangeAsync(readings, cancellationToken);

    public async Task<IReadOnlyList<Reading>> GetWindowAsync(Guid deviceId, DateTimeOffset from, DateTimeOffset to, int limit = 5000, CancellationToken cancellationToken = default) =>
        await _db.Readings
            .AsNoTracking()
            .Where(reading => reading.DeviceId == deviceId && reading.RecordedAt >= from && reading.RecordedAt <= to)
            .OrderBy(reading => reading.RecordedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);

    public Task<Reading?> GetLatestAsync(Guid deviceId, CancellationToken cancellationToken = default) =>
        _db.Readings
            .AsNoTracking()
            .Where(reading => reading.DeviceId == deviceId)
            .OrderByDescending(reading => reading.RecordedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<Reading>> GetBatchOlderThanAsync(DateTimeOffset cutoff, int batchSize, CancellationToken cancellationToken = default) =>
        await _db.Readings
            .Where(reading => reading.RecordedAt < cutoff)
            .OrderBy(reading => reading.Id)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

    public void RemoveRange(IEnumerable<Reading> readings) => _db.Readings.RemoveRange(readings);

    public Task<bool> HasAggregateAsync(Guid deviceId, DateTimeOffset bucketStart, CancellationToken cancellationToken = default) =>
        _db.ReadingAggregates.AnyAsync(
            aggregate => aggregate.DeviceId == deviceId && aggregate.BucketStart == bucketStart,
            cancellationToken);

    public async Task AddAggregateAsync(ReadingAggregate aggregate, CancellationToken cancellationToken = default) =>
        await _db.ReadingAggregates.AddAsync(aggregate, cancellationToken);

    public async Task<IReadOnlyList<ReadingAggregate>> GetAggregatesAsync(Guid deviceId, DateTimeOffset from, CancellationToken cancellationToken = default) =>
        await _db.ReadingAggregates
            .AsNoTracking()
            .Where(aggregate => aggregate.DeviceId == deviceId && aggregate.BucketStart >= from)
            .OrderBy(aggregate => aggregate.BucketStart)
            .ToListAsync(cancellationToken);
}
