using BizFlow360.Domain.Enums;
using FluentValidation;
using MediatR;

namespace BizFlow360.Application.Organizations.Commands.OnboardOrganization;

/// <summary>
/// Client-facing payload for onboarding a new organization.
/// Intentionally omits UserId and roles — the authenticated caller automatically becomes the Owner.
/// </summary>
public sealed record OnboardOrganizationRequest(
    string Name,
    string Slug,
    BusinessType BusinessType,
    string? Email = null,
    string? PhoneNumber = null,
    string? TaxNumber = null,
    string Currency = "USD",
    string TimeZone = "UTC"
);

public sealed record OnboardOrganizationCommand(
    string UserId,
    string Name,
    string Slug,
    BusinessType BusinessType,
    string? Email = null,
    string? PhoneNumber = null,
    string? TaxNumber = null,
    string Currency = "USD",
    string TimeZone = "UTC"
) : IRequest<OnboardOrganizationResult>;

public sealed record OnboardOrganizationResult(
    Guid OrganizationId,
    string Name,
    string Slug,
    Guid MainBranchId,
    Guid OwnerMembershipId
);

public sealed class OnboardOrganizationRequestValidator : AbstractValidator<OnboardOrganizationRequest>
{
    public OnboardOrganizationRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Organization name is required.")
            .MaximumLength(100).WithMessage("Organization name must not exceed 100 characters.");

        RuleFor(x => x.Slug)
            .NotEmpty().WithMessage("Slug is required.")
            .MaximumLength(50).WithMessage("Slug must not exceed 50 characters.")
            .Matches("^[a-z0-9-]+$").WithMessage("Slug may only contain lowercase alphanumeric characters and hyphens.");

        RuleFor(x => x.Currency)
            .NotEmpty().WithMessage("Currency is required.")
            .Length(3).WithMessage("Currency must be a 3-letter ISO code.");
    }
}

public sealed class OnboardOrganizationCommandValidator : AbstractValidator<OnboardOrganizationCommand>
{
    public OnboardOrganizationCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("UserId is required.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Organization name is required.")
            .MaximumLength(100).WithMessage("Organization name must not exceed 100 characters.");

        RuleFor(x => x.Slug)
            .NotEmpty().WithMessage("Slug is required.")
            .MaximumLength(50).WithMessage("Slug must not exceed 50 characters.")
            .Matches("^[a-z0-9-]+$").WithMessage("Slug may only contain lowercase alphanumeric characters and hyphens.");

        RuleFor(x => x.Currency)
            .NotEmpty().WithMessage("Currency is required.")
            .Length(3).WithMessage("Currency must be a 3-letter ISO code.");
    }
}
