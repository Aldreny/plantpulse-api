using PlantPulse.Domain.Entities;

namespace PlantPulse.Application.Devices;

public interface IDeviceRepository
{
    Task<Device?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Device?> GetByApiKeyHashAsync(string keyHash, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Device>> GetAllAsync(bool includeInactive = false, CancellationToken cancellationToken = default);

    Task<bool> NameExistsAsync(string name, Guid? excludingDeviceId = null, CancellationToken cancellationToken = default);

    Task AddAsync(Device device, CancellationToken cancellationToken = default);
}
