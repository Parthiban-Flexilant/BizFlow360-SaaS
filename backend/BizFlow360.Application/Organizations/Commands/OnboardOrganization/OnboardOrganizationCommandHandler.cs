using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities;
using MediatR;

namespace BizFlow360.Application.Organizations.Commands.OnboardOrganization;

/// <summary>
/// Onboards a new Organization aggregate root. Atomically provisions the organization,
/// initial Headquarters branch, and registers the requesting user as the organization Owner.
/// </summary>
public sealed class OnboardOrganizationCommandHandler : IRequestHandler<OnboardOrganizationCommand, OnboardOrganizationResult>
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IIdentityService _identityService;
    private readonly ICurrentOrganizationService _currentOrgService;
    private readonly IUnitOfWork _unitOfWork;

    public OnboardOrganizationCommandHandler(
        IOrganizationRepository organizationRepository,
        IIdentityService identityService,
        ICurrentOrganizationService currentOrgService,
        IUnitOfWork unitOfWork)
    {
        _organizationRepository = organizationRepository;
        _identityService = identityService;
        _currentOrgService = currentOrgService;
        _unitOfWork = unitOfWork;
    }

    public async Task<OnboardOrganizationResult> Handle(OnboardOrganizationCommand request, CancellationToken cancellationToken)
    {
        // 1. Verify user exists
        var user = await _identityService.GetUserByIdAsync(request.UserId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new NotFoundException("User", request.UserId);
        }

        var normalizedSlug = request.Slug.Trim().ToLowerInvariant();

        // 2. Validate slug uniqueness across all organizations
        if (await _organizationRepository.SlugExistsAsync(normalizedSlug, cancellationToken))
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["Slug"] = [$"An organization with the slug '{normalizedSlug}' already exists."]
            });
        }

        // 3. Create Organization aggregate (domain factory atomically provisions Owner membership and Headquarters branch)
        var organization = Organization.Create(
            name: request.Name,
            slug: normalizedSlug,
            businessType: request.BusinessType,
            ownerUserId: user.Id,
            email: request.Email,
            phoneNumber: request.PhoneNumber,
            taxNumber: request.TaxNumber,
            currency: request.Currency,
            timeZone: request.TimeZone);

        // 4. Enforce atomic persistence within ambient organization scope to respect tenant boundary invariants
        using (_currentOrgService.SetCurrentOrganization(organization.Id))
        {
            await _organizationRepository.AddAsync(organization, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var mainBranch = organization.Branches.First(b => b.IsMainBranch);
        var ownerMembership = organization.Members.First(m => m.UserId == user.Id);

        return new OnboardOrganizationResult(
            OrganizationId: organization.Id,
            Name: organization.Name,
            Slug: organization.Slug,
            MainBranchId: mainBranch.Id,
            OwnerMembershipId: ownerMembership.Id);
    }
}
