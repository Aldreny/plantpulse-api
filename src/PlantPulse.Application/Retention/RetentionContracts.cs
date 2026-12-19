namespace PlantPulse.Application.Retention;

public sealed class RetentionOptions
{
    public const string SectionName = "Retention";

    /// <summary>Raw readings older than this are rolled into hourly buckets and then deleted.</summary>
    public int RawRetentionDays { get; set; } = 7;

    /// <summary>How many readings one retention run processes, so a run stays short.</summary>
    public int BatchSize { get; set; } = 20000;
}

public sealed record RetentionResult(int ReadingsAggregated, int ReadingsDeleted, int BucketsWritten);

public interface IRetentionService
{
    Task<RetentionResult> RunAsync(CancellationToken cancellationToken = default);
}
