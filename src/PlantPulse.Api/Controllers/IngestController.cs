using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlantPulse.Api.Auth;
using PlantPulse.Application.Ingest;

namespace PlantPulse.Api.Controllers;

/// <summary>
/// The device facing endpoint. Authenticated by the device API key, not by an operator login.
/// </summary>
[ApiController]
[Route("api/ingest")]
[Authorize(Policy = DeviceKeyDefaults.Policy)]
[Produces("application/json")]
public sealed class IngestController : ControllerBase
{
    private readonly IIngestService _ingest;

    public IngestController(IIngestService ingest) => _ingest = ingest;

    /// <summary>Accepts one reading. Resending the same clientReadingId is harmless.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(IngestResultDto), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IngestResultDto>> IngestOne([FromBody] ReadingSubmission reading, CancellationToken cancellationToken) =>
        Accepted(await _ingest.IngestAsync(DeviceId(), new[] { reading }, cancellationToken));

    /// <summary>Accepts a batch of up to 500 readings, skipping any the device already sent.</summary>
    [HttpPost("batch")]
    [ProducesResponseType(typeof(IngestResultDto), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IngestResultDto>> IngestBatch([FromBody] IngestRequest request, CancellationToken cancellationToken) =>
        Accepted(await _ingest.IngestAsync(DeviceId(), request.Readings, cancellationToken));

    private Guid DeviceId()
    {
        var value = User.FindFirstValue(DeviceKeyDefaults.DeviceIdClaim);
        return Guid.TryParse(value, out var id) ? id : Guid.Empty;
    }
}
