using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Enums;
using BizFlow360.Infrastructure.Identity;
using BizFlow360.Infrastructure.Persistence;
using BizFlow360.Infrastructure.Services;
using BizFlow360.Tests.TestUtilities;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace BizFlow360.Tests.TestUtilities;

public class E2ETestDataSeederTests : IDisposable
{
    private readonly string _tempDir;

    public E2ETestDataSeederTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "bizflow360-e2e-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    private static ServiceProvider BuildInMemoryServices(string dbName)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentOrganizationService, CurrentOrganizationService>();
        services.AddScoped<ITenantContext, HttpTenantContext>();

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase(dbName)
                   .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));

        services.AddIdentity<ApplicationUser, IdentityRole>(opts =>
        {
            opts.Password.RequiredLength = 8;
            opts.Password.RequireNonAlphanumeric = false;
            opts.User.RequireUniqueEmail = true;
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

        return services.BuildServiceProvider();
    }

    private static IDatabaseTargetVerifier CreateVerifier(string? serverName, string? databaseName)
    {
        var mock = new Mock<IDatabaseTargetVerifier>();
        mock.Setup(v => v.VerifyLiveTargetAsync(It.IsAny<ApplicationDbContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DatabaseTargetIdentity(serverName, databaseName));
        return mock.Object;
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void TargetGuard_AcceptsExactServerAndDatabase_CaseInsensitive()
    {
        var act = () => DatabaseTargetGuard.EnsureExactIdentity(@"vass\sql2022", "bizflow360_dev");
        act.Should().NotThrow();
    }

    [Theory]
    [Trait("Category", "Unit")]
    [InlineData(@"OTHER\SQL2022", "BizFlow360_Dev")]
    [InlineData("SQL2022", "BizFlow360_Dev")]
    [InlineData(@"VASS\SQL2022_PROD", "BizFlow360_Dev")]
    public void TargetGuard_RejectsWrongServer(string serverName, string dbName)
    {
        var act = () => DatabaseTargetGuard.EnsureExactIdentity(serverName, dbName);
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*does not exactly match*VASS\\SQL2022*");
    }

    [Theory]
    [Trait("Category", "Unit")]
    [InlineData(@"VASS\SQL2022", "BizFlow360")]
    [InlineData(@"VASS\SQL2022", "master")]
    [InlineData(@"VASS\SQL2022", "BizFlow360_Dev_Backup")]
    public void TargetGuard_RejectsWrongDatabase(string serverName, string dbName)
    {
        var act = () => DatabaseTargetGuard.EnsureExactIdentity(serverName, dbName);
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*does not exactly match*BizFlow360_Dev*");
    }

    [Theory]
    [Trait("Category", "Unit")]
    [InlineData(null, "BizFlow360_Dev")]
    [InlineData("", "BizFlow360_Dev")]
    [InlineData(@"VASS\SQL2022", null)]
    [InlineData(@"VASS\SQL2022", "   ")]
    public void TargetGuard_RejectsMissingTargetIdentity(string? serverName, string? dbName)
    {
        var act = () => DatabaseTargetGuard.EnsureExactIdentity(serverName, dbName);
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*could not be verified*");
    }

    [Fact]
    [Trait("Category", "EFInMemory")]
    public async Task Seeder_AbortsOnDuplicateTestEmail_WithoutModifyingRecords()
    {
        await using var sp = BuildInMemoryServices(Guid.NewGuid().ToString());
        using (var scope = sp.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            await userManager.CreateAsync(new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = E2ETestDataSeeder.ZeroOrgEmail,
                Email = E2ETestDataSeeder.ZeroOrgEmail,
                FirstName = "Existing",
                LastName = "User"
            }, "TestPass123!");
        }

        var verifier = CreateVerifier(@"VASS\SQL2022", "BizFlow360_Dev");

        var act = () => E2ETestDataSeeder.SeedBaselineAsync(sp, "TestPass123!", _tempDir, verifier);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"*{E2ETestDataSeeder.ZeroOrgEmail}*already exists*");

        File.Exists(E2EManifestStore.GetPendingPath(_tempDir)).Should().BeFalse();
        File.Exists(E2EManifestStore.GetCommittedPath(_tempDir)).Should().BeFalse();
    }

    [Fact]
    [Trait("Category", "EFInMemory")]
    public async Task Seeder_AbortsOnDuplicateOrganizationSlug_WithoutModifyingRecords()
    {
        await using var sp = BuildInMemoryServices(Guid.NewGuid().ToString());
        using (var scope = sp.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var currentOrg = scope.ServiceProvider.GetRequiredService<ICurrentOrganizationService>();
            var existingOrg = Organization.Create("Existing Alpha", E2ETestDataSeeder.AlphaSlug, BusinessType.AutomotiveRepair, "existing-owner");
            using (currentOrg.SetCurrentOrganization(existingOrg.Id))
            {
                await context.Organizations.AddAsync(existingOrg);
                await context.SaveChangesAsync();
            }
        }

        var verifier = CreateVerifier(@"VASS\SQL2022", "BizFlow360_Dev");

        var act = () => E2ETestDataSeeder.SeedBaselineAsync(sp, "TestPass123!", _tempDir, verifier);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"*{E2ETestDataSeeder.AlphaSlug}*already exists*");
    }

    [Fact]
    [Trait("Category", "EFInMemory")]
    public async Task Seeder_CreatesExactBaseline_AndTransitionsPendingToCommittedManifest()
    {
        await using var sp = BuildInMemoryServices(Guid.NewGuid().ToString());
        var verifier = CreateVerifier(@"VASS\SQL2022", "BizFlow360_Dev");

        var manifest = await E2ETestDataSeeder.SeedBaselineAsync(sp, "TestPass123!", _tempDir, verifier);

        manifest.Status.Should().Be(E2EManifestStatus.Committed);
        manifest.EntityIds.UserIds.Should().HaveCount(4);
        manifest.EntityIds.OrganizationIds.Should().HaveCount(2);
        manifest.EntityIds.BranchIds.Should().HaveCount(2);
        manifest.EntityIds.MemberIds.Should().HaveCount(3);
        manifest.EntityIds.RefreshTokenIds.Should().BeEmpty();

        File.Exists(E2EManifestStore.GetPendingPath(_tempDir)).Should().BeFalse();
        var committedPath = E2EManifestStore.GetCommittedPath(_tempDir);
        File.Exists(committedPath).Should().BeTrue();

        var manifestJson = await File.ReadAllTextAsync(committedPath);
        manifestJson.Should().NotContain("TestPass123!");

        using var scope = sp.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var branches = await context.Branches.IgnoreQueryFilters().ToListAsync();
        branches.Should().HaveCount(2);
        branches.Should().AllSatisfy(b =>
        {
            b.Name.Should().Be("Headquarters");
            b.BranchCode.Should().Be("HQ");
            b.IsMainBranch.Should().BeTrue();
            b.Status.Should().Be(BranchStatus.Active);
        });
    }

    [Fact]
    [Trait("Category", "EFInMemory")]
    public async Task Seeder_WhenInterruptedBetweenCommitAndManifestFinalization_RetainsPendingManifest_AndRecoveryInspectsWithoutDeleting()
    {
        await using var sp = BuildInMemoryServices(Guid.NewGuid().ToString());
        var verifier = CreateVerifier(@"VASS\SQL2022", "BizFlow360_Dev");

        var act = () => E2ETestDataSeeder.SeedBaselineAsync(
            sp,
            "TestPass123!",
            _tempDir,
            verifier,
            beforeFinalCommitHook: _ => throw new IOException("Simulated disk failure before manifest promotion"));

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*RECOVERY REQUIRED*");

        File.Exists(E2EManifestStore.GetPendingPath(_tempDir)).Should().BeTrue();
        File.Exists(E2EManifestStore.GetCommittedPath(_tempDir)).Should().BeFalse();

        // Recovery inspection must report incomplete/manual-verification-required without deleting anything
        var report = await E2EManifestRecoveryInspector.InspectAsync(_tempDir);
        report.Exists.Should().BeTrue();
        report.IsIncomplete.Should().BeTrue();
        report.RequiresManualVerification.Should().BeTrue();
        report.Status.Should().Be(E2EManifestStatus.Pending);
        report.EntityIds!.UserIds.Should().HaveCount(4);

        // Pending file and seeded DB rows remain untouched
        File.Exists(E2EManifestStore.GetPendingPath(_tempDir)).Should().BeTrue();
        using var scope = sp.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        (await context.Organizations.IgnoreQueryFilters().CountAsync()).Should().Be(2);
    }

    [Fact]
    [Trait("Category", "EFInMemory")]
    public async Task Cleanup_RequiresExplicitConfirmation()
    {
        await using var sp = BuildInMemoryServices(Guid.NewGuid().ToString());
        var verifier = CreateVerifier(@"VASS\SQL2022", "BizFlow360_Dev");
        var manifest = await E2ETestDataSeeder.SeedBaselineAsync(sp, "TestPass123!", _tempDir, verifier);

        var act = () => E2ETestDataCleanupHelper.CleanupByManifestAsync(
            sp, manifest, confirmCleanup: false, targetVerifier: verifier);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Explicit confirmation*required*");
    }

    [Fact]
    [Trait("Category", "EFInMemory")]
    public async Task Cleanup_RejectsMismatchedTarget()
    {
        await using var sp = BuildInMemoryServices(Guid.NewGuid().ToString());
        var verifier = CreateVerifier(@"VASS\SQL2022", "BizFlow360_Dev");
        var manifest = await E2ETestDataSeeder.SeedBaselineAsync(sp, "TestPass123!", _tempDir, verifier);

        var wrongManifest = manifest with
        {
            Target = new E2ETargetIdentity(@"VASS\SQL2022", "BizFlow360")
        };

        var actManifestMismatch = () => E2ETestDataCleanupHelper.CleanupByManifestAsync(
            sp, wrongManifest, confirmCleanup: true, targetVerifier: verifier);

        await actManifestMismatch.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*does not exactly match*BizFlow360_Dev*");

        var wrongLiveVerifier = CreateVerifier(@"OTHER\SQL2022", "BizFlow360_Dev");
        var actLiveMismatch = () => E2ETestDataCleanupHelper.CleanupByManifestAsync(
            sp, manifest, confirmCleanup: true, targetVerifier: wrongLiveVerifier);

        await actLiveMismatch.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*does not exactly match*VASS\\SQL2022*");
    }

    [Fact]
    [Trait("Category", "EFInMemory")]
    public async Task Cleanup_DeletesExactManifestIdsOnly_AndPreservesUnrelatedRecords()
    {
        await using var sp = BuildInMemoryServices(Guid.NewGuid().ToString());
        var verifier = CreateVerifier(@"VASS\SQL2022", "BizFlow360_Dev");

        // Seed an unrelated non-E2E user and org that must NOT be deleted
        using (var scope = sp.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var currentOrg = scope.ServiceProvider.GetRequiredService<ICurrentOrganizationService>();

            var unrelatedUser = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "real-user@company.com",
                Email = "real-user@company.com",
                FirstName = "Real",
                LastName = "User"
            };
            await userManager.CreateAsync(unrelatedUser, "RealPass123!");

            var unrelatedOrg = Organization.Create("Real Org", "real-org", BusinessType.Retail, unrelatedUser.Id);
            using (currentOrg.SetCurrentOrganization(unrelatedOrg.Id))
            {
                await context.Organizations.AddAsync(unrelatedOrg);
                await context.SaveChangesAsync();
            }
        }

        var manifest = await E2ETestDataSeeder.SeedBaselineAsync(sp, "TestPass123!", _tempDir, verifier);

        var cleanupResult = await E2ETestDataCleanupHelper.CleanupByManifestAsync(
            sp, manifest, confirmCleanup: true, targetVerifier: verifier);

        cleanupResult.DeletedUsers.Should().Be(4);
        cleanupResult.DeletedOrganizations.Should().Be(2);
        cleanupResult.DeletedBranches.Should().Be(2);
        cleanupResult.DeletedMembers.Should().Be(3);
        cleanupResult.DeletedRefreshTokens.Should().Be(0);

        // Verify unrelated records remain completely untouched
        using var verifyScope = sp.CreateScope();
        var verifyContext = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        (await verifyContext.Organizations.IgnoreQueryFilters().CountAsync()).Should().Be(1);
        (await verifyContext.Branches.IgnoreQueryFilters().CountAsync()).Should().Be(1);
        (await verifyContext.OrganizationMembers.IgnoreQueryFilters().CountAsync()).Should().Be(1);
        (await verifyContext.Users.CountAsync()).Should().Be(1);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void ApplicationStartup_DoesNotReferenceOrInvokeE2ESeederOrCleanup()
    {
        var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var programCs = File.ReadAllText(Path.Combine(repoRoot, "BizFlow360.API", "Program.cs"));
        var infraCs = File.ReadAllText(Path.Combine(repoRoot, "BizFlow360.Infrastructure", "InfrastructureServiceExtensions.cs"));

        programCs.Should().NotContain(nameof(E2ETestDataSeeder));
        programCs.Should().NotContain(nameof(E2ETestDataCleanupHelper));
        infraCs.Should().NotContain(nameof(E2ETestDataSeeder));
        infraCs.Should().NotContain(nameof(E2ETestDataCleanupHelper));
    }
}
