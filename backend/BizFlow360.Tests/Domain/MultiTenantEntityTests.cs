using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Enums;
using BizFlow360.Domain.Events;
using FluentAssertions;
using Xunit;

namespace BizFlow360.Tests.Domain;

public class MultiTenantEntityTests
{
    [Fact]
    public void BaseEntity_ShouldGenerateServerSideGuidId()
    {
        // Arrange & Act
        var org = Organization.Create("Apex Auto", "apex-auto", BusinessType.AutomotiveRepair, "user-owner-1");

        // Assert
        org.Id.Should().NotBeEmpty();
        org.Members.First().Id.Should().NotBeEmpty();
        org.Branches.First().Id.Should().NotBeEmpty();
    }

    [Fact]
    public void AuditableEntity_ShouldInitializeCreatedAtUtcInUtc()
    {
        // Arrange
        var before = DateTime.UtcNow;

        // Act
        var org = Organization.Create("Apex Auto", "apex-auto", BusinessType.AutomotiveRepair, "user-owner-1");

        // Assert
        org.CreatedAtUtc.Should().BeOnOrAfter(before).And.BeOnOrBefore(DateTime.UtcNow);
        org.CreatedAtUtc.Kind.Should().Be(DateTimeKind.Utc);
        org.UpdatedAtUtc.Should().BeNull();
    }

    [Fact]
    public void Organization_Create_ShouldInitializeWithServerSideId_Owner_And_Headquarters()
    {
        // Act
        var org = Organization.Create("Speedy Motors", "speedy-motors", BusinessType.AutomotiveRepair, "user-100", "contact@speedy.com", "+1-555-0199");

        // Assert
        org.Name.Should().Be("Speedy Motors");
        org.Slug.Should().Be("speedy-motors");
        org.BusinessType.Should().Be(BusinessType.AutomotiveRepair);
        org.Status.Should().Be(OrganizationStatus.Active);
        org.Email.Should().Be("contact@speedy.com");
        org.PhoneNumber.Should().Be("+1-555-0199");
        org.Currency.Should().Be("USD");
        org.TimeZone.Should().Be("UTC");

        // Multi-tenancy rule: Owner member must be created automatically
        org.Members.Should().ContainSingle();
        var owner = org.Members.First();
        owner.OrganizationId.Should().Be(org.Id);
        owner.UserId.Should().Be("user-100");
        owner.Role.Should().Be(MemberRole.Owner);
        owner.IsActive.Should().BeTrue();

        // Multi-tenancy rule: Initial Headquarters branch created automatically
        org.Branches.Should().ContainSingle();
        var hq = org.Branches.First();
        hq.OrganizationId.Should().Be(org.Id);
        hq.Name.Should().Be("Headquarters");
        hq.BranchCode.Should().Be("HQ");
        hq.IsMainBranch.Should().BeTrue();
        hq.Status.Should().Be(BranchStatus.Active);

        // Domain events raised
        org.DomainEvents.Should().Contain(e => e is OrganizationCreatedEvent);
        org.DomainEvents.Should().Contain(e => e is MemberAddedToOrganizationEvent);
        org.DomainEvents.Should().Contain(e => e is BranchCreatedEvent);
    }

    [Theory]
    [InlineData("", "slug", "user-1")]
    [InlineData("   ", "slug", "user-1")]
    [InlineData("Name", "", "user-1")]
    [InlineData("Name", "   ", "user-1")]
    [InlineData("Name", "slug", "")]
    [InlineData("Name", "slug", "   ")]
    public void Organization_Create_WithMissingRequiredParameters_ShouldThrowArgumentException(string name, string slug, string ownerUserId)
    {
        var act = () => Organization.Create(name, slug, BusinessType.AutomotiveRepair, ownerUserId);
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Organization_AddMember_ShouldSucceed_AndRaiseEvent()
    {
        // Arrange
        var org = Organization.Create("Prime Auto", "prime-auto", BusinessType.AutomotiveRepair, "user-owner");
        org.ClearDomainEvents();

        // Act
        var member = org.AddMember("user-tech-1", MemberRole.Technician);

        // Assert
        member.Should().NotBeNull();
        member.OrganizationId.Should().Be(org.Id);
        member.UserId.Should().Be("user-tech-1");
        member.Role.Should().Be(MemberRole.Technician);
        member.IsActive.Should().BeTrue();
        org.Members.Should().HaveCount(2);

        org.DomainEvents.Should().ContainSingle(e => e is MemberAddedToOrganizationEvent);
    }

    [Fact]
    public void Organization_AddMember_WithDuplicateUser_ShouldThrowBusinessRuleException()
    {
        // Arrange
        var org = Organization.Create("Prime Auto", "prime-auto", BusinessType.AutomotiveRepair, "user-owner");

        // Act - Attempt to add the owner again
        var act = () => org.AddMember("user-owner", MemberRole.Manager);

        // Assert
        act.Should().Throw<BusinessRuleException>()
            .WithMessage("*already a member of this organization.*");
    }

    [Fact]
    public void Organization_AddBranch_ShouldSucceed_WithUniqueBranchCode()
    {
        // Arrange
        var org = Organization.Create("Prime Auto", "prime-auto", BusinessType.AutomotiveRepair, "user-owner");
        org.ClearDomainEvents();

        // Act
        var branch = org.AddBranch("East Bay Workshop", "EB-01", isMain: false, address: "123 Industrial Rd");

        // Assert
        branch.Should().NotBeNull();
        branch.OrganizationId.Should().Be(org.Id);
        branch.Name.Should().Be("East Bay Workshop");
        branch.BranchCode.Should().Be("EB-01");
        branch.Address.Should().Be("123 Industrial Rd");
        branch.IsMainBranch.Should().BeFalse();
        org.Branches.Should().HaveCount(2);

        org.DomainEvents.Should().ContainSingle(e => e is BranchCreatedEvent);
    }

    [Fact]
    public void Organization_AddBranch_WithDuplicateCodeInSameOrg_ShouldThrowBusinessRuleException()
    {
        // Arrange - HQ already created with code "HQ"
        var org = Organization.Create("Prime Auto", "prime-auto", BusinessType.AutomotiveRepair, "user-owner");

        // Act
        var act = () => org.AddBranch("Second HQ", "hq");

        // Assert
        act.Should().Throw<BusinessRuleException>()
            .WithMessage("*already exists in this organization.*");
    }

    [Fact]
    public void DifferentOrganizations_CanUseSameBranchCode_WithoutConflict()
    {
        // Arrange - Multi-tenant isolation rule
        var org1 = Organization.Create("Org One", "org-one", BusinessType.AutomotiveRepair, "owner-1");
        var org2 = Organization.Create("Org Two", "org-two", BusinessType.Retail, "owner-2");

        // Act
        var branch1 = org1.AddBranch("Downtown", "DT-01");
        var branch2 = org2.AddBranch("Downtown", "DT-01");

        // Assert - Both should succeed because they belong to different OrganizationIds
        branch1.BranchCode.Should().Be("DT-01");
        branch2.BranchCode.Should().Be("DT-01");
        branch1.OrganizationId.Should().NotBe(branch2.OrganizationId);
    }

    [Fact]
    public void Organization_AddBranch_WhenIsMainTrue_ShouldDemotePreviousMainBranch()
    {
        // Arrange
        var org = Organization.Create("Prime Auto", "prime-auto", BusinessType.AutomotiveRepair, "user-owner");
        var initialHq = org.Branches.First(b => b.BranchCode == "HQ");
        initialHq.IsMainBranch.Should().BeTrue();

        // Act - Add new main branch
        var newMain = org.AddBranch("Mega Center", "MC-01", isMain: true);

        // Assert
        newMain.IsMainBranch.Should().BeTrue();
        initialHq.IsMainBranch.Should().BeFalse();
        org.Branches.Count(b => b.IsMainBranch).Should().Be(1);
    }

    [Fact]
    public void OrganizationMember_Deactivate_WhenOwner_ShouldThrowBusinessRuleException()
    {
        // Arrange
        var org = Organization.Create("Prime Auto", "prime-auto", BusinessType.AutomotiveRepair, "user-owner");
        var owner = org.Members.First(m => m.Role == MemberRole.Owner);

        // Act
        var act = () => owner.Deactivate();

        // Assert
        act.Should().Throw<BusinessRuleException>()
            .WithMessage("*owner cannot be deactivated*");
    }

    [Fact]
    public void OrganizationMember_Deactivate_WhenNonOwner_ShouldSucceed()
    {
        // Arrange
        var org = Organization.Create("Prime Auto", "prime-auto", BusinessType.AutomotiveRepair, "user-owner");
        var staff = org.AddMember("staff-user", MemberRole.Staff);

        // Act
        staff.Deactivate();

        // Assert
        staff.IsActive.Should().BeFalse();
        staff.UpdatedAtUtc.Should().NotBeNull();
    }

    [Fact]
    public void Organization_SuspendAndReactivate_ShouldTransitionCorrectly()
    {
        // Arrange
        var org = Organization.Create("Prime Auto", "prime-auto", BusinessType.AutomotiveRepair, "user-owner");
        org.ClearDomainEvents();

        // Act - Suspend
        org.Suspend("Non-payment");

        // Assert
        org.Status.Should().Be(OrganizationStatus.Suspended);
        org.DomainEvents.Should().ContainSingle(e => e is OrganizationSuspendedEvent);

        // Act - Reactivate
        org.Reactivate();

        // Assert
        org.Status.Should().Be(OrganizationStatus.Active);
    }
}
