using Microsoft.EntityFrameworkCore;
using PlantPulse.Application.Alerts;
using PlantPulse.Application.Common.Models;
using PlantPulse.Domain.Entities;
using PlantPulse.Domain.Enums;

namespace PlantPulse.Infrastructure.Persistence.Repositories;

public sealed class AlertRepository : IAlertRepository
{
    private readonly PlantPulseDbContext _db;

    public AlertRepository(PlantPulseDbContext db) => _db = db;

    public Task<Alert?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Alerts.Include(alert => alert.Events).FirstOrDefaultAsync(alert => alert.Id == id, cancellationToken);

    public Task<Alert?> FindOpenAsync(Guid deviceId, Guid ruleId, CancellationToken cancellationToken = default) =>
        _db.Alerts
            .Include(alert => alert.Events)
            .Where(alert => alert.DeviceId == deviceId && alert.RuleId == ruleId && alert.Status != AlertStatus.Resolved)
            .OrderByDescending(alert => alert.OpenedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<PagedResult<Alert>> GetPagedAsync(AlertQuery query, CancellationToken cancellationToken = default)
    {
        var alerts = _db.Alerts.Include(alert => alert.Events).AsNoTracking().AsQueryable();

        if (query.Status.HasValue)
        {
            alerts = alerts.Where(alert => alert.Status == query.Status.Value);
        }

        if (query.DeviceId.HasValue)
        {
            alerts = alerts.Where(alert => alert.DeviceId == query.DeviceId.Value);
        }

        var total = await alerts.CountAsync(cancellationToken);
        var items = await alerts
            .OrderByDescending(alert => alert.OpenedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Alert>(items, query.Page, query.PageSize, total);
    }

    public async Task<IReadOnlyList<Alert>> GetRecentAsync(int limit, CancellationToken cancellationToken = default) =>
        await _db.Alerts
            .AsNoTracking()
            .OrderByDescending(alert => alert.OpenedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);

    public Task<int> CountOpenAsync(Guid? deviceId = null, CancellationToken cancellationToken = default) =>
        _db.Alerts.CountAsync(
            alert => alert.Status != AlertStatus.Resolved && (deviceId == null || alert.DeviceId == deviceId),
            cancellationToken);

    public async Task AddAsync(Alert alert, CancellationToken cancellationToken = default) =>
        await _db.Alerts.AddAsync(alert, cancellationToken);
}
