using BizFlow360.Domain.Common;

namespace BizFlow360.Domain.Events;

/// <summary>Raised when a Tenant account is suspended.</summary>
public sealed class TenantSuspendedEvent : DomainEvent
{
    public Guid TenantId { get; }
    public string Reason { get; }

    public TenantSuspendedEvent(Guid tenantId, string reason)
    {
        TenantId = tenantId;
        Reason = reason;
    }
}
