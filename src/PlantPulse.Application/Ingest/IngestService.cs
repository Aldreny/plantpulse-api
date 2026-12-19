using PlantPulse.Application.Common.Interfaces;
using PlantPulse.Application.Devices;
using PlantPulse.Domain.Entities;
using PlantPulse.Domain.Exceptions;

namespace PlantPulse.Application.Ingest;

public sealed class IngestService : IIngestService
{
    private readonly IDeviceRepository _devices;
    private readonly IReadingRepository _readings;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITelemetryNotifier _notifier;
    private readonly IDateTimeProvider _clock;

    public IngestService(
        IDeviceRepository devices,
        IReadingRepository readings,
        IUnitOfWork unitOfWork,
        ITelemetryNotifier notifier,
        IDateTimeProvider clock)
    {
        _devices = devices;
        _readings = readings;
        _unitOfWork = unitOfWork;
        _notifier = notifier;
        _clock = clock;
    }

    public async Task<IngestResultDto> IngestAsync(Guid deviceId, IReadOnlyList<ReadingSubmission> submissions, CancellationToken cancellationToken = default)
    {
        if (submissions.Count == 0)
        {
            throw new DomainException("The request contains no readings.");
        }

        var device = await _devices.GetByIdAsync(deviceId, cancellationToken)
                     ?? throw NotFoundException.For("Device", deviceId);

        if (!device.IsActive)
        {
            throw new ForbiddenException("This device is deactivated and cannot send readings.");
        }

        var now = _clock.UtcNow;
        var existing = await _readings.GetExistingClientIdsAsync(
            deviceId,
            submissions.Select(submission => submission.ClientReadingId),
            cancellationToken);

        var accepted = new List<Reading>();
        var rejected = new List<string>();
        var duplicates = 0;

        foreach (var submission in submissions)
        {
            if (existing.Contains(submission.ClientReadingId) ||
                accepted.Any(reading => reading.ClientReadingId == submission.ClientReadingId))
            {
                duplicates++;
                continue;
            }

            try
            {
                accepted.Add(Reading.Create(
                    deviceId,
                    submission.ClientReadingId,
                    submission.RecordedAt,
                    now,
                    submission.Temperature,
                    submission.Pressure,
                    submission.Running));
            }
            catch (DomainException exception)
            {
                rejected.Add($"{submission.ClientReadingId}: {exception.Message}");
            }
        }

        if (accepted.Count == 0)
        {
            return new IngestResultDto(0, duplicates, rejected);
        }

        await _readings.AddRangeAsync(accepted, cancellationToken);
        device.RecordContact(now);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notifier.ReadingsReceivedAsync(accepted.Select(Map).ToList(), cancellationToken);

        return new IngestResultDto(accepted.Count, duplicates, rejected);
    }

    public async Task<IReadOnlyList<ReadingDto>> GetReadingsAsync(Guid deviceId, DateTimeOffset from, DateTimeOffset to, int limit = 500, CancellationToken cancellationToken = default)
    {
        var readings = await _readings.GetWindowAsync(deviceId, from, to, limit, cancellationToken);
        return readings.Select(Map).ToList();
    }

    private static ReadingDto Map(Reading reading) => new(
        reading.Id,
        reading.DeviceId,
        reading.ClientReadingId,
        reading.RecordedAt,
        reading.Temperature,
        reading.Pressure,
        reading.Running);
}
