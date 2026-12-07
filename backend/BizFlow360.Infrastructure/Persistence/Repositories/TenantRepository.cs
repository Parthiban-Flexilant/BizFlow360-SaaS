using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities;
using BizFlow360.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Infrastructure.Persistence.Repositories;

/// <summary>Tenant-specific repository with subdomain lookup.</summary>
public sealed class TenantRepository : Repository<Tenant>, ITenantRepository
{
    public TenantRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Tenant?> GetBySubdomainAsync(string subdomain, CancellationToken cancellationToken = default) =>
        await DbSet.FirstOrDefaultAsync(t => t.Subdomain == subdomain.ToLowerInvariant(), cancellationToken);

    public async Task<bool> SubdomainExistsAsync(string subdomain, CancellationToken cancellationToken = default) =>
        await DbSet.AnyAsync(t => t.Subdomain == subdomain.ToLowerInvariant(), cancellationToken);
}
