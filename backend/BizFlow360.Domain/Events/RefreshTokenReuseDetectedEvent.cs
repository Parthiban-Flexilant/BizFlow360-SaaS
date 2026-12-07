using BizFlow360.Domain.Common;

namespace BizFlow360.Domain.Events;

/// <summary>
/// Raised when reuse of an already-revoked RefreshToken is detected (potential token theft).
/// </summary>
public sealed class RefreshTokenReuseDetectedEvent : DomainEvent
{
    public Guid AttemptedTokenId { get; }
    public string UserId { get; }
    public Guid TokenFamily { get; }
    public string? IpAddress { get; }

    public RefreshTokenReuseDetectedEvent(Guid attemptedTokenId, string userId, Guid tokenFamily, string? ipAddress)
    {
        AttemptedTokenId = attemptedTokenId;
        UserId = userId;
        TokenFamily = tokenFamily;
        IpAddress = ipAddress;
    }
}
