namespace PlantPulse.Application.Ingest;

/// <summary>One measurement as a device sends it. ClientReadingId makes a resend harmless.</summary>
public sealed record ReadingSubmission(
    Guid ClientReadingId,
    DateTimeOffset RecordedAt,
    decimal? Temperature = null,
    decimal? Pressure = null,
    bool? Running = null);

public sealed record IngestRequest(IReadOnlyList<ReadingSubmission> Readings);

public sealed record IngestResultDto(int Accepted, int Duplicates, IReadOnlyList<string> Rejected);

public sealed record ReadingDto(
    long Id,
    Guid DeviceId,
    Guid ClientReadingId,
    DateTimeOffset RecordedAt,
    decimal? Temperature,
    decimal? Pressure,
    bool? Running);
