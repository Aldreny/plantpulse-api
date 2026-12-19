using PlantPulse.Application.Common.Models;

namespace PlantPulse.Application.Alerts;

public interface IAlertService
{
    Task<PagedResult<AlertDto>> GetPagedAsync(AlertQuery query, CancellationToken cancellationToken = default);

    Task<AlertDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<AlertDto> AcknowledgeAsync(Guid id, string actor, AlertDecisionRequest request, CancellationToken cancellationToken = default);

    Task<AlertDto> ResolveAsync(Guid id, string actor, AlertDecisionRequest request, CancellationToken cancellationToken = default);
}
