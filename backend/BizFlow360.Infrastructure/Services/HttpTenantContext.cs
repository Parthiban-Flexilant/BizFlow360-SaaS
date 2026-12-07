using BizFlow360.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace BizFlow360.Infrastructure.Services;

/// <summary>
/// Resolves TenantId for legacy ITenantContext strictly from the authenticated 'tenant_id' claim.
/// Keeps TenantId and OrganizationId completely independent without silent substitution.
/// Registered as Scoped — one instance per HTTP request.
/// </summary>
public sealed class HttpTenantContext : ITenantContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpTenantContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid TenantId
    {
        get
        {
            if (TryGetTenantId(out var id)) return id;
            throw new InvalidOperationException("Tenant context is not available for the current request.");
        }
    }

    public bool TryGetTenantId(out Guid tenantId)
    {
        tenantId = Guid.Empty;
        var claim = _httpContextAccessor.HttpContext?.User.FindFirstValue("tenant_id");

        return claim is not null && Guid.TryParse(claim, out tenantId) && tenantId != Guid.Empty;
    }
}
