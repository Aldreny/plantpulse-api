using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PlantPulse.Domain.Entities;

namespace PlantPulse.Infrastructure.Persistence.Configurations;

public sealed class ThresholdRuleConfiguration : IEntityTypeConfiguration<ThresholdRule>
{
    public void Configure(EntityTypeBuilder<ThresholdRule> builder)
    {
        builder.ToTable("ThresholdRules");
        builder.HasKey(rule => rule.Id);

        builder.Property(rule => rule.Name).IsRequired().HasMaxLength(120);
        builder.Property(rule => rule.Description).HasMaxLength(500);
        builder.Property(rule => rule.Threshold).HasPrecision(6, 2);
        builder.Property(rule => rule.Metric).HasConversion<string>().HasMaxLength(20);
        builder.Property(rule => rule.Operator).HasConversion<string>().HasMaxLength(20);
        builder.Property(rule => rule.Severity).HasConversion<string>().HasMaxLength(20);
        builder.Property(rule => rule.DeviceType).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(rule => rule.IsEnabled);
    }
}

public sealed class AlertConfiguration : IEntityTypeConfiguration<Alert>
{
    public void Configure(EntityTypeBuilder<Alert> builder)
    {
        builder.ToTable("Alerts");
        builder.HasKey(alert => alert.Id);

        builder.Property(alert => alert.Message).IsRequired().HasMaxLength(400);
        builder.Property(alert => alert.TriggerValue).HasPrecision(6, 2);
        builder.Property(alert => alert.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(alert => alert.Severity).HasConversion<string>().HasMaxLength(20);
        builder.Property(alert => alert.AcknowledgedBy).HasMaxLength(120);
        builder.Property(alert => alert.ResolvedBy).HasMaxLength(120);

        // The rule engine asks "is there an open alert for this device and rule" on every pass.
        builder.HasIndex(alert => new { alert.DeviceId, alert.RuleId, alert.Status });
        builder.HasIndex(alert => alert.OpenedAt);

        builder.HasMany(alert => alert.Events)
            .WithOne()
            .HasForeignKey(entry => entry.AlertId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class AlertEventConfiguration : IEntityTypeConfiguration<AlertEvent>
{
    public void Configure(EntityTypeBuilder<AlertEvent> builder)
    {
        builder.ToTable("AlertEvents");
        builder.HasKey(entry => entry.Id);

        builder.Property(entry => entry.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(entry => entry.Actor).IsRequired().HasMaxLength(120);
        builder.Property(entry => entry.Note).HasMaxLength(500);

        builder.HasIndex(entry => entry.AlertId);
    }
}
