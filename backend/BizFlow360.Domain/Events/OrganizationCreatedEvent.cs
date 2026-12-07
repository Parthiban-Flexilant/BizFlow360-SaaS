using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Domain.Events;

/// <summary>Raised when a new Organization tenant is provisioned.</summary>
public sealed class OrganizationCreatedEvent : DomainEvent
{
    public Guid OrganizationId { get; }
    public string Name { get; }
    public string Slug { get; }
    public BusinessType BusinessType { get; }

    public OrganizationCreatedEvent(Guid organizationId, string name, string slug, BusinessType businessType)
    {
        OrganizationId = organizationId;
        Name = name;
        Slug = slug;
        BusinessType = businessType;
    }
}
