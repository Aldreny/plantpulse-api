namespace PlantPulse.Application.Devices;

public interface IDeviceService
{
    Task<IReadOnlyList<DeviceDto>> GetAllAsync(bool includeInactive = false, CancellationToken cancellationToken = default);

    Task<DeviceDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<DeviceCredentialsDto> CreateAsync(CreateDeviceRequest request, CancellationToken cancellationToken = default);

    Task<DeviceDto> UpdateAsync(Guid id, UpdateDeviceRequest request, CancellationToken cancellationToken = default);

    Task<DeviceCredentialsDto> RotateKeyAsync(Guid id, CancellationToken cancellationToken = default);

    Task<DeviceDto> SetActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default);
}
