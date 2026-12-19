using PlantPulse.Application.Devices;
using PlantPulse.Domain.Enums;
using PlantPulse.Domain.Exceptions;
using PlantPulse.Tests.Support;
using Xunit;

namespace PlantPulse.Tests.Application;

public class DeviceServiceTests
{
    [Fact]
    public async Task Create_returns_the_plain_key_once_and_stores_only_the_hash()
    {
        using var context = new TestContext();

        var credentials = await context.DeviceService.CreateAsync(new CreateDeviceRequest("Kiln 1", "Kiln line A", DeviceType.Sensor));
        var stored = await context.Db.Devices.FindAsync(credentials.Device.Id);

        Assert.StartsWith("ppk_test", credentials.ApiKey);
        Assert.NotNull(stored);
        Assert.NotEqual(credentials.ApiKey, stored!.ApiKeyHash);
        Assert.Equal(context.Keys.Hash(credentials.ApiKey), stored.ApiKeyHash);
    }

    [Fact]
    public async Task Create_rejects_a_duplicate_name()
    {
        using var context = new TestContext();
        await context.DeviceService.CreateAsync(new CreateDeviceRequest("Kiln 1", "Kiln line A", DeviceType.Sensor));

        await Assert.ThrowsAsync<ConflictException>(() =>
            context.DeviceService.CreateAsync(new CreateDeviceRequest("Kiln 1", "Kiln line B", DeviceType.Plc)));
    }

    [Fact]
    public async Task RotateKey_changes_the_hash_and_returns_a_new_key()
    {
        using var context = new TestContext();
        var credentials = await context.DeviceService.CreateAsync(new CreateDeviceRequest("Kiln 1", "Kiln line A", DeviceType.Sensor));

        var rotated = await context.DeviceService.RotateKeyAsync(credentials.Device.Id);
        var stored = await context.Db.Devices.FindAsync(credentials.Device.Id);

        Assert.NotEqual(credentials.ApiKey, rotated.ApiKey);
        Assert.Equal(context.Keys.Hash(rotated.ApiKey), stored!.ApiKeyHash);
    }

    [Fact]
    public async Task Deactivate_marks_the_device_inactive_and_hides_it_from_the_default_list()
    {
        using var context = new TestContext();
        var device = await context.AddDeviceAsync();

        await context.DeviceService.SetActiveAsync(device.Id, false, default);

        Assert.Empty(await context.DeviceService.GetAllAsync(false, default));
        Assert.Single(await context.DeviceService.GetAllAsync(true, default));
    }

    [Fact]
    public async Task Update_rejects_an_unknown_device()
    {
        using var context = new TestContext();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            context.DeviceService.UpdateAsync(Guid.NewGuid(), new UpdateDeviceRequest("X", "Y", DeviceType.Sensor), default));
    }
}
