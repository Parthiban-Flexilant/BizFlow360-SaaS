namespace BizFlow360.Domain.Common;

/// <summary>
/// Marker interface for tenant-owned entities.
/// Every tenant-owned entity must implement this with an OrganizationId.
/// Used to enforce database-level multi-tenancy and query isolation.
/// </summary>
public interface IOrganizationScoped
{
    Guid OrganizationId { get; }
}
