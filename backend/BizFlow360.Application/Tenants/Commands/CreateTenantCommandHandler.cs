using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities;
using MediatR;

namespace BizFlow360.Application.Tenants.Commands;

/// <summary>Handles the CreateTenantCommand: validates uniqueness, creates the aggregate, persists.</summary>
public sealed class CreateTenantCommandHandler : IRequestHandler<CreateTenantCommand, CreateTenantResult>
{
    private readonly ITenantRepository _tenantRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateTenantCommandHandler(ITenantRepository tenantRepository, IUnitOfWork unitOfWork)
    {
        _tenantRepository = tenantRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<CreateTenantResult> Handle(CreateTenantCommand request, CancellationToken cancellationToken)
    {
        // Business rule: subdomain must be unique across all tenants
        if (await _tenantRepository.SubdomainExistsAsync(request.Subdomain, cancellationToken))
            throw new ValidationException(
                new Dictionary<string, string[]>
                {
                    ["Subdomain"] = [$"The subdomain '{request.Subdomain}' is already in use."]
                });

        var tenant = Tenant.Create(request.Name, request.Subdomain, request.Plan);
        await _tenantRepository.AddAsync(tenant, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new CreateTenantResult(tenant.Id, tenant.Subdomain);
    }
}
