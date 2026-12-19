using Microsoft.EntityFrameworkCore;
using PlantPulse.Application.Devices;
using PlantPulse.Domain.Entities;

namespace PlantPulse.Infrastructure.Persistence.Repositories;

public sealed class DeviceRepository : IDeviceRepository
{
    private readonly PlantPulseDbContext _db;

    public DeviceRepository(PlantPulseDbContext db) => _db = db;

    public Task<Device?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Devices.FirstOrDefaultAsync(device => device.Id == id, cancellationToken);

    public Task<Device?> GetByApiKeyHashAsync(string keyHash, CancellationToken cancellationToken = default) =>
        _db.Devices.FirstOrDefaultAsync(device => device.ApiKeyHash == keyHash, cancellationToken);

    public async Task<IReadOnlyList<Device>> GetAllAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var query = _db.Devices.AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(device => device.IsActive);
        }

        return await query.OrderBy(device => device.Name).ToListAsync(cancellationToken);
    }

    public Task<bool> NameExistsAsync(string name, Guid? excludingDeviceId = null, CancellationToken cancellationToken = default) =>
        _db.Devices.AnyAsync(
            device => device.Name == name && (excludingDeviceId == null || device.Id != excludingDeviceId),
            cancellationToken);

    public async Task AddAsync(Device device, CancellationToken cancellationToken = default) =>
        await _db.Devices.AddAsync(device, cancellationToken);
}
