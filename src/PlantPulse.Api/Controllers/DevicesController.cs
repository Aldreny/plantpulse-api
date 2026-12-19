using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlantPulse.Application.Devices;
using PlantPulse.Application.Ingest;

namespace PlantPulse.Api.Controllers;

/// <summary>
/// The device registry. Admin only: a device itself never calls these endpoints, it only posts
/// readings with its key.
/// </summary>
[ApiController]
[Route("api/devices")]
[Authorize(Policy = "AdminOnly")]
[Produces("application/json")]
public sealed class DevicesController : ControllerBase
{
    private readonly IDeviceService _devices;
    private readonly IIngestService _ingest;

    public DevicesController(IDeviceService devices, IIngestService ingest)
    {
        _devices = devices;
        _ingest = ingest;
    }

    /// <summary>Lists registered devices, active only unless includeInactive is set.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<DeviceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DeviceDto>>> GetAll([FromQuery] bool includeInactive = false, CancellationToken cancellationToken = default) =>
        Ok(await _devices.GetAllAsync(includeInactive, cancellationToken));

    /// <summary>Returns one device.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(DeviceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DeviceDto>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(await _devices.GetByIdAsync(id, cancellationToken));

    /// <summary>Registers a device and returns its API key. This is the only time the key is shown.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(DeviceCredentialsDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DeviceCredentialsDto>> Create([FromBody] CreateDeviceRequest request, CancellationToken cancellationToken)
    {
        var credentials = await _devices.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = credentials.Device.Id }, credentials);
    }

    /// <summary>Updates the device details. The API key is untouched.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(DeviceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DeviceDto>> Update(Guid id, [FromBody] UpdateDeviceRequest request, CancellationToken cancellationToken) =>
        Ok(await _devices.UpdateAsync(id, request, cancellationToken));

    /// <summary>Issues a new API key and invalidates the old one. The new key is shown once.</summary>
    [HttpPost("{id:guid}/rotate-key")]
    [ProducesResponseType(typeof(DeviceCredentialsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DeviceCredentialsDto>> RotateKey(Guid id, CancellationToken cancellationToken) =>
        Ok(await _devices.RotateKeyAsync(id, cancellationToken));

    /// <summary>Deactivates a device. Its key stops working immediately.</summary>
    [HttpPost("{id:guid}/deactivate")]
    [ProducesResponseType(typeof(DeviceDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DeviceDto>> Deactivate(Guid id, CancellationToken cancellationToken) =>
        Ok(await _devices.SetActiveAsync(id, false, cancellationToken));

    /// <summary>Reactivates a deactivated device.</summary>
    [HttpPost("{id:guid}/activate")]
    [ProducesResponseType(typeof(DeviceDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DeviceDto>> Activate(Guid id, CancellationToken cancellationToken) =>
        Ok(await _devices.SetActiveAsync(id, true, cancellationToken));

    /// <summary>Returns the device's recent readings, oldest first.</summary>
    [HttpGet("{id:guid}/readings")]
    [ProducesResponseType(typeof(IReadOnlyList<ReadingDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ReadingDto>>> GetReadings(
        Guid id,
        [FromQuery] int minutes = 60,
        [FromQuery] int limit = 500,
        CancellationToken cancellationToken = default)
    {
        var to = DateTimeOffset.UtcNow;
        var from = to.AddMinutes(-Math.Clamp(minutes, 1, 60 * 24 * 7));
        return Ok(await _ingest.GetReadingsAsync(id, from, to, Math.Clamp(limit, 1, 5000), cancellationToken));
    }
}
