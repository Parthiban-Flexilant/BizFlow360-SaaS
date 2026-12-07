using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Application.Tenants.Queries;
using MediatR;

namespace BizFlow360.Application.Tenants.Queries;

/// <summary>Handles GetTenantByIdQuery: fetches and projects a Tenant to a DTO.</summary>
public sealed class GetTenantByIdQueryHandler : IRequestHandler<GetTenantByIdQuery, TenantDto?>
{
    private readonly ITenantRepository _tenantRepository;

    public GetTenantByIdQueryHandler(ITenantRepository tenantRepository) =>
        _tenantRepository = tenantRepository;

    public async Task<TenantDto?> Handle(GetTenantByIdQuery request, CancellationToken cancellationToken)
    {
        var tenant = await _tenantRepository.GetByIdAsync(request.TenantId, cancellationToken);

        if (tenant is null) return null;

        return new TenantDto(
            tenant.Id,
            tenant.Name,
            tenant.Subdomain,
            tenant.Status,
            tenant.Plan,
            tenant.CreatedAt,
            tenant.SubscriptionExpiresAt
        );
    }
}
