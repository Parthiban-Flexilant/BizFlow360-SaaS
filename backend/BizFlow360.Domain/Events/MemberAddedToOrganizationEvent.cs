using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Domain.Events;

/// <summary>Raised when a user is added as a member of an Organization.</summary>
public sealed class MemberAddedToOrganizationEvent : DomainEvent
{
    public Guid OrganizationId { get; }
    public string UserId { get; }
    public MemberRole Role { get; }

    public MemberAddedToOrganizationEvent(Guid organizationId, string userId, MemberRole role)
    {
        OrganizationId = organizationId;
        UserId = userId;
        Role = role;
    }
}
