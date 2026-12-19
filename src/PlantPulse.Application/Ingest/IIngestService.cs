namespace PlantPulse.Application.Ingest;

public interface IIngestService
{
    Task<IngestResultDto> IngestAsync(Guid deviceId, IReadOnlyList<ReadingSubmission> submissions, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReadingDto>> GetReadingsAsync(Guid deviceId, DateTimeOffset from, DateTimeOffset to, int limit = 500, CancellationToken cancellationToken = default);
}
