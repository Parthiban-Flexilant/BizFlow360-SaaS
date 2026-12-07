using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Domain.Entities;

/// <summary>
/// Represents an operational or physical branch location belonging to an Organization.
/// Strictly scoped to OrganizationId with unique branch codes per organization.
/// </summary>
public sealed class Branch : AuditableEntity, IOrganizationScoped
{
    private Branch() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public string Name { get; private set; } = default!;
    public string BranchCode { get; private set; } = default!;
    public BranchStatus Status { get; private set; }
    public bool IsMainBranch { get; private set; }
    public string? Address { get; private set; }
    public string? PhoneNumber { get; private set; }
    public string? Email { get; private set; }

    // Navigation property
    public Organization Organization { get; private set; } = default!;

    public static Branch Create(
        Guid organizationId,
        string name,
        string branchCode,
        bool isMainBranch = false,
        string? address = null,
        string? phoneNumber = null,
        string? email = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(branchCode);

        // OrganizationId may be Guid.Empty upon initial creation if awaiting EF Core automatic tenant stamping
        return new Branch
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Name = name.Trim(),
            BranchCode = branchCode.ToUpperInvariant().Trim(),
            Status = BranchStatus.Active,
            IsMainBranch = isMainBranch,
            Address = address?.Trim(),
            PhoneNumber = phoneNumber?.Trim(),
            Email = email?.Trim().ToLowerInvariant()
        };
    }

    public void SetStatus(BranchStatus status)
    {
        Status = status;
        SetUpdatedAt();
    }

    public void SetMainBranch(bool isMainBranch)
    {
        IsMainBranch = isMainBranch;
        SetUpdatedAt();
    }

    public void UpdateDetails(string name, string? address, string? phoneNumber, string? email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
        Address = address?.Trim();
        PhoneNumber = phoneNumber?.Trim();
        Email = email?.Trim().ToLowerInvariant();
        SetUpdatedAt();
    }
}
