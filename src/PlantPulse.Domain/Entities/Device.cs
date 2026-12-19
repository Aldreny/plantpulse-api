using PlantPulse.Domain.Common;
using PlantPulse.Domain.Enums;
using PlantPulse.Domain.Exceptions;

namespace PlantPulse.Domain.Entities;

/// <summary>
/// A physical device in the plant. It authenticates with its own API key, which is only ever
/// stored as a hash, so the plain key exists exactly once: in the response that creates it.
/// </summary>
public class Device : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public DeviceType Type { get; set; }

    public string? Description { get; set; }

    /// <summary>SHA-256 of the API key. The key itself is never stored.</summary>
    public string ApiKeyHash { get; private set; } = string.Empty;

    /// <summary>First characters of the key, shown in the UI so an operator can tell keys apart.</summary>
    public string ApiKeyPrefix { get; private set; } = string.Empty;

    public bool IsActive { get; private set; } = true;

    public DateTimeOffset? LastSeenAt { get; private set; }

    public static Device Register(string name, string location, DeviceType type, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Device name is required.");
        }

        if (string.IsNullOrWhiteSpace(location))
        {
            throw new DomainException("Device location is required.");
        }

        return new Device
        {
            Name = name.Trim(),
            Location = location.Trim(),
            Type = type,
            Description = description?.Trim()
        };
    }

    public void UpdateDetails(string name, string location, DeviceType type, string? description)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(location))
        {
            throw new DomainException("Device name and location are required.");
        }

        Name = name.Trim();
        Location = location.Trim();
        Type = type;
        Description = description?.Trim();
        Touch();
    }

    /// <summary>Replaces the stored key material. The caller keeps the plain key to show once.</summary>
    public void AssignApiKey(string keyHash, string keyPrefix)
    {
        if (string.IsNullOrWhiteSpace(keyHash) || string.IsNullOrWhiteSpace(keyPrefix))
        {
            throw new DomainException("An API key hash and prefix are required.");
        }

        ApiKeyHash = keyHash;
        ApiKeyPrefix = keyPrefix;
        Touch();
    }

    public void RecordContact(DateTimeOffset at) => LastSeenAt = at;

    public void Deactivate() => IsActive = false;

    public void Reactivate() => IsActive = true;
}
