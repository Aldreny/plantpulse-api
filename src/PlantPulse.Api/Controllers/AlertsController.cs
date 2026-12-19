using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlantPulse.Api.Services;
using PlantPulse.Application.Alerts;
using PlantPulse.Application.Common.Models;
using PlantPulse.Domain.Enums;

namespace PlantPulse.Api.Controllers;

/// <summary>Alert history and the acknowledge / resolve actions. Operators and admins.</summary>
[ApiController]
[Route("api/alerts")]
[Authorize]
[Produces("application/json")]
public sealed class AlertsController : ControllerBase
{
    private readonly IAlertService _alerts;

    public AlertsController(IAlertService alerts) => _alerts = alerts;

    /// <summary>Lists alerts, newest first, optionally filtered by status or device.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AlertDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<AlertDto>>> GetPaged(
        [FromQuery] AlertStatus? status = null,
        [FromQuery] Guid? deviceId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default) =>
        Ok(await _alerts.GetPagedAsync(new AlertQuery(status, deviceId, page, pageSize), cancellationToken));

    /// <summary>Returns one alert with its full event history.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(AlertDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AlertDto>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(await _alerts.GetByIdAsync(id, cancellationToken));

    /// <summary>Marks an open alert as acknowledged by the signed-in operator.</summary>
    [HttpPost("{id:guid}/acknowledge")]
    [ProducesResponseType(typeof(AlertDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AlertDto>> Acknowledge(Guid id, [FromBody] AlertDecisionRequest request, CancellationToken cancellationToken) =>
        Ok(await _alerts.AcknowledgeAsync(id, User.Actor(), request, cancellationToken));

    /// <summary>Resolves an alert with a closing note.</summary>
    [HttpPost("{id:guid}/resolve")]
    [ProducesResponseType(typeof(AlertDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AlertDto>> Resolve(Guid id, [FromBody] AlertDecisionRequest request, CancellationToken cancellationToken) =>
        Ok(await _alerts.ResolveAsync(id, User.Actor(), request, cancellationToken));
}
