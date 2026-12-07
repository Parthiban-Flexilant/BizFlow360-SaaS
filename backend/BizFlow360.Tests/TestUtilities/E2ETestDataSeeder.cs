using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Enums;
using BizFlow360.Infrastructure.Identity;
using BizFlow360.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BizFlow360.Tests.TestUtilities;

/// <summary>
/// Explicitly invoked E2E baseline seeder. Never runs on application startup or test discovery.
/// Enforces fail-closed exact SQL Server target verification, shared DI transaction,
/// conflict abortion, and a two-phase exact-ID manifest.
/// </summary>
public static class E2ETestDataSeeder
{
    public const string ZeroOrgEmail = "zero-org@bizflow-e2e.test";
    public const string OnboardOrgEmail = "onboard-org@bizflow-e2e.test";
    public const string SingleOrgEmail = "single-org@bizflow-e2e.test";
    public const string MultiOrgEmail = "multi-org@bizflow-e2e.test";

    public const string AlphaSlug = "e2e-alpha-motors";
    public const string BetaSlug = "e2e-beta-logistics";

    private static readonly string[] BaselineEmails =
    [
        ZeroOrgEmail,
        OnboardOrgEmail,
        SingleOrgEmail,
        MultiOrgEmail
    ];

    private static readonly string[] BaselineSlugs =
    [
        AlphaSlug,
        BetaSlug
    ];

    public static async Task<E2EManifest> SeedBaselineAsync(
        IServiceProvider services,
        string defaultPassword,
        string manifestDirectory,
        IDatabaseTargetVerifier? targetVerifier = null,
        Action<E2EManifest>? beforeFinalCommitHook = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(defaultPassword);
        ArgumentException.ThrowIfNullOrWhiteSpace(manifestDirectory);

        var pendingPath = E2EManifestStore.GetPendingPath(manifestDirectory);
        var committedPath = E2EManifestStore.GetCommittedPath(manifestDirectory);

        if (File.Exists(pendingPath) || File.Exists(committedPath))
        {
            throw new InvalidOperationException(
                "ABORT: An existing pending or committed E2E manifest was found. Inspect and resolve it before seeding.");
        }

        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var currentOrgService = scope.ServiceProvider.GetRequiredService<ICurrentOrganizationService>();

        var verifier = targetVerifier ?? new SqlDatabaseTargetVerifier();

        // 1. Fail-closed exact live target verification (VASS\SQL2022 / BizFlow360_Dev)
        await DatabaseTargetGuard.EnsureExactLiveTargetAsync(context, verifier, cancellationToken);

        // 2. Abort safely on any existing baseline test email or organization slug
        var existingUser = await userManager.Users
            .Where(u => u.Email != null && BaselineEmails.Contains(u.Email))
            .Select(u => u.Email)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingUser is not null)
        {
            throw new InvalidOperationException(
                $"ABORT: Baseline test user '{existingUser}' already exists. Cleanup must run before re-seeding.");
        }

        var existingOrg = await context.Organizations
            .IgnoreQueryFilters()
            .Where(o => BaselineSlugs.Contains(o.Slug))
            .Select(o => o.Slug)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingOrg is not null)
        {
            throw new InvalidOperationException(
                $"ABORT: Baseline organization slug '{existingOrg}' already exists. Cleanup must run before re-seeding.");
        }

        // 3. Shared transaction covering UserManager<ApplicationUser> + ApplicationDbContext
        //    Wrapped in CreateExecutionStrategy() to support SqlServerRetryingExecutionStrategy.
        E2EManifest manifest = null!;
        var strategy = context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var zeroUser = await CreateUserAsync(userManager, ZeroOrgEmail, "Alex", "Zero", defaultPassword);
                var onboardUser = await CreateUserAsync(userManager, OnboardOrgEmail, "Sam", "Onboard", defaultPassword);
                var singleUser = await CreateUserAsync(userManager, SingleOrgEmail, "Jordan", "Single", defaultPassword);
                var multiUser = await CreateUserAsync(userManager, MultiOrgEmail, "Taylor", "Multi", defaultPassword);

                // Alpha Motors: Owner = singleUser, Admin = multiUser, HQ branch auto-provisioned
                var alphaOrg = Organization.Create(
                    name: "E2E Alpha Motors",
                    slug: AlphaSlug,
                    businessType: BusinessType.AutomotiveRepair,
                    ownerUserId: singleUser.Id,
                    email: "alpha@bizflow-e2e.test",
                    phoneNumber: "+1-555-010-0001",
                    taxNumber: "TAX-E2E-ALPHA",
                    currency: "USD",
                    timeZone: "America/New_York");

                var alphaAdminMember = alphaOrg.AddMember(multiUser.Id, MemberRole.Admin);

                // Beta Logistics: Owner = multiUser, HQ branch auto-provisioned
                var betaOrg = Organization.Create(
                    name: "E2E Beta Logistics",
                    slug: BetaSlug,
                    businessType: BusinessType.Logistics,
                    ownerUserId: multiUser.Id,
                    email: "beta@bizflow-e2e.test",
                    phoneNumber: "+1-555-010-0002",
                    taxNumber: "TAX-E2E-BETA",
                    currency: "USD",
                    timeZone: "America/Chicago");

                using (currentOrgService.SetCurrentOrganization(alphaOrg.Id))
                {
                    await context.Organizations.AddAsync(alphaOrg, cancellationToken);
                    await context.SaveChangesAsync(cancellationToken);
                }

                using (currentOrgService.SetCurrentOrganization(betaOrg.Id))
                {
                    await context.Organizations.AddAsync(betaOrg, cancellationToken);
                    await context.SaveChangesAsync(cancellationToken);
                }

                var alphaHq = alphaOrg.Branches.First(b => b.IsMainBranch);
                var betaHq = betaOrg.Branches.First(b => b.IsMainBranch);
                var alphaOwner = alphaOrg.Members.First(m => m.UserId == singleUser.Id);
                var betaOwner = betaOrg.Members.First(m => m.UserId == multiUser.Id);

                manifest = new E2EManifest(
                    Version: "1.0",
                    Status: E2EManifestStatus.Pending,
                    Target: new E2ETargetIdentity(
                        DatabaseTargetGuard.ExpectedServerInstance,
                        DatabaseTargetGuard.ExpectedDatabaseName),
                    CreatedAtUtc: DateTime.UtcNow,
                    CommittedAtUtc: null,
                    EntityIds: new E2EManifestEntityIds(
                        UserIds: [zeroUser.Id, onboardUser.Id, singleUser.Id, multiUser.Id],
                        OrganizationIds: [alphaOrg.Id, betaOrg.Id],
                        BranchIds: [alphaHq.Id, betaHq.Id],
                        MemberIds: [alphaOwner.Id, alphaAdminMember.Id, betaOwner.Id],
                        RefreshTokenIds: []));

                // 4. Write pending manifest BEFORE committing database transaction
                await E2EManifestStore.WritePendingAsync(pendingPath, manifest, cancellationToken);

                // 5. Commit database transaction
                await tx.CommitAsync(cancellationToken);
            }
            catch
            {
                await tx.RollbackAsync(cancellationToken);
                throw;
            }
        });

        // 6. Atomically promote pending manifest to committed manifest
        try
        {
            beforeFinalCommitHook?.Invoke(manifest);
            await E2EManifestStore.CommitManifestAsync(pendingPath, committedPath, manifest, cancellationToken);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"AMBIGUOUS STATE / RECOVERY REQUIRED: Database transaction committed, but final manifest replacement failed. Pending manifest retained at '{pendingPath}'.",
                ex);
        }

        return manifest with { Status = E2EManifestStatus.Committed };
    }

    private static async Task<ApplicationUser> CreateUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string firstName,
        string lastName,
        string password)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = firstName,
            LastName = lastName,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            var errorCodes = string.Join(", ", result.Errors.Select(e => e.Code));
            throw new InvalidOperationException($"Failed to create E2E user '{email}'. Codes: {errorCodes}");
        }

        return user;
    }
}
