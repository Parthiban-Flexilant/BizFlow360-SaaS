using FluentValidation;
using MediatR;

namespace BizFlow360.Application.Auth.Commands.RefreshToken;

/// <summary>
/// Client-facing payload for refreshing authentication tokens.
/// Optionally includes an OrganizationId hint to preserve the active organization scope.
/// </summary>
public sealed record RefreshTokenRequest(
    string RefreshToken,
    Guid? OrganizationId = null
);

/// <summary>
/// Application command to rotate a refresh token and mint fresh session credentials.
/// OrganizationId is an untrusted selection hint, validated strictly on the server against active memberships.
/// </summary>
public sealed record RefreshTokenCommand(
    string RawRefreshToken,
    string? IpAddress = null,
    Guid? OrganizationId = null
) : IRequest<RefreshTokenResult>;

public sealed record RefreshTokenResult(
    string AccessToken,
    string RefreshToken,
    DateTime AccessTokenExpiresAtUtc,
    DateTime RefreshTokenExpiresAtUtc
);

public sealed class RefreshTokenRequestValidator : AbstractValidator<RefreshTokenRequest>
{
    public RefreshTokenRequestValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty().WithMessage("Refresh token is required.");
    }
}

public sealed class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.RawRefreshToken)
            .NotEmpty().WithMessage("Refresh token is required.");
    }
}
