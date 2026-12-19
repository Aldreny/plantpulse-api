namespace PlantPulse.Application.Auth;

public sealed class AuthOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "plantpulse-api";

    public string Audience { get; set; } = "plantpulse-clients";

    public string Key { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 30;

    public int RefreshTokenDays { get; set; } = 7;
}
