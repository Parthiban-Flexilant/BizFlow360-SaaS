using BizFlow360.Domain.Enums;
using FluentValidation;
using MediatR;

namespace BizFlow360.Application.Tenants.Commands;

// ─── Command ───────────────────────────────────────────────────────────────

/// <summary>Use case: provision a new Tenant.</summary>
public sealed record CreateTenantCommand(
    string Name,
    string Subdomain,
    SubscriptionPlan Plan
) : IRequest<CreateTenantResult>;

// ─── Result ────────────────────────────────────────────────────────────────

public sealed record CreateTenantResult(Guid TenantId, string Subdomain);

// ─── Validator ─────────────────────────────────────────────────────────────

public sealed class CreateTenantCommandValidator : AbstractValidator<CreateTenantCommand>
{
    public CreateTenantCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tenant name is required.")
            .MaximumLength(100).WithMessage("Tenant name must not exceed 100 characters.");

        RuleFor(x => x.Subdomain)
            .NotEmpty().WithMessage("Subdomain is required.")
            .MaximumLength(50).WithMessage("Subdomain must not exceed 50 characters.")
            .Matches("^[a-z0-9-]+$").WithMessage("Subdomain may only contain lowercase letters, numbers, and hyphens.");
    }
}
