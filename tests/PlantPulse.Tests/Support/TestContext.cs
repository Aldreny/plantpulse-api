using Microsoft.Data.Sqlite;
using PlantPulse.Application.Alerts;
using PlantPulse.Application.Dashboard;
using PlantPulse.Application.Devices;
using PlantPulse.Application.Evaluation;
using PlantPulse.Application.Ingest;
using PlantPulse.Application.Retention;
using PlantPulse.Application.Rules;
using PlantPulse.Domain.Entities;
using PlantPulse.Domain.Enums;
using PlantPulse.Infrastructure.Persistence;
using PlantPulse.Infrastructure.Persistence.Repositories;

namespace PlantPulse.Tests.Support;

/// <summary>
/// Wires the real services against an in-memory database and fake infrastructure pieces, so the
/// tests exercise production logic without a database server or a network.
/// </summary>
public sealed class TestContext : IDisposable
{
    public TestContext(RetentionOptions? retentionOptions = null)
    {
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        Db = TestDatabase.Create(Connection);
        Devices = new DeviceRepository(Db);
        Readings = new ReadingRepository(Db);
        Rules = new RuleRepository(Db);
        Alerts = new AlertRepository(Db);
        UnitOfWork = new UnitOfWork(Db);

        DeviceService = new DeviceService(Devices, Keys, UnitOfWork);
        IngestService = new IngestService(Devices, Readings, UnitOfWork, Notifier, Clock);
        RuleService = new RuleService(Rules, Devices, UnitOfWork);
        AlertService = new AlertService(Alerts, Devices, Rules, UnitOfWork, Notifier, Clock);
        Evaluation = new RuleEvaluationService(Rules, Devices, Readings, Alerts, UnitOfWork, Notifier, Clock);
        Retention = new RetentionService(Readings, UnitOfWork, Clock, retentionOptions ?? new RetentionOptions());
        Dashboard = new DashboardService(Devices, Readings, Alerts, AlertService, Clock);
    }

    public SqliteConnection Connection { get; }

    public PlantPulseDbContext Db { get; }

    public FixedClock Clock { get; } = new();

    public RecordingNotifier Notifier { get; } = new();

    public FakeApiKeyFactory Keys { get; } = new();

    public DeviceRepository Devices { get; }

    public ReadingRepository Readings { get; }

    public RuleRepository Rules { get; }

    public AlertRepository Alerts { get; }

    public UnitOfWork UnitOfWork { get; }

    public DeviceService DeviceService { get; }

    public IngestService IngestService { get; }

    public RuleService RuleService { get; }

    public AlertService AlertService { get; }

    public RuleEvaluationService Evaluation { get; }

    public RetentionService Retention { get; }

    public DashboardService Dashboard { get; }

    public async Task<Device> AddDeviceAsync(string name = "Kiln 1", DeviceType type = DeviceType.Sensor)
    {
        var credentials = await DeviceService.CreateAsync(new CreateDeviceRequest(name, "Kiln line A", type));
        return await Db.Devices.FindAsync(credentials.Device.Id) ?? throw new InvalidOperationException("device missing");
    }

    public async Task AddReadingAsync(Guid deviceId, DateTimeOffset recordedAt, decimal? temperature = null, decimal? pressure = null)
    {
        Db.Readings.Add(Reading.Create(deviceId, Guid.NewGuid(), recordedAt, recordedAt, temperature, pressure, true));
        await Db.SaveChangesAsync();
    }

    public async Task<ThresholdRule> AddRuleAsync(Guid? deviceId, decimal threshold = 80m, int windowSeconds = 60, DeviceType? type = null)
    {
        var rule = ThresholdRule.Create(
            "Kiln overheating",
            Metric.Temperature,
            ComparisonOperator.GreaterThan,
            threshold,
            windowSeconds,
            AlertSeverity.Critical,
            deviceId,
            type);

        Db.ThresholdRules.Add(rule);
        await Db.SaveChangesAsync();
        return rule;
    }

    public void Dispose()
    {
        Db.Dispose();
        Connection.Dispose();
    }
}
