using BizFlow360.Domain.Entities;

namespace BizFlow360.Application.Common.Interfaces;

/// <summary>
/// Repository abstraction for Organization aggregate persistence and multi-organization queries.
/// </summary>
public interface IOrganizationRepository : IRepository<Organization>
{
    Task<Organization?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrganizationMember>> GetUserMembershipsAsync(string userId, CancellationToken cancellationToken = default);
    Task<OrganizationMember?> GetMembershipAsync(Guid organizationId, string userId, CancellationToken cancellationToken = default);
    Task<Organization?> GetOrganizationWithDetailsAsync(Guid organizationId, CancellationToken cancellationToken = default);
}
