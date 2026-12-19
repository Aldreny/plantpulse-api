using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PlantPulse.Infrastructure.Persistence;

/// <summary>
/// Used only by <c>dotnet ef</c>. Migrations are generated for SQL Server, which is the production
/// provider; the development SQLite database is created from the model, so it needs no migrations.
/// </summary>
public sealed class PlantPulseDbContextFactory : IDesignTimeDbContextFactory<PlantPulseDbContext>
{
    private const string DesignTimeConnectionString =
        "Server=localhost,1433;Database=PlantPulse;User Id=sa;Password=Design_Time_Only1;TrustServerCertificate=True";

    public PlantPulseDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
                               ?? DesignTimeConnectionString;

        var options = new DbContextOptionsBuilder<PlantPulseDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new PlantPulseDbContext(options);
    }
}
