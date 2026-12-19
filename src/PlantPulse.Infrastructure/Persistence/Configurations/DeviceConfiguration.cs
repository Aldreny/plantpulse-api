using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PlantPulse.Domain.Entities;

namespace PlantPulse.Infrastructure.Persistence.Configurations;

public sealed class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> builder)
    {
        builder.ToTable("Devices");
        builder.HasKey(device => device.Id);

        builder.Property(device => device.Name).IsRequired().HasMaxLength(80);
        builder.Property(device => device.Location).IsRequired().HasMaxLength(120);
        builder.Property(device => device.Description).HasMaxLength(500);
        builder.Property(device => device.ApiKeyHash).IsRequired().HasMaxLength(64);
        builder.Property(device => device.ApiKeyPrefix).IsRequired().HasMaxLength(16);
        builder.Property(device => device.Type).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(device => device.Name).IsUnique();

        // Device authentication is a lookup by hash, so this index sits on the hot path.
        builder.HasIndex(device => device.ApiKeyHash).IsUnique();
    }
}
