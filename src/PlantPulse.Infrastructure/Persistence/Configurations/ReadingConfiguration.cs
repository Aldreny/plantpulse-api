using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PlantPulse.Domain.Entities;

namespace PlantPulse.Infrastructure.Persistence.Configurations;

public sealed class ReadingConfiguration : IEntityTypeConfiguration<Reading>
{
    public void Configure(EntityTypeBuilder<Reading> builder)
    {
        builder.ToTable("Readings");
        builder.HasKey(reading => reading.Id);
        builder.Property(reading => reading.Id).ValueGeneratedOnAdd();

        builder.Property(reading => reading.Temperature).HasPrecision(6, 2);
        builder.Property(reading => reading.Pressure).HasPrecision(6, 2);

        // The query the API and the rule engine actually run: one device, a time range.
        builder.HasIndex(reading => new { reading.DeviceId, reading.RecordedAt });

        // Idempotency: a device cannot store the same reading twice.
        builder.HasIndex(reading => new { reading.DeviceId, reading.ClientReadingId }).IsUnique();
    }
}

public sealed class ReadingAggregateConfiguration : IEntityTypeConfiguration<ReadingAggregate>
{
    public void Configure(EntityTypeBuilder<ReadingAggregate> builder)
    {
        builder.ToTable("ReadingAggregates");
        builder.HasKey(aggregate => aggregate.Id);
        builder.Property(aggregate => aggregate.Id).ValueGeneratedOnAdd();

        builder.Property(aggregate => aggregate.MinTemperature).HasPrecision(6, 2);
        builder.Property(aggregate => aggregate.MaxTemperature).HasPrecision(6, 2);
        builder.Property(aggregate => aggregate.AvgTemperature).HasPrecision(6, 2);
        builder.Property(aggregate => aggregate.MinPressure).HasPrecision(6, 2);
        builder.Property(aggregate => aggregate.MaxPressure).HasPrecision(6, 2);
        builder.Property(aggregate => aggregate.AvgPressure).HasPrecision(6, 2);

        builder.HasIndex(aggregate => new { aggregate.DeviceId, aggregate.BucketStart }).IsUnique();
    }
}
