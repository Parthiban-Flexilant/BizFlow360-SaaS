namespace BizFlow360.Application.Common.Interfaces;

/// <summary>
/// Provides the TenantId for the currently executing request.
/// Implemented in Infrastructure via HTTP context / JWT claim extraction.
/// </summary>
public interface ITenantContext
{
    Guid TenantId { get; }
    bool TryGetTenantId(out Guid tenantId);
}
