using System.Security.Cryptography;
using System.Text;

namespace PlantPulse.Application.Common.Security;

public static class RefreshTokenHasher
{
    public static string Hash(string rawToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            throw new ArgumentException("Token cannot be empty.", nameof(rawToken));
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
    }
}
