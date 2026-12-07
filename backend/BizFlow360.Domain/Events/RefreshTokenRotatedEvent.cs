using BizFlow360.Domain.Common;

namespace BizFlow360.Domain.Events;

/// <summary>
/// Raised when a RefreshToken is safely rotated.
/// </summary>
public sealed class RefreshTokenRotatedEvent : DomainEvent
{
    public Guid OldTokenId { get; }
    public Guid NewTokenId { get; }
    public string UserId { get; }
    public Guid TokenFamily { get; }

    public RefreshTokenRotatedEvent(Guid oldTokenId, Guid newTokenId, string userId, Guid tokenFamily)
    {
        OldTokenId = oldTokenId;
        NewTokenId = newTokenId;
        UserId = userId;
        TokenFamily = tokenFamily;
    }
}
