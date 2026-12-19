using PlantPulse.Domain.Enums;
using PlantPulse.Domain.Exceptions;

namespace PlantPulse.Domain.Entities;

/// <summary>
/// One measurement from a device. This is the high volume table, so it uses a long identity key
/// instead of a GUID and is written once, never updated.
/// </summary>
public class Reading
{
    /// <summary>How far ahead of the server clock a device may timestamp a reading.</summary>
    public static readonly TimeSpan MaxClockSkew = TimeSpan.FromMinutes(5);

    /// <summary>How old a reading may be and still be accepted.</summary>
    public static readonly TimeSpan MaxAge = TimeSpan.FromDays(30);

    public long Id { get; set; }

    public Guid DeviceId { get; set; }

    /// <summary>Idempotency key chosen by the device. Unique per device.</summary>
    public Guid ClientReadingId { get; set; }

    public DateTimeOffset RecordedAt { get; set; }

    public DateTimeOffset ReceivedAt { get; set; }

    public decimal? Temperature { get; set; }

    public decimal? Pressure { get; set; }

    public bool? Running { get; set; }

    public decimal? ValueFor(Metric metric) => metric switch
    {
        Metric.Temperature => Temperature,
        Metric.Pressure => Pressure,
        _ => null
    };

    public static Reading Create(
        Guid deviceId,
        Guid clientReadingId,
        DateTimeOffset recordedAt,
        DateTimeOffset receivedAt,
        decimal? temperature,
        decimal? pressure,
        bool? running)
    {
        if (clientReadingId == Guid.Empty)
        {
            throw new DomainException("Every reading needs a client reading id so resends can be recognised.");
        }

        if (temperature is null && pressure is null && running is null)
        {
            throw new DomainException("A reading must carry at least one measurement.");
        }

        if (recordedAt > receivedAt + MaxClockSkew)
        {
            throw new DomainException("The reading timestamp is in the future.");
        }

        if (recordedAt < receivedAt - MaxAge)
        {
            throw new DomainException($"The reading is older than {MaxAge.TotalDays:0} days.");
        }

        return new Reading
        {
            DeviceId = deviceId,
            ClientReadingId = clientReadingId,
            RecordedAt = recordedAt,
            ReceivedAt = receivedAt,
            Temperature = Round(temperature),
            Pressure = Round(pressure),
            Running = running
        };
    }

    private static decimal? Round(decimal? value) =>
        value is null ? null : decimal.Round(value.Value, 2, MidpointRounding.AwayFromZero);
}
