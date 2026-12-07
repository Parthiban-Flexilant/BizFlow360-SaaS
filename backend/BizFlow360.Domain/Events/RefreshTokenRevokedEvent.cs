using BizFlow360.Domain.Common;

namespace BizFlow360.Domain.Events;

/// <summary>
/// Raised when a RefreshToken is explicitly revoked.
/// </summary>
public sealed class RefreshTokenRevokedEvent : DomainEvent
{
    public Guid RefreshTokenId { get; }
    public string UserId { get; }
    public Guid TokenFamily { get; }
    public string? Reason { get; }

    public RefreshTokenRevokedEvent(Guid refreshTokenId, string userId, Guid tokenFamily, string? reason)
    {
        RefreshTokenId = refreshTokenId;
        UserId = userId;
        TokenFamily = tokenFamily;
        Reason = reason;
    }
}
