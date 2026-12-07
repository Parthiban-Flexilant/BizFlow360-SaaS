using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Enums;
using MediatR;

namespace BizFlow360.Application.Auth.Commands.RefreshToken;

/// <summary>
/// Handles refresh token rotation, validating token status, detecting reuse attacks,
/// revoking compromised token families, and minting fresh access and refresh token credentials.
/// </summary>
public sealed class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, RefreshTokenResult>
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IIdentityService _identityService;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IUnitOfWork _unitOfWork;

    public RefreshTokenCommandHandler(
        IRefreshTokenRepository refreshTokenRepository,
        IRefreshTokenService refreshTokenService,
        IIdentityService identityService,
        IOrganizationRepository organizationRepository,
        IJwtTokenService jwtTokenService,
        IUnitOfWork unitOfWork)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _refreshTokenService = refreshTokenService;
        _identityService = identityService;
        _organizationRepository = organizationRepository;
        _jwtTokenService = jwtTokenService;
        _unitOfWork = unitOfWork;
    }

    public async Task<RefreshTokenResult> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        // 1. Hash the incoming raw token to look up its record
        var tokenHash = _refreshTokenService.HashToken(request.RawRefreshToken);
        var token = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash, cancellationToken);

        if (token is null)
        {
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");
        }

        var utcNow = DateTime.UtcNow;

        // 2. Token Reuse Detection:
        // If an already-revoked or rotated token is presented, trigger family revocation immediately and persist
        if (token.IsRevoked)
        {
            await _refreshTokenRepository.RevokeTokenFamilyAsync(
                token.TokenFamily,
                "Reuse of revoked refresh token detected. Entire session family revoked.",
                request.IpAddress,
                utcNow,
                cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            throw new UnauthorizedAccessException(
                "Invalid or expired refresh token. Session terminated due to detected token reuse.");
        }

        // 3. Expiration Check
        if (token.IsExpired(utcNow))
        {
            throw new UnauthorizedAccessException("Refresh token has expired. Please log in again.");
        }

        // 4. Validate user status
        var user = await _identityService.GetUserByIdAsync(token.UserId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new UnauthorizedAccessException("User account is inactive or not found.");
        }

        // 5. Resolve and validate organization context BEFORE issuing or persisting credentials
        var memberships = await _organizationRepository.GetUserMembershipsAsync(user.Id, cancellationToken)
            ?? (IReadOnlyList<BizFlow360.Domain.Entities.OrganizationMember>)Array.Empty<BizFlow360.Domain.Entities.OrganizationMember>();

        Guid? activeOrgId = null;

        if (request.OrganizationId.HasValue && request.OrganizationId.Value != Guid.Empty)
        {
            // Case A: OrganizationId hint is supplied.
            // Never trust client input blindly — strictly validate membership and organization status.
            var membership = await _organizationRepository.GetMembershipAsync(request.OrganizationId.Value, user.Id, cancellationToken);
            if (membership is null || !membership.IsActive)
            {
                throw new ForbiddenException("You do not have active access to the specified organization.");
            }

            var organization = membership.Organization ?? await _organizationRepository.GetByIdAsync(request.OrganizationId.Value, cancellationToken);
            if (organization is null || organization.Status != OrganizationStatus.Active)
            {
                throw new ForbiddenException("The specified organization is not active.");
            }

            activeOrgId = organization.Id;
        }
        else
        {
            // Case B: OrganizationId hint is omitted.
            // If user has exactly one active organization, preserve single-tenant scoping automatically.
            // If zero or multiple active organizations exist, issue an unscoped access token.
            activeOrgId = memberships.Count == 1 ? memberships[0].OrganizationId : null;
        }

        // 6. Generate new cryptographically secure raw refresh token and hash
        var newRawRefreshToken = _refreshTokenService.GenerateRefreshTokenString();
        var newTokenHash = _refreshTokenService.HashToken(newRawRefreshToken);
        var newRefreshExpiryUtc = utcNow.AddDays(_refreshTokenService.RefreshTokenExpiryDays);

        // 7. Rotate token (domain method revokes the old token with ReplacedByTokenHash and creates new token in same family)
        var newToken = token.Rotate(newTokenHash, newRefreshExpiryUtc, request.IpAddress, utcNow);

        try
        {
            _refreshTokenRepository.Update(token);
            await _refreshTokenRepository.AddAsync(newToken, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyException ex)
        {
            // Concurrency conflict: another request already rotated this token concurrently.
            // Clear change tracker so poisoned entries do not linger in the persistence context.
            _unitOfWork.Clear();

            // Strictly deny credential issuance to the losing request.
            throw new UnauthorizedAccessException(
                "Refresh token rotation failed due to a concurrent conflict. The token may have already been rotated.", ex);
        }

        // 8. Resolve user roles and platform admin status for new access token
        var roles = await _identityService.GetRolesAsync(user.Id, cancellationToken);
        var isPlatformAdmin = await _identityService.IsPlatformAdminAsync(user.Id, cancellationToken);

        var newAccessToken = _jwtTokenService.GenerateToken(
            userId: user.Id,
            email: user.Email,
            name: user.FullName,
            organizationId: activeOrgId,
            roles: roles,
            isPlatformAdmin: isPlatformAdmin);

        var newAccessExpiryUtc = utcNow.AddMinutes(_jwtTokenService.ExpiryMinutes);

        return new RefreshTokenResult(
            AccessToken: newAccessToken,
            RefreshToken: newRawRefreshToken,
            AccessTokenExpiresAtUtc: newAccessExpiryUtc,
            RefreshTokenExpiresAtUtc: newRefreshExpiryUtc);
    }
}
