using BizFlow360.Application.Auth.Commands.Login;
using BizFlow360.Application.Common.Interfaces;
using MediatR;

namespace BizFlow360.Application.Organizations.Queries.GetUserOrganizations;

/// <summary>
/// Query to retrieve all active organization memberships for an authenticated user.
/// </summary>
public sealed record GetUserOrganizationsQuery(
    string UserId
) : IRequest<IReadOnlyList<OrganizationMembershipDto>>;

public sealed class GetUserOrganizationsQueryHandler : IRequestHandler<GetUserOrganizationsQuery, IReadOnlyList<OrganizationMembershipDto>>
{
    private readonly IOrganizationRepository _organizationRepository;

    public GetUserOrganizationsQueryHandler(IOrganizationRepository organizationRepository)
    {
        _organizationRepository = organizationRepository;
    }

    public async Task<IReadOnlyList<OrganizationMembershipDto>> Handle(
        GetUserOrganizationsQuery request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
        {
            return Array.Empty<OrganizationMembershipDto>();
        }

        var memberships = await _organizationRepository.GetUserMembershipsAsync(request.UserId, cancellationToken);

        return memberships
            .Select(m => new OrganizationMembershipDto(
                m.OrganizationId,
                m.Organization?.Name ?? "Organization",
                m.Organization?.Slug ?? string.Empty,
                m.Role.ToString()))
            .ToList()
            .AsReadOnly();
    }
}
