using System.IdentityModel.Tokens.Jwt;
using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using PlantPulse.Api.Auth;
using PlantPulse.Api.Filters;
using PlantPulse.Api.Hubs;
using PlantPulse.Api.Middleware;
using PlantPulse.Api.Notifications;
using PlantPulse.Application;
using PlantPulse.Application.Auth;
using PlantPulse.Application.Common.Interfaces;
using PlantPulse.Application.Common.Security;
using PlantPulse.Infrastructure;
using PlantPulse.Infrastructure.Identity;
using PlantPulse.Infrastructure.Persistence;
using PlantPulse.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);

// Read the JWT claims exactly as they were signed: "sub", "role", "email", "name".
JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();

var authOptions = builder.Configuration.GetSection(AuthOptions.SectionName).Get<AuthOptions>() ?? new AuthOptions();
if (string.IsNullOrWhiteSpace(authOptions.Key) || authOptions.Key.Length < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key is missing or shorter than 32 characters. Set the Jwt__Key environment variable " +
        "(or Jwt:Key in configuration) before starting the API.");
}

builder.Services.AddSingleton(authOptions);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services
    .AddIdentityCore<AppUser>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<PlantPulseDbContext>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = authOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = authOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(authOptions.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "name",
            RoleClaimType = TokenService.RoleClaimType
        };
    })
    .AddScheme<DeviceKeyAuthenticationOptions, DeviceKeyAuthenticationHandler>(DeviceKeyDefaults.Scheme, _ => { });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole(Roles.Admin));

    // Device endpoints only accept the device key scheme, never an operator JWT.
    options.AddPolicy(DeviceKeyDefaults.Policy, policy =>
    {
        policy.AddAuthenticationSchemes(DeviceKeyDefaults.Scheme);
        policy.RequireAuthenticatedUser();
    });
});

builder.Services.AddScoped<ITelemetryNotifier, SignalRTelemetryNotifier>();
builder.Services.AddValidatorsFromAssembly(typeof(LoginRequest).Assembly);

builder.Services
    .AddControllers(options => options.Filters.Add<ValidationFilter>())
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services
    .AddSignalR()
    .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "PlantPulse API",
        Version = "v1",
        Description = "Industrial device telemetry: device registry with hashed API keys, idempotent ingestion, threshold rules evaluated in the background, alerts and a live dashboard."
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
    }

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Operator access token from POST /api/auth/login."
    });

    options.AddSecurityDefinition("DeviceKey", new OpenApiSecurityScheme
    {
        Name = DeviceKeyDefaults.HeaderName,
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Description = "Device API key, shown once when the device is registered or its key is rotated."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = Array.Empty<string>()
    });
});

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

// The dashboard is served by the API itself: wwwroot/index.html at the root path.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "PlantPulse API v1");
    options.DocumentTitle = "PlantPulse API";
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<TelemetryHub>("/hubs/telemetry");
app.MapGet("/health", () => Results.Ok(new { status = "ok", utc = DateTimeOffset.UtcNow }))
    .WithName("Health")
    .WithTags("Health")
    .WithSummary("Liveness probe.")
    .AllowAnonymous();

await InitializeDatabaseAsync(app);

app.Run();

static async Task InitializeDatabaseAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
    var db = scope.ServiceProvider.GetRequiredService<PlantPulseDbContext>();

    if (db.Database.IsRelational())
    {
        if (db.Database.IsSqlite())
        {
            await db.Database.EnsureCreatedAsync();
        }
        else
        {
            await db.Database.MigrateAsync();
        }
    }

    if (app.Configuration.GetValue("Seed:Enabled", true))
    {
        await DbSeeder.SeedAsync(scope.ServiceProvider, app.Configuration, logger, app.Environment.IsDevelopment());
    }
}

/// <summary>Exposed so integration tests can host the real pipeline with WebApplicationFactory.</summary>
public partial class Program
{
}
