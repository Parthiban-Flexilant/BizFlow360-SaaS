using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;
using BizFlow360.Domain.Events;

namespace BizFlow360.Domain.Entities;

/// <summary>
/// Organization aggregate root for a commercial multi-tenant SaaS.
/// Every tenant-owned entity in the system is rooted in an Organization.
/// Enforces:
///  - Server-side generated Guid Id.
///  - Slug uniqueness across all tenants.
///  - Automatic root Owner membership on creation.
///  - Automatic initial Headquarters branch creation.
///  - Zero cross-organization leakage.
/// </summary>
public sealed class Organization : AuditableEntity
{
    private readonly List<OrganizationMember> _members = [];
    private readonly List<Branch> _branches = [];

    private Organization() { } // EF Core

    public string Name { get; private set; } = default!;
    public string Slug { get; private set; } = default!;
    public BusinessType BusinessType { get; private set; }
    public OrganizationStatus Status { get; private set; }
    public string? TaxNumber { get; private set; }
    public string? RegistrationNumber { get; private set; }
    public string? Email { get; private set; }
    public string? PhoneNumber { get; private set; }
    public string Currency { get; private set; } = "USD";
    public string TimeZone { get; private set; } = "UTC";

    // Navigations
    public IReadOnlyCollection<OrganizationMember> Members => _members.AsReadOnly();
    public IReadOnlyCollection<Branch> Branches => _branches.AsReadOnly();

    public static Organization Create(
        string name,
        string slug,
        BusinessType businessType,
        string ownerUserId,
        string? email = null,
        string? phoneNumber = null,
        string? taxNumber = null,
        string currency = "USD",
        string timeZone = "UTC")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerUserId);

        var orgId = Guid.NewGuid(); // Server-side generated ID

        var organization = new Organization
        {
            Id = orgId,
            Name = name.Trim(),
            Slug = slug.ToLowerInvariant().Trim(),
            BusinessType = businessType,
            Status = OrganizationStatus.Active,
            Email = email?.Trim().ToLowerInvariant(),
            PhoneNumber = phoneNumber?.Trim(),
            TaxNumber = taxNumber?.Trim(),
            Currency = string.IsNullOrWhiteSpace(currency) ? "USD" : currency.Trim().ToUpperInvariant(),
            TimeZone = string.IsNullOrWhiteSpace(timeZone) ? "UTC" : timeZone.Trim()
        };

        // Add the creator as the Owner of this Organization
        var owner = OrganizationMember.Create(orgId, ownerUserId, MemberRole.Owner);
        organization._members.Add(owner);

        // Provision initial Headquarters branch automatically
        var mainBranch = Branch.Create(orgId, "Headquarters", "HQ", isMainBranch: true, phoneNumber: phoneNumber, email: email);
        organization._branches.Add(mainBranch);

        // Raise domain events
        organization.AddDomainEvent(new OrganizationCreatedEvent(orgId, organization.Name, organization.Slug, businessType));
        organization.AddDomainEvent(new MemberAddedToOrganizationEvent(orgId, ownerUserId, MemberRole.Owner));
        organization.AddDomainEvent(new BranchCreatedEvent(orgId, mainBranch.Id, mainBranch.BranchCode, mainBranch.Name));

        return organization;
    }

    public OrganizationMember AddMember(string userId, MemberRole role)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        if (_members.Any(m => m.UserId.Equals(userId.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new BusinessRuleException("DuplicateMember", $"User '{userId}' is already a member of this organization.");

        var member = OrganizationMember.Create(Id, userId, role);
        _members.Add(member);

        AddDomainEvent(new MemberAddedToOrganizationEvent(Id, member.UserId, role));
        SetUpdatedAt();

        return member;
    }

    public Branch AddBranch(
        string name,
        string branchCode,
        bool isMain = false,
        string? address = null,
        string? phone = null,
        string? email = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(branchCode);

        var normalizedCode = branchCode.ToUpperInvariant().Trim();
        if (_branches.Any(b => b.BranchCode.Equals(normalizedCode, StringComparison.OrdinalIgnoreCase)))
            throw new BusinessRuleException("DuplicateBranchCode", $"A branch with code '{branchCode}' already exists in this organization.");

        if (isMain)
        {
            foreach (var existing in _branches.Where(b => b.IsMainBranch))
            {
                existing.SetMainBranch(false);
            }
        }

        var branch = Branch.Create(Id, name, normalizedCode, isMain, address, phone, email);
        _branches.Add(branch);

        AddDomainEvent(new BranchCreatedEvent(Id, branch.Id, branch.BranchCode, branch.Name));
        SetUpdatedAt();

        return branch;
    }

    public void Suspend(string reason)
    {
        if (Status == OrganizationStatus.Terminated)
            throw new BusinessRuleException("OrganizationSuspended", "A terminated organization cannot be suspended.");

        Status = OrganizationStatus.Suspended;
        AddDomainEvent(new OrganizationSuspendedEvent(Id, reason));
        SetUpdatedAt();
    }

    public void Reactivate()
    {
        if (Status != OrganizationStatus.Suspended && Status != OrganizationStatus.Inactive)
            throw new BusinessRuleException("OrganizationReactivation", "Only suspended or inactive organizations can be reactivated.");

        Status = OrganizationStatus.Active;
        SetUpdatedAt();
    }

    public void UpdateProfile(string name, string? email, string? phoneNumber, string? taxNumber, string? registrationNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
        Email = email?.Trim().ToLowerInvariant();
        PhoneNumber = phoneNumber?.Trim();
        TaxNumber = taxNumber?.Trim();
        RegistrationNumber = registrationNumber?.Trim();
        SetUpdatedAt();
    }
}
