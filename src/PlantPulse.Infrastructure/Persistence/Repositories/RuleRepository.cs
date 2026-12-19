using Microsoft.EntityFrameworkCore;
using PlantPulse.Application.Rules;
using PlantPulse.Domain.Entities;

namespace PlantPulse.Infrastructure.Persistence.Repositories;

public sealed class RuleRepository : IRuleRepository
{
    private readonly PlantPulseDbContext _db;

    public RuleRepository(PlantPulseDbContext db) => _db = db;

    public Task<ThresholdRule?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.ThresholdRules.FirstOrDefaultAsync(rule => rule.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ThresholdRule>> GetAllAsync(bool includeDisabled = true, CancellationToken cancellationToken = default)
    {
        var query = _db.ThresholdRules.AsQueryable();

        if (!includeDisabled)
        {
            query = query.Where(rule => rule.IsEnabled);
        }

        return await query.OrderBy(rule => rule.Name).ToListAsync(cancellationToken);
    }

    public async Task AddAsync(ThresholdRule rule, CancellationToken cancellationToken = default) =>
        await _db.ThresholdRules.AddAsync(rule, cancellationToken);

    public void Remove(ThresholdRule rule) => _db.ThresholdRules.Remove(rule);
}
