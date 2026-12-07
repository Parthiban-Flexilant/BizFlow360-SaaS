namespace BizFlow360.Application.Common.Interfaces;

/// <summary>
/// Provides secure, server-side resolved organization (tenant) context for the executing operation.
/// The organization identity is extracted strictly from cryptographic server-side claims (JWT)
/// or explicitly scoped background execution contexts. Client-supplied headers, query parameters,
/// or payload values are NEVER trusted for tenant identification.
/// </summary>
public interface ICurrentOrganizationService
{
    /// <summary>
    /// Gets the unique identifier of the currently active organization tenant, or null if unauthenticated or not tenant-scoped.
    /// </summary>
    Guid? OrganizationId { get; }

    /// <summary>
    /// Gets the non-null OrganizationId or throws a <see cref="Exceptions.ForbiddenException"/> if no tenant context is active.
    /// </summary>
    Guid GetCurrentOrganizationId();

    /// <summary>
    /// Gets a value indicating whether the current request is executed by an authenticated user.
    /// </summary>
    bool IsAuthenticated { get; }

    /// <summary>
    /// Gets a value indicating whether the current principal is an authorized platform-level administrator.
    /// Platform administrators can access cross-tenant data when explicitly authorized.
    /// </summary>
    bool IsPlatformAdmin { get; }

    /// <summary>
    /// Sets an explicit tenant context for background jobs, message queue consumers, or asynchronous worker processes.
    /// Reverts to the previous tenant context when disposed.
    /// </summary>
    /// <param name="organizationId">The target organization's unique identifier.</param>
    /// <returns>A disposable scope that restores the prior ambient context upon disposal.</returns>
    IDisposable SetCurrentOrganization(Guid organizationId);

    /// <summary>
    /// Temporarily activates a platform-level administrator scope for explicit elevated maintenance tasks.
    /// Reverts when disposed.
    /// </summary>
    /// <returns>A disposable scope that restores the prior ambient admin flag upon disposal.</returns>
    IDisposable SetPlatformAdminScope();
}
