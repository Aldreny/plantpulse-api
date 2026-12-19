using System.Security.Cryptography;
using System.Text;
using PlantPulse.Application.Common.Interfaces;

namespace PlantPulse.Infrastructure.Security;

/// <summary>
/// Device keys look like <c>ppk_1a2b3c4d_&lt;43 random characters&gt;</c>. The prefix is stored so an
/// operator can tell two keys apart; the hash is what authentication compares.
/// </summary>
public sealed class DeviceApiKeyFactory : IApiKeyFactory
{
    private const string Scheme = "ppk";

    public GeneratedApiKey Create()
    {
        var secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace("+", "-")
            .Replace("/", "_")
            .TrimEnd('=');

        // The prefix comes from its own random bytes, so the key never repeats part of the secret.
        var prefix = Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
        var plainKey = $"{Scheme}_{prefix}_{secret}";

        return new GeneratedApiKey(plainKey, Hash(plainKey), prefix);
    }

    public string Hash(string plainKey) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(plainKey))).ToLowerInvariant();
}
