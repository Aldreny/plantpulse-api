using PlantPulse.Domain.Entities;

namespace PlantPulse.Application.Rules;

public interface IRuleRepository
{
    Task<ThresholdRule?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ThresholdRule>> GetAllAsync(bool includeDisabled = true, CancellationToken cancellationToken = default);

    Task AddAsync(ThresholdRule rule, CancellationToken cancellationToken = default);

    void Remove(ThresholdRule rule);
}
