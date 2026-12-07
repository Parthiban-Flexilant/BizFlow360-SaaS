using BizFlow360.Domain.Common;

namespace BizFlow360.Domain.Events;

/// <summary>Raised when a new Tenant is provisioned.</summary>
public sealed class TenantCreatedEvent : DomainEvent
{
    public Guid TenantId { get; }
    public string Name { get; }
    public string Subdomain { get; }

    public TenantCreatedEvent(Guid tenantId, string name, string subdomain)
    {
        TenantId = tenantId;
        Name = name;
        Subdomain = subdomain;
    }
}
