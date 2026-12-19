using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PlantPulse.Infrastructure.Persistence;

namespace PlantPulse.Tests.Support;

public static class TestDatabase
{
    /// <summary>
    /// A private SQLite database per test. SQLite keeps the tests close to production behaviour
    /// (indexes, unique constraints, ordering) while staying fast and dependency free.
    /// </summary>
    public static PlantPulseDbContext Create(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<PlantPulseDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new PlantPulseDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }
}
