using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using MediatR;

namespace BizFlow360.Application.Auth.Commands.RevokeToken;

/// <summary>
/// Revokes a specific refresh token session or revokes all active sessions for a user upon global logout.
/// Enforces strict user ownership validation.
/// </summary>
public sealed class RevokeTokenCommandHandler : IRequestHandler<RevokeTokenCommand, RevokeTokenResult>
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IUnitOfWork _unitOfWork;

    public RevokeTokenCommandHandler(
        IRefreshTokenRepository refreshTokenRepository,
        IRefreshTokenService refreshTokenService,
        IUnitOfWork unitOfWork)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _refreshTokenService = refreshTokenService;
        _unitOfWork = unitOfWork;
    }

    public async Task<RevokeTokenResult> Handle(RevokeTokenCommand request, CancellationToken cancellationToken)
    {
        // Require authenticated CurrentUserId for all revocation requests
        if (string.IsNullOrWhiteSpace(request.CurrentUserId))
        {
            throw new UnauthorizedAccessException("Current user identifier is required for session revocation.");
        }

        var utcNow = DateTime.UtcNow;

        // Option A: Revoke all active sessions for the user (global logout)
        if (request.RevokeAllSessions)
        {
            var activeTokens = await _refreshTokenRepository.GetActiveByUserIdAsync(request.CurrentUserId, cancellationToken);
            foreach (var token in activeTokens)
            {
                token.Revoke(request.Reason ?? "Global logout", request.IpAddress, utcNow);
                _refreshTokenRepository.Update(token);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return new RevokeTokenResult(true, "All active sessions have been revoked.");
        }

        // Option B: Revoke specific presented refresh token
        if (string.IsNullOrWhiteSpace(request.RawRefreshToken))
        {
            return new RevokeTokenResult(true, "No token supplied to revoke.");
        }

        var tokenHash = _refreshTokenService.HashToken(request.RawRefreshToken);
        var tokenRecord = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash, cancellationToken);

        if (tokenRecord is null)
        {
            return new RevokeTokenResult(true, "Token revoked or not found.");
        }

        // Strict ownership validation: do not allow user A to revoke user B's token
        if (!string.Equals(tokenRecord.UserId, request.CurrentUserId, StringComparison.OrdinalIgnoreCase))
        {
            throw new ForbiddenException("You do not have permission to revoke this token.");
        }

        // Policy C: Revoke the presented token and the entire TokenFamily associated with it
        // so that all tokens from this browser session are terminated without affecting other sessions.
        var reason = request.Reason ?? "User logout";
        try
        {
            if (!tokenRecord.IsRevoked)
            {
                tokenRecord.Revoke(reason, request.IpAddress, utcNow);
                _refreshTokenRepository.Update(tokenRecord);
            }

            await _refreshTokenRepository.RevokeTokenFamilyAsync(
                tokenRecord.TokenFamily,
                reason,
                request.IpAddress,
                utcNow,
                cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyException)
        {
            // A concurrent refresh rotation may have committed while revoking; clear and re-revoke remaining active family tokens.
            _unitOfWork.Clear();
            await _refreshTokenRepository.RevokeTokenFamilyAsync(
                tokenRecord.TokenFamily,
                reason,
                request.IpAddress,
                DateTime.UtcNow,
                cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return new RevokeTokenResult(true, "Token revoked successfully.");
    }
}
