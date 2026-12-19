using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PlantPulse.Application.Common.Interfaces;
using PlantPulse.Application.Devices;
using PlantPulse.Application.Alerts;
using PlantPulse.Application.Ingest;
using PlantPulse.Application.Retention;
using PlantPulse.Application.Rules;
using PlantPulse.Infrastructure.Background;
using PlantPulse.Infrastructure.Common;
using PlantPulse.Infrastructure.Persistence;
using PlantPulse.Infrastructure.Persistence.Repositories;
using PlantPulse.Infrastructure.Security;

namespace PlantPulse.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration["Database:Provider"] ?? "SqlServer";

        services.AddDbContext<PlantPulseDbContext>(options =>
        {
            if (provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
            {
                options.UseSqlite(configuration.GetConnectionString("Sqlite") ?? "Data Source=plantpulse.db");
            }
            else
            {
                var connectionString = configuration.GetConnectionString("DefaultConnection")
                    ?? throw new InvalidOperationException(
                        "ConnectionStrings:DefaultConnection is required when Database:Provider is SqlServer. " +
                        "Set it as an environment variable (ConnectionStrings__DefaultConnection).");

                options.UseSqlServer(connectionString, sql =>
                    sql.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(10), errorNumbersToAdd: null));
            }
        });

        services.AddScoped<IDeviceRepository, DeviceRepository>();
        services.AddScoped<IReadingRepository, ReadingRepository>();
        services.AddScoped<IRuleRepository, RuleRepository>();
        services.AddScoped<IAlertRepository, AlertRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserAccountService, IdentityUserAccountService>();
        services.AddScoped<IApiKeyFactory, DeviceApiKeyFactory>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddSingleton(configuration.GetSection(RetentionOptions.SectionName).Get<RetentionOptions>() ?? new RetentionOptions());

        services.AddHostedService<RuleEvaluationWorker>();
        services.AddHostedService<RetentionWorker>();

        if (configuration.GetValue("Simulator:Enabled", false))
        {
            services.AddHostedService<TelemetrySimulator>();
        }

        return services;
    }
}
