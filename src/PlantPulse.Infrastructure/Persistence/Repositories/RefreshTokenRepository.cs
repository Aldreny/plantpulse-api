using Microsoft.EntityFrameworkCore;
using PlantPulse.Application.Common.Interfaces;
using PlantPulse.Domain.Entities;

namespace PlantPulse.Infrastructure.Persistence.Repositories;

public sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly PlantPulseDbContext _db;

    public RefreshTokenRepository(PlantPulseDbContext db) => _db = db;

    public async Task AddAsync(RefreshToken token, CancellationToken cancellationToken = default) =>
        await _db.RefreshTokens.AddAsync(token, cancellationToken);

    public Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        _db.RefreshTokens.FirstOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);
}
