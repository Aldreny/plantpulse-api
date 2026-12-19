namespace PlantPulse.Application.Evaluation;

public sealed record RuleEvaluationResult(
    int RulesEvaluated,
    int AlertsOpened,
    int AlertsResolved,
    IReadOnlyList<Guid> OpenedAlertIds)
{
    public static RuleEvaluationResult Empty { get; } = new(0, 0, 0, Array.Empty<Guid>());
}

/// <summary>
/// Evaluates threshold rules against recent readings. Called by a background worker, never
/// from the ingestion request, so a slow rule can never slow a device down.
/// </summary>
public interface IRuleEvaluationService
{
    Task<RuleEvaluationResult> EvaluateAsync(CancellationToken cancellationToken = default);
}
