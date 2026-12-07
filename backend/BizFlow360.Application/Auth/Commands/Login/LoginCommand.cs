using FluentValidation;
using MediatR;

namespace BizFlow360.Application.Auth.Commands.Login;

public sealed record LoginCommand(
    string Email,
    string Password,
    string? IpAddress = null
) : IRequest<LoginResult>;

public sealed record LoginResult(
    bool RequiresOrganizationSelection,
    string? AccessToken,
    string? RefreshToken,
    DateTime? AccessTokenExpiresAtUtc,
    DateTime? RefreshTokenExpiresAtUtc,
    UserInfoDto User,
    OrganizationInfoDto? ActiveOrganization,
    IReadOnlyList<OrganizationMembershipDto> AvailableOrganizations
);

public sealed record UserInfoDto(
    string Id,
    string Email,
    string FullName,
    bool IsPlatformAdmin
);

public sealed record OrganizationInfoDto(
    Guid Id,
    string Name,
    string Slug,
    string Role
);

public sealed record OrganizationMembershipDto(
    Guid OrganizationId,
    string OrganizationName,
    string OrganizationSlug,
    string Role
);

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email address is required.")
            .EmailAddress().WithMessage("A valid email address is required.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.");
    }
}
