namespace PlantPulse.Domain.Entities;

/// <summary>
/// Hourly rollup of a device's readings. The retention worker builds these from raw readings and
/// then deletes the raw rows, so long term history stays small while the dashboard still has
/// a trend to show.
/// </summary>
public class ReadingAggregate
{
    public long Id { get; set; }

    public Guid DeviceId { get; set; }

    /// <summary>Start of the hour this bucket covers, in UTC.</summary>
    public DateTimeOffset BucketStart { get; set; }

    public int SampleCount { get; set; }

    public decimal? MinTemperature { get; set; }

    public decimal? MaxTemperature { get; set; }

    public decimal? AvgTemperature { get; set; }

    public decimal? MinPressure { get; set; }

    public decimal? MaxPressure { get; set; }

    public decimal? AvgPressure { get; set; }

    public int RunningSamples { get; set; }

    public static ReadingAggregate Build(Guid deviceId, DateTimeOffset bucketStart, IReadOnlyCollection<Reading> readings)
    {
        var temperatures = readings.Where(reading => reading.Temperature.HasValue).Select(reading => reading.Temperature!.Value).ToList();
        var pressures = readings.Where(reading => reading.Pressure.HasValue).Select(reading => reading.Pressure!.Value).ToList();

        return new ReadingAggregate
        {
            DeviceId = deviceId,
            BucketStart = bucketStart,
            SampleCount = readings.Count,
            MinTemperature = temperatures.Count == 0 ? null : temperatures.Min(),
            MaxTemperature = temperatures.Count == 0 ? null : temperatures.Max(),
            AvgTemperature = temperatures.Count == 0 ? null : decimal.Round(temperatures.Average(), 2),
            MinPressure = pressures.Count == 0 ? null : pressures.Min(),
            MaxPressure = pressures.Count == 0 ? null : pressures.Max(),
            AvgPressure = pressures.Count == 0 ? null : decimal.Round(pressures.Average(), 2),
            RunningSamples = readings.Count(reading => reading.Running == true)
        };
    }
}
