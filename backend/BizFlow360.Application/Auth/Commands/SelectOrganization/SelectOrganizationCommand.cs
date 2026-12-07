using BizFlow360.Application.Auth.Commands.Login;
using FluentValidation;
using MediatR;

namespace BizFlow360.Application.Auth.Commands.SelectOrganization;

/// <summary>
/// Client-facing payload for selecting an organization.
/// Intentionally does NOT contain UserId or roles — prevents arbitrary user impersonation.
/// In Phase 5, UserId is derived exclusively from the authenticated ClaimsPrincipal by the API controller.
/// </summary>
public sealed record SelectOrganizationRequest(
    Guid OrganizationId,
    string CurrentRefreshToken
);

/// <summary>
/// Internal application command to select an active organization context.
/// UserId must be supplied exclusively by trusted server-side authentication context (ClaimsPrincipal).
/// </summary>
public sealed record SelectOrganizationCommand(
    string UserId,
    Guid OrganizationId,
    string CurrentRefreshToken,
    string? IpAddress = null,
    bool IsOrganizationSwitch = false
) : IRequest<SelectOrganizationResult>;

public sealed record SelectOrganizationResult(
    string AccessToken,
    string RefreshToken,
    DateTime AccessTokenExpiresAtUtc,
    DateTime RefreshTokenExpiresAtUtc,
    UserInfoDto User,
    OrganizationInfoDto SelectedOrganization
);

public sealed class SelectOrganizationRequestValidator : AbstractValidator<SelectOrganizationRequest>
{
    public SelectOrganizationRequestValidator()
    {
        RuleFor(x => x.OrganizationId)
            .NotEmpty().WithMessage("OrganizationId is required.");

        RuleFor(x => x.CurrentRefreshToken)
            .NotEmpty().WithMessage("CurrentRefreshToken is required.");
    }
}

public sealed class SelectOrganizationCommandValidator : AbstractValidator<SelectOrganizationCommand>
{
    public SelectOrganizationCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("UserId is required.");

        RuleFor(x => x.OrganizationId)
            .NotEmpty().WithMessage("OrganizationId is required.");

        RuleFor(x => x.CurrentRefreshToken)
            .NotEmpty().WithMessage("CurrentRefreshToken is required.");
    }
}
