using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Domain.Entities;

/// <summary>
/// Join entity that links an application User to a Tenant with a specific Role.
/// Inherits from AuditableEntity.
/// </summary>
public sealed class TenantUser : AuditableEntity, ITenantScoped
{
    private TenantUser() { } // EF Core

    public Guid TenantId { get; private set; }
    public string UserId { get; private set; } = default!;  // FK to ASP.NET Identity ApplicationUser
    public UserRole Role { get; private set; }
    public bool IsActive { get; private set; }

    // Navigations
    public Tenant Tenant { get; private set; } = default!;

    public static TenantUser Create(Guid tenantId, string userId, UserRole role)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        return new TenantUser
        {
            TenantId = tenantId,
            UserId = userId,
            Role = role,
            IsActive = true
        };
    }

    public void ChangeRole(UserRole newRole)
    {
        Role = newRole;
        SetUpdatedAt();
    }

    public void Deactivate()
    {
        IsActive = false;
        SetUpdatedAt();
    }

    public void Activate()
    {
        IsActive = true;
        SetUpdatedAt();
    }
}
