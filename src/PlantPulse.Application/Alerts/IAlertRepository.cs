using PlantPulse.Application.Common.Models;
using PlantPulse.Domain.Entities;

namespace PlantPulse.Application.Alerts;

public interface IAlertRepository
{
    Task<Alert?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Alert?> FindOpenAsync(Guid deviceId, Guid ruleId, CancellationToken cancellationToken = default);

    Task<PagedResult<Alert>> GetPagedAsync(AlertQuery query, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Alert>> GetRecentAsync(int limit, CancellationToken cancellationToken = default);

    Task<int> CountOpenAsync(Guid? deviceId = null, CancellationToken cancellationToken = default);

    Task AddAsync(Alert alert, CancellationToken cancellationToken = default);
}
