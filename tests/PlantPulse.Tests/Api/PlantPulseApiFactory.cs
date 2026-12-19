using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace PlantPulse.Tests.Api;

/// <summary>
/// Hosts the real API in memory with its own throwaway SQLite file, the seeded operator account and
/// the telemetry simulator switched off so the tests control every reading.
/// </summary>
public sealed class PlantPulseApiFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@plantpulse.dev";
    public const string AdminPassword = "Admin12345";
    public const string JwtKey = "integration-test-signing-key-with-enough-length";

    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"plantpulse-api-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:Provider"] = "Sqlite",
                ["ConnectionStrings:Sqlite"] = $"Data Source={_databasePath}",
                ["Jwt:Key"] = JwtKey,
                ["Simulator:Enabled"] = "false",
                ["Seed:AdminEmail"] = AdminEmail,
                ["Seed:AdminPassword"] = AdminPassword
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        try
        {
            File.Delete(_databasePath);
        }
        catch (IOException)
        {
            // A leftover temp file is not worth failing a test run over.
        }
    }
}
