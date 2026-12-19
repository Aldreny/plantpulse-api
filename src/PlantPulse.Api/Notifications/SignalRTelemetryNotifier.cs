using Microsoft.AspNetCore.SignalR;
using PlantPulse.Api.Hubs;
using PlantPulse.Application.Alerts;
using PlantPulse.Application.Common.Interfaces;
using PlantPulse.Application.Ingest;

namespace PlantPulse.Api.Notifications;

public sealed class SignalRTelemetryNotifier : ITelemetryNotifier
{
    private readonly IHubContext<TelemetryHub> _hub;

    public SignalRTelemetryNotifier(IHubContext<TelemetryHub> hub) => _hub = hub;

    public Task ReadingsReceivedAsync(IReadOnlyList<ReadingDto> readings, CancellationToken cancellationToken = default) =>
        _hub.Clients.Group(TelemetryHub.Group).SendAsync("readings", readings, cancellationToken);

    public Task AlertChangedAsync(AlertDto alert, CancellationToken cancellationToken = default) =>
        _hub.Clients.Group(TelemetryHub.Group).SendAsync("alert", alert, cancellationToken);
}
