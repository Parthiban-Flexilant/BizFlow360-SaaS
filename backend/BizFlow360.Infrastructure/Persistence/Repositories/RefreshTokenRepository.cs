using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of IRefreshTokenRepository.
/// </summary>
public sealed class RefreshTokenRepository : Repository<RefreshToken>, IRefreshTokenRepository
{
    public RefreshTokenRepository(ApplicationDbContext context) : base(context) { }

    public async Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(tokenHash)) return null;
        return await DbSet.FirstOrDefaultAsync(r => r.TokenHash == tokenHash, cancellationToken);
    }

    public async Task<IReadOnlyList<RefreshToken>> GetActiveByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId)) return [];
        var utcNow = DateTime.UtcNow;
        return await DbSet
            .Where(r => r.UserId == userId && r.RevokedAtUtc == null && r.ExpiresAtUtc > utcNow)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RefreshToken>> GetByFamilyIdAsync(Guid tokenFamily, CancellationToken cancellationToken = default)
    {
        if (tokenFamily == Guid.Empty) return [];
        return await DbSet
            .Where(r => r.TokenFamily == tokenFamily)
            .OrderBy(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task RevokeTokenFamilyAsync(
        Guid tokenFamily,
        string reason,
        string? ipAddress,
        DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        if (tokenFamily == Guid.Empty) return;

        var tokens = await DbSet
            .Where(r => r.TokenFamily == tokenFamily && r.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var token in tokens)
        {
            if (!token.IsRevoked)
            {
                token.Revoke(reason, ipAddress, utcNow);
            }
        }
    }
}
