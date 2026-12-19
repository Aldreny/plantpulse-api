using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PlantPulse.Application.Common.Interfaces;
using PlantPulse.Application.Devices;
using PlantPulse.Application.Ingest;
using PlantPulse.Domain.Enums;

namespace PlantPulse.Infrastructure.Background;

/// <summary>
/// Development only. Plays the part of the plant: every few seconds each device reports a
/// plausible reading, with one kiln running hot so the rules engine has something to find.
/// Enabled with <c>Simulator:Enabled</c>; off by default in production.
/// </summary>
public sealed class TelemetrySimulator : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(3);

    private readonly IServiceScopeFactory _scopes;
    private readonly IDateTimeProvider _clock;
    private readonly ILogger<TelemetrySimulator> _logger;
    private readonly Dictionary<Guid, DeviceState> _state = new();
    private readonly Random _random = new(20260101);

    public TelemetrySimulator(IServiceScopeFactory scopes, IDateTimeProvider clock, ILogger<TelemetrySimulator> logger)
    {
        _scopes = scopes;
        _clock = clock;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                await TickAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "The telemetry simulator tick failed");
            }
        }
        while (await SafeWaitAsync(timer, stoppingToken));
    }

    private async Task TickAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopes.CreateScope();
        var devices = await scope.ServiceProvider.GetRequiredService<IDeviceRepository>().GetAllAsync(false, cancellationToken);
        var ingest = scope.ServiceProvider.GetRequiredService<IIngestService>();
        var now = _clock.UtcNow;

        foreach (var device in devices)
        {
            if (!_state.TryGetValue(device.Id, out var state))
            {
                state = DeviceState.For(device.Type, device.Name, _random);
                _state[device.Id] = state;
            }

            state.Advance(_random);

            var submission = new ReadingSubmission(
                Guid.NewGuid(),
                now,
                decimal.Round((decimal)state.Temperature, 2),
                decimal.Round((decimal)state.Pressure, 2),
                state.Running);

            await ingest.IngestAsync(device.Id, new[] { submission }, cancellationToken);
        }
    }

    private static async Task<bool> SafeWaitAsync(PeriodicTimer timer, CancellationToken stoppingToken)
    {
        try
        {
            return await timer.WaitForNextTickAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    private sealed class DeviceState
    {
        private readonly double _centre;
        private readonly double _volatility;
        private double _temperature;

        private DeviceState(double centre, double volatility, double pressure)
        {
            _centre = centre;
            _volatility = volatility;
            _temperature = centre;
            Pressure = pressure;
            Running = true;
        }

        public double Temperature => _temperature;

        public double Pressure { get; private set; }

        public bool Running { get; private set; }

        public static DeviceState For(DeviceType type, string name, Random random)
        {
            // The kiln runs hot on purpose, so the temperature rule has something to catch.
            if (name.Contains("Kiln", StringComparison.OrdinalIgnoreCase))
            {
                return new DeviceState(84, 0.6, 3.4);
            }

            return type switch
            {
                DeviceType.Plc => new DeviceState(58, 0.9, 8.2),
                DeviceType.Gateway => new DeviceState(46, 0.7, 5.1),
                DeviceType.Meter => new DeviceState(38, 0.4, 4.2),
                _ => new DeviceState(52, 0.8, 6.0)
            };
        }

        public void Advance(Random random)
        {
            // Mean reversion plus noise: readings wander but stay believable.
            _temperature += (_centre - _temperature) * 0.15 + (random.NextDouble() - 0.5) * _volatility;
            Pressure = Math.Max(0.2, Pressure + (random.NextDouble() - 0.5) * 0.15);
            Running = random.NextDouble() > 0.02;
        }
    }
}
