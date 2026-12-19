using PlantPulse.Domain.Enums;

namespace PlantPulse.Application.Devices;

public sealed record DeviceDto(
    Guid Id,
    string Name,
    string Location,
    DeviceType Type,
    string? Description,
    bool IsActive,
    string ApiKeyPrefix,
    DateTimeOffset RegisteredAt,
    DateTimeOffset? LastSeenAt);

/// <summary>Returned once, when a key is created or rotated. The plain key is never stored.</summary>
public sealed record DeviceCredentialsDto(DeviceDto Device, string ApiKey);

public sealed record CreateDeviceRequest(string Name, string Location, DeviceType Type, string? Description = null);

public sealed record UpdateDeviceRequest(string Name, string Location, DeviceType Type, string? Description = null);
