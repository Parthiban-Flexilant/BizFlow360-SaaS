using FluentValidation;
using MediatR;

namespace BizFlow360.Application.Auth.Commands.RevokeToken;

public sealed record RevokeTokenCommand(
    string? RawRefreshToken = null,
    string? Reason = null,
    string? IpAddress = null,
    bool RevokeAllSessions = false,
    string? CurrentUserId = null
) : IRequest<RevokeTokenResult>;

public sealed record RevokeTokenResult(
    bool Succeeded,
    string Message
);

public sealed class RevokeTokenCommandValidator : AbstractValidator<RevokeTokenCommand>
{
    public RevokeTokenCommandValidator()
    {
        RuleFor(x => x.CurrentUserId)
            .NotEmpty()
            .WithMessage("CurrentUserId is required for session revocation.");

        When(x => !x.RevokeAllSessions, () =>
        {
            RuleFor(x => x.RawRefreshToken)
                .NotEmpty().WithMessage("Refresh token is required when not revoking all sessions.");
        });
    }
}
