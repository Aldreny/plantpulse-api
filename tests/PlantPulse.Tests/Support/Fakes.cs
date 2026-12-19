using PlantPulse.Application.Alerts;
using PlantPulse.Application.Common.Interfaces;
using PlantPulse.Application.Ingest;

namespace PlantPulse.Tests.Support;

public sealed class FixedClock : IDateTimeProvider
{
    public FixedClock(DateTimeOffset? now = null) => UtcNow = now ?? new DateTimeOffset(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    public DateTimeOffset UtcNow { get; set; }

    public void Advance(TimeSpan by) => UtcNow = UtcNow.Add(by);
}

/// <summary>Records what would have been pushed over SignalR.</summary>
public sealed class RecordingNotifier : ITelemetryNotifier
{
    public List<ReadingDto> Readings { get; } = new();

    public List<AlertDto> Alerts { get; } = new();

    public Task ReadingsReceivedAsync(IReadOnlyList<ReadingDto> readings, CancellationToken cancellationToken = default)
    {
        Readings.AddRange(readings);
        return Task.CompletedTask;
    }

    public Task AlertChangedAsync(AlertDto alert, CancellationToken cancellationToken = default)
    {
        Alerts.Add(alert);
        return Task.CompletedTask;
    }
}

public sealed class FakeApiKeyFactory : IApiKeyFactory
{
    private int _counter;

    public GeneratedApiKey Create()
    {
        var value = $"ppk_test{++_counter:D2}_{Guid.NewGuid():N}";
        return new GeneratedApiKey(value, Hash(value), value[4..12]);
    }

    public string Hash(string plainKey) => $"hash::{plainKey}";
}
