using System.Security.Claims;
using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Enums;
using BizFlow360.Infrastructure.Persistence;
using BizFlow360.Infrastructure.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace BizFlow360.Tests.MultiTenancy;

public class TenantIsolationTests
{
    private readonly Guid _orgAId = Guid.NewGuid();
    private readonly Guid _orgBId = Guid.NewGuid();

    private ApplicationDbContext CreateDbContext(
        ICurrentOrganizationService currentOrgService,
        string databaseName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new ApplicationDbContext(options, currentOrgService);
    }

    [Fact]
    public void CurrentOrganizationService_ShouldResolveOrganizationId_FromAuthenticatedClaims()
    {
        // Arrange
        var expectedOrgId = Guid.NewGuid();
        var claims = new[]
        {
            new Claim("organization_id", expectedOrgId.ToString()),
            new Claim(ClaimTypes.NameIdentifier, "user-123")
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        var principal = new ClaimsPrincipal(identity);

        var httpContextMock = new Mock<HttpContext>();
        httpContextMock.Setup(c => c.User).Returns(principal);

        var accessorMock = new Mock<IHttpContextAccessor>();
        accessorMock.Setup(a => a.HttpContext).Returns(httpContextMock.Object);

        var service = new CurrentOrganizationService(accessorMock.Object);

        // Act & Assert
        service.IsAuthenticated.Should().BeTrue();
        service.OrganizationId.Should().Be(expectedOrgId);
        service.GetCurrentOrganizationId().Should().Be(expectedOrgId);
        service.IsPlatformAdmin.Should().BeFalse();
    }

    [Fact]
    public void CurrentOrganizationService_WhenUnauthenticated_ShouldReturnNull_AndThrowOnGetCurrent()
    {
        // Arrange
        var accessorMock = new Mock<IHttpContextAccessor>();
        accessorMock.Setup(a => a.HttpContext).Returns((HttpContext?)null);

        var service = new CurrentOrganizationService(accessorMock.Object);

        // Act & Assert
        service.IsAuthenticated.Should().BeFalse();
        service.OrganizationId.Should().BeNull();
        var act = () => service.GetCurrentOrganizationId();
        act.Should().Throw<ForbiddenException>()
            .WithMessage("*No active organization context found*");
    }

    [Fact]
    public void CurrentOrganizationService_ShouldSupportBackgroundJobScope_AndRevertOnDispose()
    {
        // Arrange
        var accessorMock = new Mock<IHttpContextAccessor>();
        accessorMock.Setup(a => a.HttpContext).Returns((HttpContext?)null);
        var service = new CurrentOrganizationService(accessorMock.Object);

        var backgroundTenantId = Guid.NewGuid();

        // Act & Assert
        service.OrganizationId.Should().BeNull();

        using (service.SetCurrentOrganization(backgroundTenantId))
        {
            service.IsAuthenticated.Should().BeTrue();
            service.OrganizationId.Should().Be(backgroundTenantId);
            service.GetCurrentOrganizationId().Should().Be(backgroundTenantId);
        }

        // Reverts after using block disposes
        service.OrganizationId.Should().BeNull();
    }

    [Fact]
    public void CurrentOrganizationService_ShouldRecognizePlatformAdmin_FromClaimsAndScope()
    {
        // Arrange: Claim-based admin
        var claims = new[]
        {
            new Claim(ClaimTypes.Role, "PlatformAdmin"),
            new Claim(ClaimTypes.NameIdentifier, "superadmin-1")
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        var principal = new ClaimsPrincipal(identity);

        var httpContextMock = new Mock<HttpContext>();
        httpContextMock.Setup(c => c.User).Returns(principal);

        var accessorMock = new Mock<IHttpContextAccessor>();
        accessorMock.Setup(a => a.HttpContext).Returns(httpContextMock.Object);

        var service = new CurrentOrganizationService(accessorMock.Object);
        service.IsPlatformAdmin.Should().BeTrue();

        // Scope-based admin on non-admin context
        var normalAccessorMock = new Mock<IHttpContextAccessor>();
        normalAccessorMock.Setup(a => a.HttpContext).Returns((HttpContext?)null);
        var normalService = new CurrentOrganizationService(normalAccessorMock.Object);
        normalService.IsPlatformAdmin.Should().BeFalse();

        using (normalService.SetPlatformAdminScope())
        {
            normalService.IsPlatformAdmin.Should().BeTrue();
        }

        normalService.IsPlatformAdmin.Should().BeFalse();
    }

    [Fact]
    public async Task GlobalQueryFilter_WhenOrganizationAIsActive_CannotSeeOrganizationBRecords()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();

        // Seed data using Platform Admin context
        var adminServiceMock = new Mock<ICurrentOrganizationService>();
        adminServiceMock.Setup(s => s.IsPlatformAdmin).Returns(true);
        adminServiceMock.Setup(s => s.OrganizationId).Returns((Guid?)null);

        using (var seedContext = CreateDbContext(adminServiceMock.Object, dbName))
        {
            var branchA = Branch.Create(_orgAId, "Branch Alpha", "ALPHA-01");
            var memberA = OrganizationMember.Create(_orgAId, "user-a", MemberRole.Manager);

            var branchB = Branch.Create(_orgBId, "Branch Beta", "BETA-01");
            var memberB = OrganizationMember.Create(_orgBId, "user-b", MemberRole.Technician);

            seedContext.Branches.AddRange(branchA, branchB);
            seedContext.OrganizationMembers.AddRange(memberA, memberB);
            await seedContext.SaveChangesAsync();
        }

        // Act: Query as Organization A
        var orgAServiceMock = new Mock<ICurrentOrganizationService>();
        orgAServiceMock.Setup(s => s.IsPlatformAdmin).Returns(false);
        orgAServiceMock.Setup(s => s.OrganizationId).Returns(_orgAId);

        using (var orgAContext = CreateDbContext(orgAServiceMock.Object, dbName))
        {
            var branches = await orgAContext.Branches.ToListAsync();
            var members = await orgAContext.OrganizationMembers.ToListAsync();

            // Assert: Organization A sees ONLY its own records
            branches.Should().ContainSingle();
            branches.First().OrganizationId.Should().Be(_orgAId);
            branches.First().Name.Should().Be("Branch Alpha");

            members.Should().ContainSingle();
            members.First().OrganizationId.Should().Be(_orgAId);
            members.First().UserId.Should().Be("user-a");

            // Direct query by ID for Org B's record returns null due to Global Query Filter
            var branchB = await orgAContext.Branches.FirstOrDefaultAsync(b => b.OrganizationId == _orgBId);
            branchB.Should().BeNull();
        }

        // Act: Query as Organization B
        var orgBServiceMock = new Mock<ICurrentOrganizationService>();
        orgBServiceMock.Setup(s => s.IsPlatformAdmin).Returns(false);
        orgBServiceMock.Setup(s => s.OrganizationId).Returns(_orgBId);

        using (var orgBContext = CreateDbContext(orgBServiceMock.Object, dbName))
        {
            var branches = await orgBContext.Branches.ToListAsync();
            var members = await orgBContext.OrganizationMembers.ToListAsync();

            // Assert: Organization B sees ONLY its own records
            branches.Should().ContainSingle();
            branches.First().OrganizationId.Should().Be(_orgBId);
            branches.First().Name.Should().Be("Branch Beta");

            members.Should().ContainSingle();
            members.First().OrganizationId.Should().Be(_orgBId);
            members.First().UserId.Should().Be("user-b");
        }
    }

    [Fact]
    public async Task GlobalQueryFilter_WhenPlatformAdminIsActive_CanSeeAllTenantsRecords()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();

        var adminServiceMock = new Mock<ICurrentOrganizationService>();
        adminServiceMock.Setup(s => s.IsPlatformAdmin).Returns(true);
        adminServiceMock.Setup(s => s.OrganizationId).Returns((Guid?)null);

        using (var context = CreateDbContext(adminServiceMock.Object, dbName))
        {
            var branchA = Branch.Create(_orgAId, "Branch Alpha", "ALPHA-01");
            var branchB = Branch.Create(_orgBId, "Branch Beta", "BETA-01");

            context.Branches.AddRange(branchA, branchB);
            await context.SaveChangesAsync();

            // Act & Assert
            var allBranches = await context.Branches.ToListAsync();
            allBranches.Should().HaveCount(2);
            allBranches.Select(b => b.OrganizationId).Should().Contain([_orgAId, _orgBId]);
        }
    }

    [Fact]
    public async Task SaveChanges_ShouldAutomaticallyAssignAuthenticatedOrganizationId_WhenEmptyOnInsert()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();

        var orgAServiceMock = new Mock<ICurrentOrganizationService>();
        orgAServiceMock.Setup(s => s.IsPlatformAdmin).Returns(false);
        orgAServiceMock.Setup(s => s.OrganizationId).Returns(_orgAId);

        using var context = CreateDbContext(orgAServiceMock.Object, dbName);

        // Branch created with Guid.Empty OrganizationId (simulating entity created from request body without tenant ID)
        var newBranch = Branch.Create(Guid.Empty, "Downtown Shop", "DT-10");

        // Act
        context.Branches.Add(newBranch);
        await context.SaveChangesAsync();

        // Assert
        newBranch.OrganizationId.Should().Be(_orgAId);

        var savedBranch = await context.Branches.FirstAsync(b => b.Id == newBranch.Id);
        savedBranch.OrganizationId.Should().Be(_orgAId);
    }

    [Fact]
    public async Task SaveChanges_ShouldRejectCrossTenantInsert_WhenMismatchedIdSupplied()
    {
        // Arrange: User authenticated for Organization A
        var dbName = Guid.NewGuid().ToString();

        var orgAServiceMock = new Mock<ICurrentOrganizationService>();
        orgAServiceMock.Setup(s => s.IsPlatformAdmin).Returns(false);
        orgAServiceMock.Setup(s => s.OrganizationId).Returns(_orgAId);

        using var context = CreateDbContext(orgAServiceMock.Object, dbName);

        // Client attempts to sneak in an insert for Organization B
        var maliciousBranch = Branch.Create(_orgBId, "Hacked Branch", "HACK-01");

        // Act
        context.Branches.Add(maliciousBranch);
        var act = async () => await context.SaveChangesAsync();

        // Assert: Database interception blocks cross-tenant insertion
        await act.Should().ThrowAsync<ForbiddenException>()
            .WithMessage("*Cross-tenant insert rejected*");
    }

    [Fact]
    public async Task SaveChanges_ShouldRejectInsert_WhenNoActiveTenantContextAndNotPlatformAdmin()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();

        var unauthServiceMock = new Mock<ICurrentOrganizationService>();
        unauthServiceMock.Setup(s => s.IsPlatformAdmin).Returns(false);
        unauthServiceMock.Setup(s => s.OrganizationId).Returns((Guid?)null);

        using var context = CreateDbContext(unauthServiceMock.Object, dbName);

        var branch = Branch.Create(Guid.Empty, "Anonymous Branch", "ANON-01");

        // Act
        context.Branches.Add(branch);
        var act = async () => await context.SaveChangesAsync();

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>()
            .WithMessage("*Cannot create tenant-scoped entity*without an active organization context*");
    }

    [Fact]
    public async Task SaveChanges_ShouldRejectModifyingOrganizationId_OnExistingRecord()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();

        var orgAServiceMock = new Mock<ICurrentOrganizationService>();
        orgAServiceMock.Setup(s => s.IsPlatformAdmin).Returns(false);
        orgAServiceMock.Setup(s => s.OrganizationId).Returns(_orgAId);

        Guid branchId;
        using (var seedContext = CreateDbContext(orgAServiceMock.Object, dbName))
        {
            var branch = Branch.Create(_orgAId, "Original Branch", "ORIG-01");
            seedContext.Branches.Add(branch);
            await seedContext.SaveChangesAsync();
            branchId = branch.Id;
        }

        // Act: Attempt to tamper with OrganizationId
        using (var updateContext = CreateDbContext(orgAServiceMock.Object, dbName))
        {
            var branchToModify = await updateContext.Branches.FirstAsync(b => b.Id == branchId);
            updateContext.Entry(branchToModify).Property(nameof(IOrganizationScoped.OrganizationId)).CurrentValue = _orgBId;

            var act = async () => await updateContext.SaveChangesAsync();

            // Assert
            await act.Should().ThrowAsync<ForbiddenException>()
                .WithMessage("*Modifying the OrganizationId of an existing*strictly prohibited*");
        }
    }

    [Fact]
    public async Task SaveChanges_ShouldRejectCrossTenantUpdate_WhenTamperingWithOtherTenantEntity()
    {
        // Arrange: Seed Branch B for Org B
        var dbName = Guid.NewGuid().ToString();

        var adminServiceMock = new Mock<ICurrentOrganizationService>();
        adminServiceMock.Setup(s => s.IsPlatformAdmin).Returns(true);

        Guid branchBId;
        using (var seedContext = CreateDbContext(adminServiceMock.Object, dbName))
        {
            var branchB = Branch.Create(_orgBId, "Org B Branch", "B-01");
            seedContext.Branches.Add(branchB);
            await seedContext.SaveChangesAsync();
            branchBId = branchB.Id;
        }

        // Act: User from Org A attaches disconnected entity belonging to Org B and attempts to update
        var orgAServiceMock = new Mock<ICurrentOrganizationService>();
        orgAServiceMock.Setup(s => s.IsPlatformAdmin).Returns(false);
        orgAServiceMock.Setup(s => s.OrganizationId).Returns(_orgAId);

        using (var orgAContext = CreateDbContext(orgAServiceMock.Object, dbName))
        {
            // Simulate disconnected entity attack: attach Org B's entity directly into Org A's context
            var rogueBranch = Branch.Create(_orgBId, "Hacked Branch Update", "B-01");
            typeof(Branch).GetProperty(nameof(Branch.Id))?.SetValue(rogueBranch, branchBId);

            orgAContext.Branches.Attach(rogueBranch);
            rogueBranch.UpdateDetails("Compromised Name", null, null, null);

            var act = async () => await orgAContext.SaveChangesAsync();

            // Assert
            await act.Should().ThrowAsync<ForbiddenException>()
                .WithMessage("*Cross-tenant update rejected*");
        }
    }

    [Fact]
    public async Task SaveChanges_ShouldRejectCrossTenantDelete_WhenAttemptingToDeleteOtherTenantEntity()
    {
        // Arrange: Seed Branch B for Org B
        var dbName = Guid.NewGuid().ToString();

        var adminServiceMock = new Mock<ICurrentOrganizationService>();
        adminServiceMock.Setup(s => s.IsPlatformAdmin).Returns(true);

        Guid branchBId;
        using (var seedContext = CreateDbContext(adminServiceMock.Object, dbName))
        {
            var branchB = Branch.Create(_orgBId, "Org B Branch", "B-01");
            seedContext.Branches.Add(branchB);
            await seedContext.SaveChangesAsync();
            branchBId = branchB.Id;
        }

        // Act: User from Org A attaches disconnected entity belonging to Org B and attempts to delete
        var orgAServiceMock = new Mock<ICurrentOrganizationService>();
        orgAServiceMock.Setup(s => s.IsPlatformAdmin).Returns(false);
        orgAServiceMock.Setup(s => s.OrganizationId).Returns(_orgAId);

        using (var orgAContext = CreateDbContext(orgAServiceMock.Object, dbName))
        {
            var rogueBranch = Branch.Create(_orgBId, "Branch To Delete", "B-01");
            typeof(Branch).GetProperty(nameof(Branch.Id))?.SetValue(rogueBranch, branchBId);

            orgAContext.Branches.Attach(rogueBranch);
            orgAContext.Branches.Remove(rogueBranch);

            var act = async () => await orgAContext.SaveChangesAsync();

            // Assert
            await act.Should().ThrowAsync<ForbiddenException>()
                .WithMessage("*Cross-tenant delete rejected*");
        }
    }

    [Fact]
    public async Task BackgroundJob_UsingExplicitTenantScope_CanProcessAndIsolateRecordsCorrectly()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();

        var accessorMock = new Mock<IHttpContextAccessor>();
        accessorMock.Setup(a => a.HttpContext).Returns((HttpContext?)null);

        var currentOrgService = new CurrentOrganizationService(accessorMock.Object);

        // Step 1: Background job runs for Org A
        using (currentOrgService.SetCurrentOrganization(_orgAId))
        {
            using var context = CreateDbContext(currentOrgService, dbName);
            var branchA = Branch.Create(Guid.Empty, "Background Branch A", "BG-A");
            context.Branches.Add(branchA);
            await context.SaveChangesAsync();

            var list = await context.Branches.ToListAsync();
            list.Should().ContainSingle();
            list.First().BranchCode.Should().Be("BG-A");
            list.First().OrganizationId.Should().Be(_orgAId);
        }

        // Step 2: Background job switches context to Org B
        using (currentOrgService.SetCurrentOrganization(_orgBId))
        {
            using var context = CreateDbContext(currentOrgService, dbName);
            var branchB = Branch.Create(Guid.Empty, "Background Branch B", "BG-B");
            context.Branches.Add(branchB);
            await context.SaveChangesAsync();

            var list = await context.Branches.ToListAsync();
            list.Should().ContainSingle();
            list.First().BranchCode.Should().Be("BG-B");
            list.First().OrganizationId.Should().Be(_orgBId);
        }

        // Step 3: Platform Admin inspects both
        using (currentOrgService.SetPlatformAdminScope())
        {
            using var context = CreateDbContext(currentOrgService, dbName);
            var list = await context.Branches.ToListAsync();
            list.Should().HaveCount(2);
        }
    }

    // ─── ITenantScoped (TenantUser) Isolation Tests ─────────────────────────────

    [Fact]
    public async Task TenantUser_GlobalQueryFilter_WhenOrganizationAIsActive_CannotSeeOrganizationBRecords()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();

        // Seed TenantUser records using Platform Admin context
        var adminServiceMock = new Mock<ICurrentOrganizationService>();
        adminServiceMock.Setup(s => s.IsPlatformAdmin).Returns(true);
        adminServiceMock.Setup(s => s.OrganizationId).Returns((Guid?)null);

        using (var seedContext = CreateDbContext(adminServiceMock.Object, dbName))
        {
            var userA = TenantUser.Create(_orgAId, "user-a", UserRole.TenantAdmin);
            var userB = TenantUser.Create(_orgBId, "user-b", UserRole.Staff);

            seedContext.TenantUsers.AddRange(userA, userB);
            await seedContext.SaveChangesAsync();
        }

        // Act: Query as Organization A
        var orgAServiceMock = new Mock<ICurrentOrganizationService>();
        orgAServiceMock.Setup(s => s.IsPlatformAdmin).Returns(false);
        orgAServiceMock.Setup(s => s.OrganizationId).Returns(_orgAId);

        using (var orgAContext = CreateDbContext(orgAServiceMock.Object, dbName))
        {
            var users = await orgAContext.TenantUsers.ToListAsync();

            // Assert: Organization A sees ONLY its own records
            users.Should().ContainSingle();
            users.First().TenantId.Should().Be(_orgAId);
            users.First().UserId.Should().Be("user-a");
            users.First().Role.Should().Be(UserRole.TenantAdmin);

            // Direct query by TenantId for Org B's record returns null due to Global Query Filter
            var userB = await orgAContext.TenantUsers.FirstOrDefaultAsync(u => u.TenantId == _orgBId);
            userB.Should().BeNull();
        }

        // Act: Query as Organization B
        var orgBServiceMock = new Mock<ICurrentOrganizationService>();
        orgBServiceMock.Setup(s => s.IsPlatformAdmin).Returns(false);
        orgBServiceMock.Setup(s => s.OrganizationId).Returns(_orgBId);

        using (var orgBContext = CreateDbContext(orgBServiceMock.Object, dbName))
        {
            var users = await orgBContext.TenantUsers.ToListAsync();

            // Assert: Organization B sees ONLY its own records
            users.Should().ContainSingle();
            users.First().TenantId.Should().Be(_orgBId);
            users.First().UserId.Should().Be("user-b");
            users.First().Role.Should().Be(UserRole.Staff);
        }
    }

    [Fact]
    public async Task TenantUser_GlobalQueryFilter_WhenUnauthenticated_CannotSeeAnyRecords()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();

        var adminServiceMock = new Mock<ICurrentOrganizationService>();
        adminServiceMock.Setup(s => s.IsPlatformAdmin).Returns(true);

        using (var seedContext = CreateDbContext(adminServiceMock.Object, dbName))
        {
            var userA = TenantUser.Create(_orgAId, "user-a", UserRole.TenantAdmin);
            var userB = TenantUser.Create(_orgBId, "user-b", UserRole.Staff);

            seedContext.TenantUsers.AddRange(userA, userB);
            await seedContext.SaveChangesAsync();
        }

        // Act: Query as unauthenticated (null OrganizationId, not platform admin)
        var unauthServiceMock = new Mock<ICurrentOrganizationService>();
        unauthServiceMock.Setup(s => s.IsPlatformAdmin).Returns(false);
        unauthServiceMock.Setup(s => s.OrganizationId).Returns((Guid?)null);

        using (var unauthContext = CreateDbContext(unauthServiceMock.Object, dbName))
        {
            var users = await unauthContext.TenantUsers.ToListAsync();

            // Assert: Unauthenticated context cannot access any tenant records
            users.Should().BeEmpty();
        }
    }

    [Fact]
    public async Task TenantUser_GlobalQueryFilter_WhenPlatformAdminIsActive_CanSeeAllTenantsRecords()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();

        var adminServiceMock = new Mock<ICurrentOrganizationService>();
        adminServiceMock.Setup(s => s.IsPlatformAdmin).Returns(true);
        adminServiceMock.Setup(s => s.OrganizationId).Returns((Guid?)null);

        using (var context = CreateDbContext(adminServiceMock.Object, dbName))
        {
            var userA = TenantUser.Create(_orgAId, "user-a", UserRole.TenantAdmin);
            var userB = TenantUser.Create(_orgBId, "user-b", UserRole.Manager);

            context.TenantUsers.AddRange(userA, userB);
            await context.SaveChangesAsync();

            // Act & Assert
            var allUsers = await context.TenantUsers.ToListAsync();
            allUsers.Should().HaveCount(2);
            allUsers.Select(u => u.TenantId).Should().Contain([_orgAId, _orgBId]);
        }
    }

    [Fact]
    public async Task TenantUser_SaveChanges_ShouldAutomaticallyAssignAuthenticatedTenantId_WhenEmptyOnInsert()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();

        var orgAServiceMock = new Mock<ICurrentOrganizationService>();
        orgAServiceMock.Setup(s => s.IsPlatformAdmin).Returns(false);
        orgAServiceMock.Setup(s => s.OrganizationId).Returns(_orgAId);

        using var context = CreateDbContext(orgAServiceMock.Object, dbName);

        // TenantUser created with Guid.Empty TenantId (simulating entity created without explicit tenant ID)
        var newUser = TenantUser.Create(Guid.Empty, "user-auto", UserRole.Staff);

        // Act
        context.TenantUsers.Add(newUser);
        await context.SaveChangesAsync();

        // Assert
        newUser.TenantId.Should().Be(_orgAId);

        var savedUser = await context.TenantUsers.FirstAsync(u => u.Id == newUser.Id);
        savedUser.TenantId.Should().Be(_orgAId);
    }

    [Fact]
    public async Task TenantUser_SaveChanges_ShouldRejectCrossTenantInsert_WhenMismatchedIdSupplied()
    {
        // Arrange: User authenticated for Organization A
        var dbName = Guid.NewGuid().ToString();

        var orgAServiceMock = new Mock<ICurrentOrganizationService>();
        orgAServiceMock.Setup(s => s.IsPlatformAdmin).Returns(false);
        orgAServiceMock.Setup(s => s.OrganizationId).Returns(_orgAId);

        using var context = CreateDbContext(orgAServiceMock.Object, dbName);

        // Client attempts to insert a TenantUser for Organization B
        var maliciousUser = TenantUser.Create(_orgBId, "malicious-user", UserRole.TenantAdmin);

        // Act
        context.TenantUsers.Add(maliciousUser);
        var act = async () => await context.SaveChangesAsync();

        // Assert: Database interception blocks cross-tenant insertion
        await act.Should().ThrowAsync<ForbiddenException>()
            .WithMessage("*Cross-tenant insert rejected*");
    }

    [Fact]
    public async Task TenantUser_SaveChanges_ShouldRejectInsert_WhenNoActiveTenantContextAndNotPlatformAdmin()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();

        var unauthServiceMock = new Mock<ICurrentOrganizationService>();
        unauthServiceMock.Setup(s => s.IsPlatformAdmin).Returns(false);
        unauthServiceMock.Setup(s => s.OrganizationId).Returns((Guid?)null);

        using var context = CreateDbContext(unauthServiceMock.Object, dbName);

        var user = TenantUser.Create(Guid.Empty, "anonymous-user", UserRole.ReadOnly);

        // Act
        context.TenantUsers.Add(user);
        var act = async () => await context.SaveChangesAsync();

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>()
            .WithMessage("*Cannot create tenant-scoped entity*without an active tenant context*");
    }

    [Fact]
    public async Task TenantUser_SaveChanges_ShouldRejectModifyingTenantId_OnExistingRecord()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();

        var orgAServiceMock = new Mock<ICurrentOrganizationService>();
        orgAServiceMock.Setup(s => s.IsPlatformAdmin).Returns(false);
        orgAServiceMock.Setup(s => s.OrganizationId).Returns(_orgAId);

        Guid userId;
        using (var seedContext = CreateDbContext(orgAServiceMock.Object, dbName))
        {
            var user = TenantUser.Create(_orgAId, "original-user", UserRole.Staff);
            seedContext.TenantUsers.Add(user);
            await seedContext.SaveChangesAsync();
            userId = user.Id;
        }

        // Act: Attempt to tamper with TenantId
        using (var updateContext = CreateDbContext(orgAServiceMock.Object, dbName))
        {
            var userToModify = await updateContext.TenantUsers.FirstAsync(u => u.Id == userId);
            updateContext.Entry(userToModify).Property(nameof(ITenantScoped.TenantId)).CurrentValue = _orgBId;

            var act = async () => await updateContext.SaveChangesAsync();

            // Assert
            await act.Should().ThrowAsync<ForbiddenException>()
                .WithMessage("*Modifying the TenantId of an existing*strictly prohibited*");
        }
    }

    [Fact]
    public async Task TenantUser_SaveChanges_ShouldRejectCrossTenantUpdate_WhenTamperingWithOtherTenantEntity()
    {
        // Arrange: Seed TenantUser for Org B
        var dbName = Guid.NewGuid().ToString();

        var adminServiceMock = new Mock<ICurrentOrganizationService>();
        adminServiceMock.Setup(s => s.IsPlatformAdmin).Returns(true);

        Guid userBId;
        using (var seedContext = CreateDbContext(adminServiceMock.Object, dbName))
        {
            var userB = TenantUser.Create(_orgBId, "user-b", UserRole.Staff);
            seedContext.TenantUsers.Add(userB);
            await seedContext.SaveChangesAsync();
            userBId = userB.Id;
        }

        // Act: User from Org A attaches disconnected entity belonging to Org B and attempts to update
        var orgAServiceMock = new Mock<ICurrentOrganizationService>();
        orgAServiceMock.Setup(s => s.IsPlatformAdmin).Returns(false);
        orgAServiceMock.Setup(s => s.OrganizationId).Returns(_orgAId);

        using (var orgAContext = CreateDbContext(orgAServiceMock.Object, dbName))
        {
            var rogueUser = TenantUser.Create(_orgBId, "user-b-compromised", UserRole.Staff);
            typeof(TenantUser).GetProperty(nameof(TenantUser.Id))?.SetValue(rogueUser, userBId);

            orgAContext.TenantUsers.Attach(rogueUser);
            rogueUser.ChangeRole(UserRole.TenantAdmin);

            var act = async () => await orgAContext.SaveChangesAsync();

            // Assert
            await act.Should().ThrowAsync<ForbiddenException>()
                .WithMessage("*Cross-tenant update rejected*");
        }
    }

    [Fact]
    public async Task TenantUser_SaveChanges_ShouldRejectCrossTenantDelete_WhenAttemptingToDeleteOtherTenantEntity()
    {
        // Arrange: Seed TenantUser for Org B
        var dbName = Guid.NewGuid().ToString();

        var adminServiceMock = new Mock<ICurrentOrganizationService>();
        adminServiceMock.Setup(s => s.IsPlatformAdmin).Returns(true);

        Guid userBId;
        using (var seedContext = CreateDbContext(adminServiceMock.Object, dbName))
        {
            var userB = TenantUser.Create(_orgBId, "user-b-delete", UserRole.Staff);
            seedContext.TenantUsers.Add(userB);
            await seedContext.SaveChangesAsync();
            userBId = userB.Id;
        }

        // Act: User from Org A attaches disconnected entity belonging to Org B and attempts to delete
        var orgAServiceMock = new Mock<ICurrentOrganizationService>();
        orgAServiceMock.Setup(s => s.IsPlatformAdmin).Returns(false);
        orgAServiceMock.Setup(s => s.OrganizationId).Returns(_orgAId);

        using (var orgAContext = CreateDbContext(orgAServiceMock.Object, dbName))
        {
            var rogueUser = TenantUser.Create(_orgBId, "user-b-delete", UserRole.Staff);
            typeof(TenantUser).GetProperty(nameof(TenantUser.Id))?.SetValue(rogueUser, userBId);

            orgAContext.TenantUsers.Attach(rogueUser);
            orgAContext.TenantUsers.Remove(rogueUser);

            var act = async () => await orgAContext.SaveChangesAsync();

            // Assert
            await act.Should().ThrowAsync<ForbiddenException>()
                .WithMessage("*Cross-tenant delete rejected*");
        }
    }

    [Fact]
    public async Task TenantUser_BackgroundJob_UsingExplicitTenantScope_CanProcessAndIsolateRecordsCorrectly()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();

        var accessorMock = new Mock<IHttpContextAccessor>();
        accessorMock.Setup(a => a.HttpContext).Returns((HttpContext?)null);

        var currentOrgService = new CurrentOrganizationService(accessorMock.Object);

        // Step 1: Background job runs for Org A
        using (currentOrgService.SetCurrentOrganization(_orgAId))
        {
            using var context = CreateDbContext(currentOrgService, dbName);
            var userA = TenantUser.Create(Guid.Empty, "bg-user-a", UserRole.Staff);
            context.TenantUsers.Add(userA);
            await context.SaveChangesAsync();

            var list = await context.TenantUsers.ToListAsync();
            list.Should().ContainSingle();
            list.First().UserId.Should().Be("bg-user-a");
            list.First().TenantId.Should().Be(_orgAId);
        }

        // Step 2: Background job switches context to Org B
        using (currentOrgService.SetCurrentOrganization(_orgBId))
        {
            using var context = CreateDbContext(currentOrgService, dbName);
            var userB = TenantUser.Create(Guid.Empty, "bg-user-b", UserRole.Manager);
            context.TenantUsers.Add(userB);
            await context.SaveChangesAsync();

            var list = await context.TenantUsers.ToListAsync();
            list.Should().ContainSingle();
            list.First().UserId.Should().Be("bg-user-b");
            list.First().TenantId.Should().Be(_orgBId);
        }

        // Step 3: Platform Admin inspects both
        using (currentOrgService.SetPlatformAdminScope())
        {
            using var context = CreateDbContext(currentOrgService, dbName);
            var list = await context.TenantUsers.ToListAsync();
            list.Should().HaveCount(2);
            list.Select(u => u.TenantId).Should().Contain([_orgAId, _orgBId]);
        }
    }

    [Fact]
    public async Task TenantUser_WhenDirectTenantContextInjected_ShouldEnforceIsolation()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();

        var tenantContextMock = new Mock<ITenantContext>();
        var tid = _orgAId;
        tenantContextMock.Setup(t => t.TryGetTenantId(out tid)).Returns(true);
        tenantContextMock.Setup(t => t.TenantId).Returns(_orgAId);

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        using var context = new ApplicationDbContext(options, null, tenantContextMock.Object);

        // Act: Insert with empty TenantId
        var user = TenantUser.Create(Guid.Empty, "direct-tenant-user", UserRole.Staff);
        context.TenantUsers.Add(user);
        await context.SaveChangesAsync();

        // Assert: Stamped with ITenantContext's TenantId
        user.TenantId.Should().Be(_orgAId);

        var list = await context.TenantUsers.ToListAsync();
        list.Should().ContainSingle();
        list.First().TenantId.Should().Be(_orgAId);
    }
}
