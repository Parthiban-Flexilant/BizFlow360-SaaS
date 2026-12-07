namespace BizFlow360.Domain.Common;

/// <summary>
/// Marker interface for multi-tenant entities.
/// EF Core global query filters enforce tenant isolation at the database level.
/// </summary>
public interface ITenantScoped
{
    Guid TenantId { get; }
}
