using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using PlantPulse.Application.Auth;
using PlantPulse.Application.Common.Interfaces;

namespace PlantPulse.Infrastructure.Security;

public sealed class TokenService : ITokenService
{
    public const string RoleClaimType = "role";
    public const string SubjectClaimType = "sub";

    private readonly AuthOptions _options;
    private readonly JwtSecurityTokenHandler _handler = new();

    public TokenService(AuthOptions options) => _options = options;

    public (string Token, DateTimeOffset ExpiresAt) CreateAccessToken(UserAccount user, IEnumerable<string> roles)
    {
        if (string.IsNullOrWhiteSpace(_options.Key) || _options.Key.Length < 32)
        {
            throw new InvalidOperationException("Jwt:Key must be at least 32 characters long.");
        }

        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(_options.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(SubjectClaimType, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new("name", user.FullName)
        };

        claims.AddRange(roles.Select(role => new Claim(RoleClaimType, role)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key));
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return (_handler.WriteToken(token), expiresAt);
    }

    public string CreateRefreshToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
}
