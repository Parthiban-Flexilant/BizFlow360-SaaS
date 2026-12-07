using BizFlow360.Domain.Common;

namespace BizFlow360.Domain.Events;

/// <summary>Raised when an Organization tenant account is suspended.</summary>
public sealed class OrganizationSuspendedEvent : DomainEvent
{
    public Guid OrganizationId { get; }
    public string Reason { get; }

    public OrganizationSuspendedEvent(Guid organizationId, string reason)
    {
        OrganizationId = organizationId;
        Reason = reason;
    }
}
