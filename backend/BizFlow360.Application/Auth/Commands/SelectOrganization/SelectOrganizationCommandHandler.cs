using BizFlow360.Application.Auth.Commands.Login;
using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using RefreshTokenEntity = BizFlow360.Domain.Entities.RefreshToken;
using BizFlow360.Domain.Enums;
using MediatR;

namespace BizFlow360.Application.Auth.Commands.SelectOrganization;

/// <summary>
/// Handles organization context selection for a multi-organization user,
/// validating that the user is an active member before issuing scoped tokens.
/// </summary>
public sealed class SelectOrganizationCommandHandler : IRequestHandler<SelectOrganizationCommand, SelectOrganizationResult>
{
    private readonly IIdentityService _identityService;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUnitOfWork _unitOfWork;

    public SelectOrganizationCommandHandler(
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

    public async Task<SelectOrganizationResult> Handle(SelectOrganizationCommand request, CancellationToken cancellationToken)
    {
        // 1. Validate user existence
        var user = await _identityService.GetUserByIdAsync(request.UserId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new UnauthorizedAccessException("User account is invalid or inactive.");
        }

        // 2. Validate current refresh token (required to preserve unified TokenFamily)
        if (string.IsNullOrWhiteSpace(request.CurrentRefreshToken))
        {
            throw new UnauthorizedAccessException("Current refresh token is required.");
        }

        var utcNow = DateTime.UtcNow;
        var currentTokenHash = _refreshTokenService.HashToken(request.CurrentRefreshToken);
        var currentToken = await _refreshTokenRepository.GetByTokenHashAsync(currentTokenHash, cancellationToken);

        if (currentToken is null)
        {
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");
        }

        // Validate token ownership BEFORE reuse detection so another user cannot revoke a victim's session family
        if (!string.Equals(currentToken.UserId, user.Id, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");
        }

        if (currentToken.IsRevoked)
        {
            await _refreshTokenRepository.RevokeTokenFamilyAsync(
                currentToken.TokenFamily,
                "Reuse of revoked refresh token detected during organization selection. Entire session family revoked.",
                request.IpAddress,
                utcNow,
                cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            throw new UnauthorizedAccessException(
                "Invalid or expired refresh token. Session terminated due to detected token reuse.");
        }

        if (currentToken.IsExpired(utcNow))
        {
            throw new UnauthorizedAccessException("Refresh token has expired. Please log in again.");
        }

        // 3. Validate membership in the requested organization (never trust client input)
        var membership = await _organizationRepository.GetMembershipAsync(request.OrganizationId, user.Id, cancellationToken);
        if (membership is null || !membership.IsActive)
        {
            throw new ForbiddenException("You do not have active access to the specified organization.");
        }

        var organization = membership.Organization;
        if (organization is null)
        {
            organization = await _organizationRepository.GetByIdAsync(request.OrganizationId, cancellationToken);
        }

        if (organization is null || organization.Status != OrganizationStatus.Active)
        {
            throw new ForbiddenException("The specified organization is not active.");
        }

        // 4. Resolve user roles and platform admin status
        var roles = await _identityService.GetRolesAsync(user.Id, cancellationToken);
        var isPlatformAdmin = await _identityService.IsPlatformAdminAsync(user.Id, cancellationToken);

        // 5. Generate scoped access token with organization_id claim
        var accessToken = _jwtTokenService.GenerateToken(
            userId: user.Id,
            email: user.Email,
            name: user.FullName,
            organizationId: organization.Id,
            roles: roles,
            isPlatformAdmin: isPlatformAdmin);

        var accessExpiryUtc = utcNow.AddMinutes(_jwtTokenService.ExpiryMinutes);

        // 6. Rotate current refresh token into a new organization-scoped token within the SAME TokenFamily
        var newRawRefreshToken = _refreshTokenService.GenerateRefreshTokenString();
        var newTokenHash = _refreshTokenService.HashToken(newRawRefreshToken);
        var refreshExpiryUtc = utcNow.AddDays(_refreshTokenService.RefreshTokenExpiryDays);
        var revocationReason = request.IsOrganizationSwitch ? "Switched organization" : "Organization selected";

        var newToken = currentToken.Rotate(
            newTokenHash,
            refreshExpiryUtc,
            request.IpAddress,
            utcNow,
            revocationReason);

        try
        {
            _refreshTokenRepository.Update(currentToken);
            await _refreshTokenRepository.AddAsync(newToken, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyException ex)
        {
            _unitOfWork.Clear();
            throw new UnauthorizedAccessException(
                "Organization selection failed due to a concurrent token rotation conflict.", ex);
        }

        var userInfo = new UserInfoDto(user.Id, user.Email, user.FullName, isPlatformAdmin);
        var orgInfo = new OrganizationInfoDto(organization.Id, organization.Name, organization.Slug, membership.Role.ToString());

        return new SelectOrganizationResult(
            AccessToken: accessToken,
            RefreshToken: newRawRefreshToken,
            AccessTokenExpiresAtUtc: accessExpiryUtc,
            RefreshTokenExpiresAtUtc: refreshExpiryUtc,
            User: userInfo,
            SelectedOrganization: orgInfo);
    }
}
