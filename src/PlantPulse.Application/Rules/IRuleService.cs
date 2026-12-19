namespace PlantPulse.Application.Rules;

public interface IRuleService
{
    Task<IReadOnlyList<ThresholdRuleDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<ThresholdRuleDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ThresholdRuleDto> CreateAsync(CreateThresholdRuleRequest request, CancellationToken cancellationToken = default);

    Task<ThresholdRuleDto> UpdateAsync(Guid id, UpdateThresholdRuleRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
