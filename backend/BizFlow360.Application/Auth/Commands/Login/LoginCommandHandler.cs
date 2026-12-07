using BizFlow360.Application.Common.Interfaces;
using RefreshTokenEntity = BizFlow360.Domain.Entities.RefreshToken;
using MediatR;

namespace BizFlow360.Application.Auth.Commands.Login;

/// <summary>
/// Authenticates users using ASP.NET Core Identity, evaluates organization context,
/// and mints JWT and refresh token sessions.
/// </summary>
public sealed class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResult>
{
    private readonly IIdentityService _identityService;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUnitOfWork _unitOfWork;

    public LoginCommandHandler(
        IIdentityService identityService,
        IOrganizationRepository organizationRepository,
        IJwtTokenService jwtTokenService,
        IRefreshTokenService refreshTokenService,
        IRefreshTokenRepository refreshTokenRepository,
        IUnitOfWork unitOfWork)
    {
        _identityService = identityService;
        _organizationRepository = organizationRepository;
        _jwtTokenService = jwtTokenService;
        _refreshTokenService = refreshTokenService;
        _refreshTokenRepository = refreshTokenRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<LoginResult> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        // 1. Authenticate credentials via Identity
        var (succeeded, user, isLockedOut, isInactive) = await _identityService.ValidateCredentialsAsync(
            normalizedEmail,
            request.Password,
            cancellationToken);

        // Generic authentication failure message (do not reveal account state or existence)
        if (!succeeded || user is null || isInactive || isLockedOut)
        {
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        // 2. Resolve trusted roles and platform-admin privileges
        var roles = await _identityService.GetRolesAsync(user.Id, cancellationToken);
        var isPlatformAdmin = await _identityService.IsPlatformAdminAsync(user.Id, cancellationToken);

        var userInfo = new UserInfoDto(user.Id, user.Email, user.FullName, isPlatformAdmin);

        // 3. Resolve active organization memberships from persistent storage
        var memberships = await _organizationRepository.GetUserMembershipsAsync(user.Id, cancellationToken);
        var availableOrgs = memberships
            .Select(m => new OrganizationMembershipDto(
                m.OrganizationId,
                m.Organization?.Name ?? "Organization",
                m.Organization?.Slug ?? string.Empty,
                m.Role.ToString()))
            .ToList()
            .AsReadOnly();

        // 4. Multi-organization handling & tenant scoping:
        // - Multiple active orgs: requires explicit selection, issues unscoped token (organization_id = null)
        // - Single active org: automatically scoped to that organization (organization_id = memberships[0].OrganizationId)
        // - Zero active orgs: requires onboarding, issues unscoped token (organization_id = null)
        var requiresOrgSelection = memberships.Count > 1;
        Guid? activeOrgId = memberships.Count == 1 ? memberships[0].OrganizationId : null;
        OrganizationInfoDto? activeOrgInfo = null;

        if (memberships.Count == 1)
        {
            var singleMember = memberships[0];
            activeOrgInfo = new OrganizationInfoDto(
                singleMember.OrganizationId,
                singleMember.Organization?.Name ?? "Organization",
                singleMember.Organization?.Slug ?? string.Empty,
                singleMember.Role.ToString());
        }

        // 5. Mint JWT access token (scoped strictly when activeOrgId has value; unscoped when null)
        var accessToken = _jwtTokenService.GenerateToken(
            userId: user.Id,
            email: user.Email,
            name: user.FullName,
            organizationId: activeOrgId,
            roles: roles,
            isPlatformAdmin: isPlatformAdmin);

        var accessExpiryUtc = DateTime.UtcNow.AddMinutes(_jwtTokenService.ExpiryMinutes);

        // 6. Generate and persist refresh token (SHA-256 hash stored; raw token returned only in response)
        var rawRefreshToken = _refreshTokenService.GenerateRefreshTokenString();
        var tokenHash = _refreshTokenService.HashToken(rawRefreshToken);
        var refreshExpiryUtc = DateTime.UtcNow.AddDays(_refreshTokenService.RefreshTokenExpiryDays);

        var refreshToken = RefreshTokenEntity.Create(
            userId: user.Id,
            tokenHash: tokenHash,
            expiresAtUtc: refreshExpiryUtc,
            createdByIp: request.IpAddress);

        await _refreshTokenRepository.AddAsync(refreshToken, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new LoginResult(
            RequiresOrganizationSelection: requiresOrgSelection,
            AccessToken: accessToken,
            RefreshToken: rawRefreshToken,
            AccessTokenExpiresAtUtc: accessExpiryUtc,
            RefreshTokenExpiresAtUtc: refreshExpiryUtc,
            User: userInfo,
            ActiveOrganization: activeOrgInfo,
            AvailableOrganizations: availableOrgs);
    }
}
