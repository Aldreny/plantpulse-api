using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PlantPulse.Application.Evaluation;

namespace PlantPulse.Infrastructure.Background;

/// <summary>
/// Runs the rule engine on a fixed interval, off the request path. A slow rule slows this loop,
/// never a device's upload.
/// </summary>
public sealed class RuleEvaluationWorker : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<RuleEvaluationWorker> _logger;

    public RuleEvaluationWorker(IServiceScopeFactory scopes, ILogger<RuleEvaluationWorker> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var evaluation = scope.ServiceProvider.GetRequiredService<IRuleEvaluationService>();
                var result = await evaluation.EvaluateAsync(stoppingToken);

                if (result.AlertsOpened > 0 || result.AlertsResolved > 0)
                {
                    _logger.LogInformation(
                        "Rule pass: {Evaluated} rule/device pairs, {Opened} opened, {Resolved} resolved",
                        result.RulesEvaluated,
                        result.AlertsOpened,
                        result.AlertsResolved);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "The rule evaluation pass failed; it will run again in {Interval}", Interval);
            }
        }
        while (await SafeWaitAsync(timer, stoppingToken));
    }

    private static async Task<bool> SafeWaitAsync(PeriodicTimer timer, CancellationToken stoppingToken)
    {
        try
        {
            return await timer.WaitForNextTickAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
