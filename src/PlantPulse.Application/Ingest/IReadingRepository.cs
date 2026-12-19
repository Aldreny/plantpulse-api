using PlantPulse.Domain.Entities;

namespace PlantPulse.Application.Ingest;

public interface IReadingRepository
{
    Task<HashSet<Guid>> GetExistingClientIdsAsync(Guid deviceId, IEnumerable<Guid> clientReadingIds, CancellationToken cancellationToken = default);

    Task AddRangeAsync(IReadOnlyList<Reading> readings, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reading>> GetWindowAsync(Guid deviceId, DateTimeOffset from, DateTimeOffset to, int limit = 5000, CancellationToken cancellationToken = default);

    Task<Reading?> GetLatestAsync(Guid deviceId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reading>> GetBatchOlderThanAsync(DateTimeOffset cutoff, int batchSize, CancellationToken cancellationToken = default);

    void RemoveRange(IEnumerable<Reading> readings);

    Task<bool> HasAggregateAsync(Guid deviceId, DateTimeOffset bucketStart, CancellationToken cancellationToken = default);

    Task AddAggregateAsync(ReadingAggregate aggregate, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReadingAggregate>> GetAggregatesAsync(Guid deviceId, DateTimeOffset from, CancellationToken cancellationToken = default);
}
