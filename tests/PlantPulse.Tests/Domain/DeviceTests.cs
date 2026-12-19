using PlantPulse.Domain.Entities;
using PlantPulse.Domain.Enums;
using PlantPulse.Domain.Exceptions;
using Xunit;

namespace PlantPulse.Tests.Domain;

public class DeviceTests
{
    [Fact]
    public void Register_requires_a_name_and_a_location()
    {
        Assert.Throws<DomainException>(() => Device.Register("  ", "Kiln line A", DeviceType.Sensor));
        Assert.Throws<DomainException>(() => Device.Register("Kiln 1", "", DeviceType.Sensor));
    }

    [Fact]
    public void Register_trims_and_starts_active()
    {
        var device = Device.Register("  Kiln 1  ", " Kiln line A ", DeviceType.Sensor);

        Assert.Equal("Kiln 1", device.Name);
        Assert.Equal("Kiln line A", device.Location);
        Assert.True(device.IsActive);
        Assert.Null(device.LastSeenAt);
    }

    [Fact]
    public void AssignApiKey_stores_the_hash_and_the_prefix_only()
    {
        var device = Device.Register("Kiln 1", "Kiln line A", DeviceType.Sensor);

        device.AssignApiKey("abc123hash", "abc12345");

        Assert.Equal("abc123hash", device.ApiKeyHash);
        Assert.Equal("abc12345", device.ApiKeyPrefix);
        Assert.DoesNotContain("ppk_", device.ApiKeyHash);
    }

    [Fact]
    public void AssignApiKey_rejects_empty_material()
    {
        var device = Device.Register("Kiln 1", "Kiln line A", DeviceType.Sensor);

        Assert.Throws<DomainException>(() => device.AssignApiKey(string.Empty, "prefix"));
    }

    [Fact]
    public void Deactivate_and_reactivate_toggle_the_flag()
    {
        var device = Device.Register("Kiln 1", "Kiln line A", DeviceType.Sensor);

        device.Deactivate();
        Assert.False(device.IsActive);

        device.Reactivate();
        Assert.True(device.IsActive);
    }

    [Fact]
    public void RecordContact_stamps_the_last_seen_time()
    {
        var device = Device.Register("Kiln 1", "Kiln line A", DeviceType.Sensor);
        var at = new DateTimeOffset(2026, 3, 1, 9, 30, 0, TimeSpan.Zero);

        device.RecordContact(at);

        Assert.Equal(at, device.LastSeenAt);
    }
}
