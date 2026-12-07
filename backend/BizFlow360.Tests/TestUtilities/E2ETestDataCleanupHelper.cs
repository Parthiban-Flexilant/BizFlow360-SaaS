using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Infrastructure.Identity;
using BizFlow360.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BizFlow360.Tests.TestUtilities;

public sealed record E2ECleanupResult(
    int DeletedRefreshTokens,
    int DeletedBranches,
    int DeletedMembers,
    int DeletedOrganizations,
    int DeletedUsers);

/// <summary>
/// Explicitly invoked exact-ID cleanup helper.
/// Requires an explicit manifest, explicit confirmation flag, exact live target verification,
/// pre-delete exact-ID existence & reference checks, and FK-safe bottom-up deletion.
/// </summary>
public static class E2ETestDataCleanupHelper
{
    public static async Task<E2ECleanupResult> CleanupByManifestAsync(
        IServiceProvider services,
        E2EManifest manifest,
        bool confirmCleanup,
        IDatabaseTargetVerifier? targetVerifier = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(manifest);

        if (!confirmCleanup)
        {
            throw new InvalidOperationException(
                "ABORT: Explicit confirmation (confirmCleanup: true) is required before executing cleanup.");
        }

        // Verify manifest target identity before touching database
        DatabaseTargetGuard.EnsureExactIdentity(
            manifest.Target?.ServerInstance,
            manifest.Target?.DatabaseName);

        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var currentOrgService = scope.ServiceProvider.GetRequiredService<ICurrentOrganizationService>();

        var verifier = targetVerifier ?? new SqlDatabaseTargetVerifier();
        await DatabaseTargetGuard.EnsureExactLiveTargetAsync(context, verifier, cancellationToken);

        var ids = manifest.EntityIds;

        // 1. Verify every record exists by exact ID and check for unexpected references
        var refreshTokens = await context.RefreshTokens
            .Where(r => ids.RefreshTokenIds.Contains(r.Id))
            .ToListAsync(cancellationToken);

        if (refreshTokens.Count != ids.RefreshTokenIds.Count)
        {
            throw new InvalidOperationException(
                "ABORT: One or more RefreshToken IDs in the manifest were not found.");
        }

        var branches = await context.Branches
            .IgnoreQueryFilters()
            .Where(b => ids.BranchIds.Contains(b.Id))
            .ToListAsync(cancellationToken);

        if (branches.Count != ids.BranchIds.Count)
        {
            throw new InvalidOperationException(
                "ABORT: One or more Branch IDs in the manifest were not found.");
        }

        var members = await context.OrganizationMembers
            .IgnoreQueryFilters()
            .Where(m => ids.MemberIds.Contains(m.Id))
            .ToListAsync(cancellationToken);

        if (members.Count != ids.MemberIds.Count)
        {
            throw new InvalidOperationException(
                "ABORT: One or more OrganizationMember IDs in the manifest were not found.");
        }

        var organizations = await context.Organizations
            .IgnoreQueryFilters()
            .Where(o => ids.OrganizationIds.Contains(o.Id))
            .ToListAsync(cancellationToken);

        if (organizations.Count != ids.OrganizationIds.Count)
        {
            throw new InvalidOperationException(
                "ABORT: One or more Organization IDs in the manifest were not found.");
        }

        var users = await userManager.Users
            .Where(u => ids.UserIds.Contains(u.Id))
            .ToListAsync(cancellationToken);

        if (users.Count != ids.UserIds.Count)
        {
            throw new InvalidOperationException(
                "ABORT: One or more User IDs in the manifest were not found.");
        }

        // Guard against unexpected non-manifest child records referencing manifest organizations/users
        var extraBranchExists = await context.Branches
            .IgnoreQueryFilters()
            .AnyAsync(b => ids.OrganizationIds.Contains(b.OrganizationId) && !ids.BranchIds.Contains(b.Id), cancellationToken);

        var extraMemberExists = await context.OrganizationMembers
            .IgnoreQueryFilters()
            .AnyAsync(m => (ids.OrganizationIds.Contains(m.OrganizationId) || ids.UserIds.Contains(m.UserId))
                           && !ids.MemberIds.Contains(m.Id), cancellationToken);

        var extraTokenExists = await context.RefreshTokens
            .AnyAsync(r => ids.UserIds.Contains(r.UserId) && !ids.RefreshTokenIds.Contains(r.Id), cancellationToken);

        if (extraBranchExists || extraMemberExists || extraTokenExists)
        {
            throw new InvalidOperationException(
                "ABORT: Unexpected non-manifest child records reference the target E2E entities. Capture or verify all IDs before cleanup.");
        }

        // 2. Execute FK-safe bottom-up deletion inside a single transaction
        //    Wrapped in CreateExecutionStrategy() to support SqlServerRetryingExecutionStrategy.
        var strategy = context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                if (refreshTokens.Count > 0)
                {
                    context.RefreshTokens.RemoveRange(refreshTokens);
                    await context.SaveChangesAsync(cancellationToken);
                }

                foreach (var branchGroup in branches.GroupBy(b => b.OrganizationId))
                {
                    using (currentOrgService.SetCurrentOrganization(branchGroup.Key))
                    {
                        context.Branches.RemoveRange(branchGroup);
                        await context.SaveChangesAsync(cancellationToken);
                    }
                }

                foreach (var memberGroup in members.GroupBy(m => m.OrganizationId))
                {
                    using (currentOrgService.SetCurrentOrganization(memberGroup.Key))
                    {
                        context.OrganizationMembers.RemoveRange(memberGroup);
                        await context.SaveChangesAsync(cancellationToken);
                    }
                }

                if (organizations.Count > 0)
                {
                    context.Organizations.RemoveRange(organizations);
                    await context.SaveChangesAsync(cancellationToken);
                }

                foreach (var user in users)
                {
                    var deleteResult = await userManager.DeleteAsync(user);
                    if (!deleteResult.Succeeded)
                    {
                        throw new InvalidOperationException($"Failed to delete E2E user '{user.Id}'.");
                    }
                }

                await tx.CommitAsync(cancellationToken);
            }
            catch
            {
                await tx.RollbackAsync(cancellationToken);
                throw;
            }
        });

        return new E2ECleanupResult(
            DeletedRefreshTokens: refreshTokens.Count,
            DeletedBranches: branches.Count,
            DeletedMembers: members.Count,
            DeletedOrganizations: organizations.Count,
            DeletedUsers: users.Count);
    }
}
