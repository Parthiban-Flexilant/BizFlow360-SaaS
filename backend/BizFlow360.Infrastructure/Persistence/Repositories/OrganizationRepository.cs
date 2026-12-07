using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of IOrganizationRepository.
/// Supports multi-organization queries with query-filter bypass for pre-authentication lookups.
/// </summary>
public sealed class OrganizationRepository : Repository<Organization>, IOrganizationRepository
{
    public OrganizationRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Organization?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(slug)) return null;
        var normalized = slug.Trim().ToLowerInvariant();
        return await DbSet.FirstOrDefaultAsync(o => o.Slug == normalized, cancellationToken);
    }

    public async Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(slug)) return false;
        var normalized = slug.Trim().ToLowerInvariant();
        return await DbSet.AnyAsync(o => o.Slug == normalized, cancellationToken);
    }

    public async Task<IReadOnlyList<OrganizationMember>> GetUserMembershipsAsync(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId)) return [];
        return await Context.OrganizationMembers
            .IgnoreQueryFilters()
            .Include(m => m.Organization)
            .Where(m => m.UserId == userId && m.IsActive)
            .ToListAsync(cancellationToken);
    }

    public async Task<OrganizationMember?> GetMembershipAsync(Guid organizationId, string userId, CancellationToken cancellationToken = default)
    {
        if (organizationId == Guid.Empty || string.IsNullOrWhiteSpace(userId)) return null;
        return await Context.OrganizationMembers
            .IgnoreQueryFilters()
            .Include(m => m.Organization)
            .FirstOrDefaultAsync(m => m.OrganizationId == organizationId && m.UserId == userId && m.IsActive, cancellationToken);
    }

    public async Task<Organization?> GetOrganizationWithDetailsAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        if (organizationId == Guid.Empty) return null;
        return await DbSet
            .Include(o => o.Members)
            .Include(o => o.Branches)
            .FirstOrDefaultAsync(o => o.Id == organizationId, cancellationToken);
    }
}
