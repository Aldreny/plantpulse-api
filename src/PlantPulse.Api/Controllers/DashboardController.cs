using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlantPulse.Application.Dashboard;

namespace PlantPulse.Api.Controllers;

/// <summary>
/// Read-only data for the dashboard page. Anonymous on purpose: the dashboard is a wall-board
/// surface. Every write in the system still needs a device key or an operator token, and in a
/// real deployment this controller would sit behind the plant network or a read-only token.
/// </summary>
[ApiController]
[Route("api/dashboard")]
[AllowAnonymous]
[Produces("application/json")]
public sealed class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboard;

    public DashboardController(IDashboardService dashboard) => _dashboard = dashboard;

    /// <summary>Devices with their latest values, the open alert count and the most recent alerts.</summary>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(DashboardSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardSummaryDto>> Summary(CancellationToken cancellationToken) =>
        Ok(await _dashboard.GetSummaryAsync(cancellationToken));

    /// <summary>Time series for one device, downsampled to at most 180 points.</summary>
    [HttpGet("devices/{id:guid}/series")]
    [ProducesResponseType(typeof(IReadOnlyList<SeriesPointDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SeriesPointDto>>> Series(
        Guid id,
        [FromQuery] int minutes = 60,
        CancellationToken cancellationToken = default) =>
        Ok(await _dashboard.GetSeriesAsync(id, minutes, cancellationToken));
}
