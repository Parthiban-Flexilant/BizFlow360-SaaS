using BizFlow360.Domain.Common;

namespace BizFlow360.Domain.Events;

/// <summary>
/// Raised when a new RefreshToken is issued.
/// </summary>
public sealed class RefreshTokenCreatedEvent : DomainEvent
{
    public Guid RefreshTokenId { get; }
    public string UserId { get; }
    public Guid TokenFamily { get; }
    public DateTime ExpiresAtUtc { get; }

    public RefreshTokenCreatedEvent(Guid refreshTokenId, string userId, Guid tokenFamily, DateTime expiresAtUtc)
    {
        RefreshTokenId = refreshTokenId;
        UserId = userId;
        TokenFamily = tokenFamily;
        ExpiresAtUtc = expiresAtUtc;
    }
}
