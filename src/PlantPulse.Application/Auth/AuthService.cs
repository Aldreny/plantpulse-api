using PlantPulse.Application.Common.Interfaces;
using PlantPulse.Application.Common.Security;
using PlantPulse.Domain.Entities;
using PlantPulse.Domain.Exceptions;

namespace PlantPulse.Application.Auth;

public sealed class AuthService : IAuthService
{
    private readonly IUserAccountService _accounts;
    private readonly ITokenService _tokens;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;
    private readonly TimeSpan _refreshLifetime;

    public AuthService(
        IUserAccountService accounts,
        ITokenService tokens,
        IRefreshTokenRepository refreshTokens,
        IUnitOfWork unitOfWork,
        IDateTimeProvider clock,
        AuthOptions options)
    {
        _accounts = accounts;
        _tokens = tokens;
        _refreshTokens = refreshTokens;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _refreshLifetime = TimeSpan.FromDays(options.RefreshTokenDays);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var account = await _accounts.ValidateCredentialsAsync(request.Email, request.Password, cancellationToken);
        if (account is null)
        {
            // Same message for an unknown email and a wrong password: no account enumeration.
            throw new UnauthorizedException("Invalid email or password.");
        }

        var roles = await _accounts.GetRolesAsync(account.Id, cancellationToken);
        var (accessToken, accessExpiresAt) = _tokens.CreateAccessToken(account, roles);
        var refreshToken = _tokens.CreateRefreshToken();
        var now = _clock.UtcNow;

        await _refreshTokens.AddAsync(new RefreshToken
        {
            UserId = account.Id,
            TokenHash = RefreshTokenHasher.Hash(refreshToken),
            ExpiresAt = now.Add(_refreshLifetime)
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new AuthResponse(accessToken, refreshToken, "Bearer", accessExpiresAt, now.Add(_refreshLifetime),
            new UserDto(account.Id, account.Email, account.FullName, roles));
    }

    public async Task<AuthResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var hash = RefreshTokenHasher.Hash(request.RefreshToken);
        var stored = await _refreshTokens.GetByHashAsync(hash, cancellationToken);

        if (stored is null || !stored.IsActive(now))
        {
            throw new UnauthorizedException("Refresh token is invalid or has expired.");
        }

        var account = await _accounts.FindByIdAsync(stored.UserId, cancellationToken)
                      ?? throw new UnauthorizedException("Refresh token is invalid or has expired.");

        var roles = await _accounts.GetRolesAsync(account.Id, cancellationToken);
        var (accessToken, accessExpiresAt) = _tokens.CreateAccessToken(account, roles);
        var newRefreshToken = _tokens.CreateRefreshToken();
        var newHash = RefreshTokenHasher.Hash(newRefreshToken);

        stored.Revoke(now, newHash);
        await _refreshTokens.AddAsync(new RefreshToken
        {
            UserId = account.Id,
            TokenHash = newHash,
            ExpiresAt = now.Add(_refreshLifetime)
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new AuthResponse(accessToken, newRefreshToken, "Bearer", accessExpiresAt, now.Add(_refreshLifetime),
            new UserDto(account.Id, account.Email, account.FullName, roles));
    }

    public async Task RevokeAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        var hash = RefreshTokenHasher.Hash(request.RefreshToken);
        var stored = await _refreshTokens.GetByHashAsync(hash, cancellationToken);
        if (stored is null || stored.RevokedAt is not null)
        {
            return;
        }

        stored.Revoke(_clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<UserDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var account = await _accounts.FindByIdAsync(userId, cancellationToken)
                      ?? throw NotFoundException.For("User", userId);
        var roles = await _accounts.GetRolesAsync(userId, cancellationToken);
        return new UserDto(account.Id, account.Email, account.FullName, roles);
    }
}
