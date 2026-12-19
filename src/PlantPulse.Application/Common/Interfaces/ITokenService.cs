namespace PlantPulse.Application.Common.Interfaces;

public interface ITokenService
{
    (string Token, DateTimeOffset ExpiresAt) CreateAccessToken(UserAccount user, IEnumerable<string> roles);

    string CreateRefreshToken();
}
