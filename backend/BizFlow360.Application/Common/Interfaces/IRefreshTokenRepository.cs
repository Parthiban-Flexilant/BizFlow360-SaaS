using BizFlow360.Domain.Entities;

namespace BizFlow360.Application.Common.Interfaces;

/// <summary>
/// Repository abstraction for RefreshToken persistence, lookup, and family revocation.
/// Application layer is persistence-ignorant.
/// </summary>
public interface IRefreshTokenRepository : IRepository<RefreshToken>
{
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RefreshToken>> GetActiveByUserIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RefreshToken>> GetByFamilyIdAsync(Guid tokenFamily, CancellationToken cancellationToken = default);
    Task RevokeTokenFamilyAsync(Guid tokenFamily, string reason, string? ipAddress, DateTime utcNow, CancellationToken cancellationToken = default);
}
