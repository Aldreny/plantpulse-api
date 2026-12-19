using Microsoft.Extensions.DependencyInjection;
using PlantPulse.Application.Alerts;
using PlantPulse.Application.Auth;
using PlantPulse.Application.Dashboard;
using PlantPulse.Application.Devices;
using PlantPulse.Application.Evaluation;
using PlantPulse.Application.Ingest;
using PlantPulse.Application.Retention;
using PlantPulse.Application.Rules;

namespace PlantPulse.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IDeviceService, DeviceService>();
        services.AddScoped<IIngestService, IngestService>();
        services.AddScoped<IRuleService, RuleService>();
        services.AddScoped<IAlertService, AlertService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IRuleEvaluationService, RuleEvaluationService>();
        services.AddScoped<IRetentionService, RetentionService>();
        return services;
    }
}
