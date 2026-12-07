using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Domain.Entities;

/// <summary>
/// Represents membership and scoped permissions of a user in an Organization tenant.
/// Every member entity is strictly scoped to an OrganizationId.
/// </summary>
public sealed class OrganizationMember : AuditableEntity, IOrganizationScoped
{
    private OrganizationMember() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public string UserId { get; private set; } = default!;
    public MemberRole Role { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime JoinedAtUtc { get; private set; }

    // Navigation property
    public Organization Organization { get; private set; } = default!;

    public static OrganizationMember Create(Guid organizationId, string userId, MemberRole role)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        // OrganizationId may be Guid.Empty upon initial creation if awaiting EF Core automatic tenant stamping
        return new OrganizationMember
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            UserId = userId.Trim(),
            Role = role,
            IsActive = true,
            JoinedAtUtc = DateTime.UtcNow
        };
    }

    public void ChangeRole(MemberRole newRole)
    {
        Role = newRole;
        SetUpdatedAt();
    }

    public void Deactivate()
    {
        if (Role == MemberRole.Owner)
            throw new BusinessRuleException("DeactivateOwner", "An organization owner cannot be deactivated directly.");

        IsActive = false;
        SetUpdatedAt();
    }

    public void Activate()
    {
        IsActive = true;
        SetUpdatedAt();
    }
}
