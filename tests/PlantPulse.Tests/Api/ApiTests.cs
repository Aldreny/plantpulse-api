using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using PlantPulse.Application.Auth;
using PlantPulse.Application.Devices;
using PlantPulse.Application.Ingest;
using PlantPulse.Domain.Enums;
using Xunit;

namespace PlantPulse.Tests.Api;

public class ApiTests : IClassFixture<PlantPulseApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly PlantPulseApiFactory _factory;

    public ApiTests(PlantPulseApiFactory factory) => _factory = factory;

    private async Task<HttpClient> AdminClientAsync()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(PlantPulseApiFactory.AdminEmail, PlantPulseApiFactory.AdminPassword), Json);
        response.EnsureSuccessStatusCode();

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(Json)
                   ?? throw new InvalidOperationException("login returned no body");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return client;
    }

    private static async Task<DeviceCredentialsDto> RegisterDeviceAsync(HttpClient admin, string name)
    {
        var response = await admin.PostAsJsonAsync("/api/devices", new CreateDeviceRequest(name, "Kiln line B", DeviceType.Sensor), Json);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<DeviceCredentialsDto>(Json)
               ?? throw new InvalidOperationException("device registration returned no body");
    }

    private HttpClient DeviceClient(DeviceCredentialsDto credentials)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Device-Key", credentials.ApiKey);
        return client;
    }

    [Fact]
    public async Task Health_endpoint_reports_ok()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("ok", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Login_returns_a_token_for_the_seeded_admin()
    {
        using var admin = await AdminClientAsync();

        var me = await admin.GetFromJsonAsync<UserDto>("/api/auth/me", Json);

        Assert.NotNull(me);
        Assert.Equal(PlantPulseApiFactory.AdminEmail, me!.Email);
        Assert.Contains("Admin", me.Roles);
    }

    [Fact]
    public async Task Login_with_a_wrong_password_is_unauthorized()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(PlantPulseApiFactory.AdminEmail, "not-the-password"), Json);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Device_endpoints_require_an_operator_login()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/devices");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Registering_a_device_returns_its_key_once_and_the_key_then_works()
    {
        using var admin = await AdminClientAsync();

        var credentials = await RegisterDeviceAsync(admin, "Press 7");

        Assert.StartsWith("ppk_", credentials.ApiKey);
        Assert.Equal($"ppk_{credentials.Device.ApiKeyPrefix}", credentials.ApiKey[..(4 + credentials.Device.ApiKeyPrefix.Length)]);
        Assert.True(credentials.Device.IsActive);

        using var device = DeviceClient(credentials);
        var reading = new ReadingSubmission(Guid.NewGuid(), DateTimeOffset.UtcNow, 61.5m, 4.2m, true);
        var ingest = await device.PostAsJsonAsync("/api/ingest", reading, Json);

        Assert.Equal(HttpStatusCode.Accepted, ingest.StatusCode);
        var result = await ingest.Content.ReadFromJsonAsync<IngestResultDto>(Json);
        Assert.Equal(1, result!.Accepted);
    }

    [Fact]
    public async Task Ingest_without_a_device_key_is_unauthorized()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/ingest",
            new ReadingSubmission(Guid.NewGuid(), DateTimeOffset.UtcNow, 60m),
            Json);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Resending_a_reading_is_counted_as_a_duplicate()
    {
        using var admin = await AdminClientAsync();
        var credentials = await RegisterDeviceAsync(admin, "Press 8");
        using var device = DeviceClient(credentials);

        var reading = new ReadingSubmission(Guid.NewGuid(), DateTimeOffset.UtcNow, 64m, 4m, true);
        await device.PostAsJsonAsync("/api/ingest", reading, Json);
        var second = await device.PostAsJsonAsync("/api/ingest", reading, Json);

        var result = await second.Content.ReadFromJsonAsync<IngestResultDto>(Json);

        Assert.Equal(0, result!.Accepted);
        Assert.Equal(1, result.Duplicates);
    }

    [Fact]
    public async Task Batch_ingest_accepts_the_readings_and_reports_rejects()
    {
        using var admin = await AdminClientAsync();
        var credentials = await RegisterDeviceAsync(admin, "Press 9");
        using var device = DeviceClient(credentials);

        var now = DateTimeOffset.UtcNow;
        var request = new IngestRequest(new[]
        {
            new ReadingSubmission(Guid.NewGuid(), now.AddMinutes(-2), 70m, 4m, true),
            new ReadingSubmission(Guid.NewGuid(), now.AddMinutes(-1), 71m, 4m, true),
            new ReadingSubmission(Guid.NewGuid(), now.AddDays(-90), 72m, 4m, true)
        });

        var response = await device.PostAsJsonAsync("/api/ingest/batch", request, Json);
        var result = await response.Content.ReadFromJsonAsync<IngestResultDto>(Json);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(2, result!.Accepted);
        Assert.Single(result.Rejected);
    }

    [Fact]
    public async Task An_invalid_reading_returns_the_shared_validation_error_shape()
    {
        using var admin = await AdminClientAsync();
        var credentials = await RegisterDeviceAsync(admin, "Press 10");
        using var device = DeviceClient(credentials);

        var response = await device.PostAsJsonAsync(
            "/api/ingest",
            new ReadingSubmission(Guid.NewGuid(), DateTimeOffset.UtcNow),
            Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(body.RootElement.TryGetProperty("errors", out var errors));
        Assert.Equal(JsonValueKind.Object, errors.ValueKind);
    }

    [Fact]
    public async Task A_device_key_cannot_use_the_admin_endpoints()
    {
        using var admin = await AdminClientAsync();
        var credentials = await RegisterDeviceAsync(admin, "Press 11");
        using var device = DeviceClient(credentials);

        var response = await device.GetAsync("/api/devices");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Dashboard_summary_lists_the_devices_and_their_latest_values()
    {
        using var admin = await AdminClientAsync();
        var credentials = await RegisterDeviceAsync(admin, "Press 12");
        using var device = DeviceClient(credentials);
        await device.PostAsJsonAsync(
            "/api/ingest",
            new ReadingSubmission(Guid.NewGuid(), DateTimeOffset.UtcNow, 77m, 4.4m, true),
            Json);

        var summary = await admin.GetFromJsonAsync<JsonElement>("/api/dashboard/summary", Json);

        Assert.True(summary.GetProperty("deviceCount").GetInt32() >= 1);
        var snapshots = summary.GetProperty("devices").EnumerateArray().ToList();
        Assert.Contains(snapshots, snapshot => snapshot.GetProperty("name").GetString() == "Press 12");
    }

    [Fact]
    public async Task Series_endpoint_returns_the_recent_readings()
    {
        using var admin = await AdminClientAsync();
        var credentials = await RegisterDeviceAsync(admin, "Press 13");
        using var device = DeviceClient(credentials);

        for (var minutes = 3; minutes >= 1; minutes--)
        {
            await device.PostAsJsonAsync(
                "/api/ingest",
                new ReadingSubmission(Guid.NewGuid(), DateTimeOffset.UtcNow.AddMinutes(-minutes), 65m + minutes, 4m, true),
                Json);
        }

        var series = await admin.GetFromJsonAsync<JsonElement>($"/api/dashboard/devices/{credentials.Device.Id}/series?minutes=60", Json);

        Assert.True(series.GetArrayLength() >= 3);
    }

    [Fact]
    public async Task Openapi_document_is_published()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/api/ingest", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task The_dashboard_page_is_served_by_the_api()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("PlantPulse", await response.Content.ReadAsStringAsync());
    }
}
