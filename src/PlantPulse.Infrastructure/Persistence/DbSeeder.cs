using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PlantPulse.Application.Common.Interfaces;
using PlantPulse.Application.Common.Security;
using PlantPulse.Domain.Entities;
using PlantPulse.Domain.Enums;
using PlantPulse.Infrastructure.Identity;

namespace PlantPulse.Infrastructure.Persistence;

/// <summary>
/// Creates the roles, the operator account and a small plant: four devices with API keys and three
/// threshold rules. Idempotent, so it is safe on every start. Device keys are printed once on the
/// first run in a development environment; in production the seeder stays quiet and keys are
/// rotated through the API.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, ILogger logger, bool revealDeviceKeys)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
            }
        }

        await SeedAdminAsync(services, configuration, logger);
        await SeedPlantAsync(services, logger, revealDeviceKeys);
    }

    private static async Task SeedAdminAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        var email = configuration["Seed:AdminEmail"];
        var password = configuration["Seed:AdminPassword"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogInformation("Admin seed skipped: Seed:AdminEmail and Seed:AdminPassword are not both set.");
            return;
        }

        var userManager = services.GetRequiredService<UserManager<AppUser>>();
        var admin = await userManager.FindByEmailAsync(email);

        if (admin is null)
        {
            admin = new AppUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                FullName = "PlantPulse Admin",
                EmailConfirmed = true
            };

            var created = await userManager.CreateAsync(admin, password);
            if (!created.Succeeded)
            {
                logger.LogWarning(
                    "Admin seed skipped: {Errors}",
                    string.Join(" ", created.Errors.Select(error => error.Description)));
                return;
            }

            logger.LogInformation("Seeded operator account {Email}", email);
        }

        foreach (var role in Roles.All)
        {
            if (!await userManager.IsInRoleAsync(admin, role))
            {
                await userManager.AddToRoleAsync(admin, role);
            }
        }
    }

    private static async Task SeedPlantAsync(IServiceProvider services, ILogger logger, bool revealDeviceKeys)
    {
        var db = services.GetRequiredService<PlantPulseDbContext>();
        var keys = services.GetRequiredService<IApiKeyFactory>();

        if (!await db.Devices.AnyAsync())
        {
            var definitions = new (string Name, string Location, DeviceType Type, string Description)[]
            {
                ("Kiln 1", "Kiln line A", DeviceType.Sensor, "Shell temperature and shell pressure of the primary kiln."),
                ("Compressor A", "Compressor hall", DeviceType.Plc, "Air compressor with a pressure transmitter."),
                ("Cooling Loop 2", "Utilities", DeviceType.Gateway, "Cooling water loop gateway, aggregates two sensors."),
                ("Power Meter 1", "Substation", DeviceType.Meter, "Main incomer power meter.")
            };

            foreach (var definition in definitions)
            {
                var device = Device.Register(definition.Name, definition.Location, definition.Type, definition.Description);
                var key = keys.Create();
                device.AssignApiKey(key.Hash, key.Prefix);
                db.Devices.Add(device);

                if (revealDeviceKeys)
                {
                    logger.LogInformation("Seeded device '{Device}' with API key {ApiKey} (development only)", definition.Name, key.PlainKey);
                }
            }

            await db.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} demo devices.", definitions.Length);
        }

        if (!await db.ThresholdRules.AnyAsync())
        {
            var kiln = await db.Devices.FirstOrDefaultAsync(device => device.Name == "Kiln 1");
            var compressor = await db.Devices.FirstOrDefaultAsync(device => device.Name == "Compressor A");

            if (kiln is not null)
            {
                db.ThresholdRules.Add(ThresholdRule.Create(
                    "Kiln shell overheating",
                    Metric.Temperature,
                    ComparisonOperator.GreaterThan,
                    80m,
                    30,
                    AlertSeverity.Critical,
                    kiln.Id,
                    null,
                    "Shell temperature above 80 C for 30 seconds."));
            }

            if (compressor is not null)
            {
                db.ThresholdRules.Add(ThresholdRule.Create(
                    "Compressor pressure high",
                    Metric.Pressure,
                    ComparisonOperator.GreaterThan,
                    9.5m,
                    120,
                    AlertSeverity.Warning,
                    compressor.Id,
                    null,
                    "Discharge pressure above 9.5 bar for two minutes."));
            }

            db.ThresholdRules.Add(ThresholdRule.Create(
                "Gateway temperature out of range",
                Metric.Temperature,
                ComparisonOperator.GreaterThan,
                75m,
                120,
                AlertSeverity.Warning,
                null,
                DeviceType.Gateway,
                "Any gateway reporting above 75 C for two minutes."));

            await db.SaveChangesAsync();
            logger.LogInformation("Seeded demo threshold rules.");
        }
    }
}
