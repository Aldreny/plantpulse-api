using PlantPulse.Application.Alerts;
using PlantPulse.Application.Ingest;

namespace PlantPulse.Application.Common.Interfaces;

/// <summary>
/// Pushes live data to connected dashboards. Implemented on top of SignalR in the API project,
/// so the application layer does not depend on the web framework.
/// </summary>
public interface ITelemetryNotifier
{
    Task ReadingsReceivedAsync(IReadOnlyList<ReadingDto> readings, CancellationToken cancellationToken = default);

    Task AlertChangedAsync(AlertDto alert, CancellationToken cancellationToken = default);
}
