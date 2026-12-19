using PlantPulse.Application.Common.Interfaces;

namespace PlantPulse.Infrastructure.Persistence.Repositories;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly PlantPulseDbContext _db;

    public UnitOfWork(PlantPulseDbContext db) => _db = db;

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _db.SaveChangesAsync(cancellationToken);
}
