using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using PlantPulse.Application.Common.Interfaces;
using PlantPulse.Application.Devices;

namespace PlantPulse.Api.Auth;

public static class DeviceKeyDefaults
{
    public const string Scheme = "DeviceKey";
    public const string Policy = "DeviceOnly";
    public const string HeaderName = "X-Device-Key";
    public const string DeviceIdClaim = "device_id";
}

public sealed class DeviceKeyAuthenticationOptions : AuthenticationSchemeOptions
{
}

/// <summary>
/// Authenticates a device by the API key it sends in <c>X-Device-Key</c>. The key is hashed and
/// looked up, so the plain key never has to be stored or compared byte by byte.
/// </summary>
public sealed class DeviceKeyAuthenticationHandler : AuthenticationHandler<DeviceKeyAuthenticationOptions>
{
    private readonly IDeviceRepository _devices;
    private readonly IApiKeyFactory _keys;

    public DeviceKeyAuthenticationHandler(
        IOptionsMonitor<DeviceKeyAuthenticationOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IDeviceRepository devices,
        IApiKeyFactory keys)
        : base(options, logger, encoder)
    {
        _devices = devices;
        _keys = keys;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(DeviceKeyDefaults.HeaderName, out var headerValues))
        {
            return AuthenticateResult.NoResult();
        }

        var presented = headerValues.ToString();
        if (string.IsNullOrWhiteSpace(presented))
        {
            return AuthenticateResult.Fail("The device key header is empty.");
        }

        var device = await _devices.GetByApiKeyHashAsync(_keys.Hash(presented), Context.RequestAborted);
        if (device is null)
        {
            return AuthenticateResult.Fail("Unknown device key.");
        }

        if (!device.IsActive)
        {
            return AuthenticateResult.Fail("This device is deactivated.");
        }

        var claims = new[]
        {
            new Claim(DeviceKeyDefaults.DeviceIdClaim, device.Id.ToString()),
            new Claim(ClaimTypes.Name, device.Name),
            new Claim(ClaimTypes.Role, "Device")
        };

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name));
    }
}
