using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PlantPulse.Domain.Entities;
using PlantPulse.Infrastructure.Identity;

namespace PlantPulse.Infrastructure.Persistence;

public class PlantPulseDbContext : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>
{
    public PlantPulseDbContext(DbContextOptions<PlantPulseDbContext> options) : base(options)
    {
    }

    public DbSet<Device> Devices => Set<Device>();

    public DbSet<Reading> Readings => Set<Reading>();

    public DbSet<ReadingAggregate> ReadingAggregates => Set<ReadingAggregate>();

    public DbSet<ThresholdRule> ThresholdRules => Set<ThresholdRule>();

    public DbSet<Alert> Alerts => Set<Alert>();

    public DbSet<AlertEvent> AlertEvents => Set<AlertEvent>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PlantPulseDbContext).Assembly);

        // SQLite has no decimal type and cannot sort DateTimeOffset, so the local demo provider
        // stores decimals as doubles and timestamps as UTC ticks. SQL Server keeps exact decimals
        // and native datetimeoffset columns.
        if (Database.ProviderName?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) == true)
        {
            var converters = new Dictionary<Type, ValueConverter>
            {
                [typeof(decimal)] = new ValueConverter<decimal, double>(value => (double)value, value => (decimal)value),
                [typeof(decimal?)] = new ValueConverter<decimal?, double?>(
                    value => value == null ? null : (double)value.Value,
                    value => value == null ? null : (decimal)value.Value),
                [typeof(DateTimeOffset)] = new ValueConverter<DateTimeOffset, long>(
                    value => value.UtcTicks,
                    value => new DateTimeOffset(value, TimeSpan.Zero)),
                [typeof(DateTimeOffset?)] = new ValueConverter<DateTimeOffset?, long?>(
                    value => value == null ? null : value.Value.UtcTicks,
                    value => value == null ? null : new DateTimeOffset(value.Value, TimeSpan.Zero))
            };

            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    if (converters.TryGetValue(property.ClrType, out var converter))
                    {
                        property.SetValueConverter(converter);
                    }
                }
            }
        }
    }
}
