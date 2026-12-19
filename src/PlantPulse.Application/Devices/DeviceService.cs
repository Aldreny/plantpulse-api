using PlantPulse.Application.Common.Interfaces;
using PlantPulse.Domain.Entities;
using PlantPulse.Domain.Exceptions;

namespace PlantPulse.Application.Devices;

public sealed class DeviceService : IDeviceService
{
    private readonly IDeviceRepository _devices;
    private readonly IApiKeyFactory _keys;
    private readonly IUnitOfWork _unitOfWork;

    public DeviceService(IDeviceRepository devices, IApiKeyFactory keys, IUnitOfWork unitOfWork)
    {
        _devices = devices;
        _keys = keys;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<DeviceDto>> GetAllAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var devices = await _devices.GetAllAsync(includeInactive, cancellationToken);
        return devices.Select(Map).ToList();
    }

    public async Task<DeviceDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var device = await _devices.GetByIdAsync(id, cancellationToken)
                     ?? throw NotFoundException.For("Device", id);
        return Map(device);
    }

    public async Task<DeviceCredentialsDto> CreateAsync(CreateDeviceRequest request, CancellationToken cancellationToken = default)
    {
        if (await _devices.NameExistsAsync(request.Name.Trim(), null, cancellationToken))
        {
            throw new ConflictException($"A device named '{request.Name.Trim()}' already exists.");
        }

        var device = Device.Register(request.Name, request.Location, request.Type, request.Description);
        var key = _keys.Create();
        device.AssignApiKey(key.Hash, key.Prefix);

        await _devices.AddAsync(device, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new DeviceCredentialsDto(Map(device), key.PlainKey);
    }

    public async Task<DeviceDto> UpdateAsync(Guid id, UpdateDeviceRequest request, CancellationToken cancellationToken = default)
    {
        var device = await _devices.GetByIdAsync(id, cancellationToken)
                     ?? throw NotFoundException.For("Device", id);

        if (await _devices.NameExistsAsync(request.Name.Trim(), id, cancellationToken))
        {
            throw new ConflictException($"A device named '{request.Name.Trim()}' already exists.");
        }

        device.UpdateDetails(request.Name, request.Location, request.Type, request.Description);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(device);
    }

    public async Task<DeviceCredentialsDto> RotateKeyAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var device = await _devices.GetByIdAsync(id, cancellationToken)
                     ?? throw NotFoundException.For("Device", id);

        var key = _keys.Create();
        device.AssignApiKey(key.Hash, key.Prefix);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new DeviceCredentialsDto(Map(device), key.PlainKey);
    }

    public async Task<DeviceDto> SetActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default)
    {
        var device = await _devices.GetByIdAsync(id, cancellationToken)
                     ?? throw NotFoundException.For("Device", id);

        if (active)
        {
            device.Reactivate();
        }
        else
        {
            device.Deactivate();
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(device);
    }

    private static DeviceDto Map(Device device) => new(
        device.Id,
        device.Name,
        device.Location,
        device.Type,
        device.Description,
        device.IsActive,
        device.ApiKeyPrefix,
        device.CreatedAt,
        device.LastSeenAt);
}
