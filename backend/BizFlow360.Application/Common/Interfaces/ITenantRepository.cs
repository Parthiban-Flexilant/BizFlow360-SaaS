using BizFlow360.Domain.Entities;

namespace BizFlow360.Application.Common.Interfaces;

/// <summary>Tenant-specific repository with subdomain lookup support.</summary>
public interface ITenantRepository : IRepository<Tenant>
{
    Task<Tenant?> GetBySubdomainAsync(string subdomain, CancellationToken cancellationToken = default);
    Task<bool> SubdomainExistsAsync(string subdomain, CancellationToken cancellationToken = default);
}
