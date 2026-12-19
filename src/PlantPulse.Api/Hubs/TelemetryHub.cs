using Microsoft.AspNetCore.SignalR;

namespace PlantPulse.Api.Hubs;

/// <summary>
/// Pushes new readings and alert changes to connected dashboards. Read-only and anonymous so the
/// demo dashboard works without a login; everything that writes still needs a device key or a JWT.
/// </summary>
public sealed class TelemetryHub : Hub
{
    public const string Group = "plant";

    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, Group);
        await base.OnConnectedAsync();
    }
}
