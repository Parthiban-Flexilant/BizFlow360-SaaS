using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace BizFlow360.Infrastructure.Services;

/// <summary>
/// Thread-safe service for resolving and scoping the current OrganizationId.
/// 
/// Security architecture:
/// 1. Server-side claim resolution: In web requests, OrganizationId is extracted strictly from the authenticated 'organization_id' claim.
/// 2. Absolute JWT precedence: An authenticated HTTP request cannot have its organization claim overridden by ambient state.
/// 3. Zero-trust frontend inputs: Client headers (e.g. X-Organization-Id), query strings, or request body IDs
///    are completely ignored for tenant identity resolution.
/// 4. Strict separation from TenantId: Legacy claims (tenant_id) and ClaimTypes.GroupSid are never used as fallbacks.
/// 5. Safe Request-Bound Ambient Scoping: During HTTP requests (e.g. OnboardOrganization), ambient scope is bound
///    to the active HttpContext.Items and cannot leak across requests.
/// 6. Safe Background Worker Scoping: Outside HTTP contexts, background workers and scheduled tasks establish an
///    explicit, isolated context via AsyncLocal which cleanly restores prior context upon disposal.
/// 7. Platform-level admin access: Authorized platform administrators can bypass single-tenant scoping through
///    explicit role claims or via SetPlatformAdminScope().
/// </summary>
public sealed class CurrentOrganizationService : ICurrentOrganizationService
{
    private const string AmbientOrgKey = "__BizFlow360_AmbientOrganizationId";
    private const string AmbientAdminKey = "__BizFlow360_AmbientIsPlatformAdmin";

    private static readonly AsyncLocal<Guid?> _ambientOrganizationId = new();
    private static readonly AsyncLocal<bool> _ambientIsPlatformAdmin = new();

    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentOrganizationService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    /// <inheritdoc />
    public Guid? OrganizationId
    {
        get
        {
            var httpContext = _httpContextAccessor.HttpContext;

            // 1. Within an active HTTP request:
            if (httpContext is not null)
            {
                var user = httpContext.User;

                // 1a. Authenticated JWT claim takes absolute precedence.
                // An authenticated request cannot have its organization context silently overridden by ambient state.
                if (user?.Identity?.IsAuthenticated == true)
                {
                    var claim = user.FindFirst("organization_id");
                    if (claim is not null && Guid.TryParse(claim.Value, out var parsedOrgId) && parsedOrgId != Guid.Empty)
                    {
                        return parsedOrgId;
                    }
                }

                // 1b. If the HTTP request does NOT contain a valid organization_id claim in JWT:
                // Only an explicitly established ambient scope within this specific HTTP request (HttpContext.Items)
                // is valid (e.g. during OnboardOrganizationCommand).
                // Stale AsyncLocal state from unrelated threads or previous executions is strictly ignored.
                if (httpContext.Items?.TryGetValue(AmbientOrgKey, out var itemValue) == true &&
                    itemValue is Guid reqOrgId && reqOrgId != Guid.Empty)
                {
                    return reqOrgId;
                }

                return null;
            }

            // 2. Outside of an HTTP context (background workers, scheduled tasks, message queues, unit tests):
            if (_ambientOrganizationId.Value.HasValue && _ambientOrganizationId.Value.Value != Guid.Empty)
            {
                return _ambientOrganizationId.Value.Value;
            }

            return null;
        }
    }

    /// <inheritdoc />
    public Guid GetCurrentOrganizationId()
    {
        return OrganizationId ?? throw new ForbiddenException(
            "Access denied: No active organization context found. Operation requires an authenticated tenant context.");
    }

    /// <inheritdoc />
    public bool IsAuthenticated
    {
        get
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext is not null)
            {
                if (httpContext.User?.Identity?.IsAuthenticated == true)
                {
                    return true;
                }

                return httpContext.Items?.ContainsKey(AmbientOrgKey) == true;
            }

            return _ambientOrganizationId.Value.HasValue;
        }
    }

    /// <inheritdoc />
    public bool IsPlatformAdmin
    {
        get
        {
            var httpContext = _httpContextAccessor.HttpContext;

            // 1. Within an active HTTP request:
            if (httpContext is not null)
            {
                var user = httpContext.User;

                // 1a. Authenticated claims take absolute precedence
                if (user?.Identity?.IsAuthenticated == true)
                {
                    if (user.IsInRole("PlatformAdmin") ||
                        user.IsInRole("SuperAdmin") ||
                        user.HasClaim("is_platform_admin", "true") ||
                        user.HasClaim(ClaimTypes.Role, "PlatformAdmin"))
                    {
                        return true;
                    }
                }

                // 1b. Explicit request-level administrative override (HttpContext.Items)
                if (httpContext.Items?.TryGetValue(AmbientAdminKey, out var itemValue) == true && itemValue is true)
                {
                    return true;
                }

                return false;
            }

            // 2. Outside of an HTTP context (background jobs, maintenance tasks, unit tests):
            return _ambientIsPlatformAdmin.Value;
        }
    }

    /// <inheritdoc />
    public IDisposable SetCurrentOrganization(Guid organizationId)
    {
        if (organizationId == Guid.Empty)
        {
            throw new ArgumentException("Organization ID must be a non-empty GUID.", nameof(organizationId));
        }

        var priorAmbient = _ambientOrganizationId.Value;
        _ambientOrganizationId.Value = organizationId;

        var httpContext = _httpContextAccessor.HttpContext;
        object? priorHttp = null;
        if (httpContext?.Items is not null)
        {
            httpContext.Items.TryGetValue(AmbientOrgKey, out priorHttp);
            httpContext.Items[AmbientOrgKey] = organizationId;
        }

        return new ScopeDisposable(() =>
        {
            _ambientOrganizationId.Value = priorAmbient;
            if (httpContext?.Items is not null)
            {
                if (priorHttp is not null)
                {
                    httpContext.Items[AmbientOrgKey] = priorHttp;
                }
                else
                {
                    httpContext.Items.Remove(AmbientOrgKey);
                }
            }
        });
    }

    /// <inheritdoc />
    public IDisposable SetPlatformAdminScope()
    {
        var priorAmbient = _ambientIsPlatformAdmin.Value;
        _ambientIsPlatformAdmin.Value = true;

        var httpContext = _httpContextAccessor.HttpContext;
        object? priorHttp = null;
        if (httpContext?.Items is not null)
        {
            httpContext.Items.TryGetValue(AmbientAdminKey, out priorHttp);
            httpContext.Items[AmbientAdminKey] = true;
        }

        return new ScopeDisposable(() =>
        {
            _ambientIsPlatformAdmin.Value = priorAmbient;
            if (httpContext?.Items is not null)
            {
                if (priorHttp is not null)
                {
                    httpContext.Items[AmbientAdminKey] = priorHttp;
                }
                else
                {
                    httpContext.Items.Remove(AmbientAdminKey);
                }
            }
        });
    }

    private sealed class ScopeDisposable : IDisposable
    {
        private readonly Action _onDispose;
        private bool _disposed;

        public ScopeDisposable(Action onDispose)
        {
            _onDispose = onDispose;
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _onDispose();
                _disposed = true;
            }
        }
    }
}
