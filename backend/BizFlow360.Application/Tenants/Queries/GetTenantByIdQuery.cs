using BizFlow360.Domain.Enums;
using MediatR;

namespace BizFlow360.Application.Tenants.Queries;

// ─── Query ─────────────────────────────────────────────────────────────────

/// <summary>Use case: fetch a single Tenant by Id.</summary>
public sealed record GetTenantByIdQuery(Guid TenantId) : IRequest<TenantDto?>;

// ─── DTO ───────────────────────────────────────────────────────────────────

public sealed record TenantDto(
    Guid Id,
    string Name,
    string Subdomain,
    TenantStatus Status,
    SubscriptionPlan Plan,
    DateTime CreatedAt,
    DateTime? SubscriptionExpiresAt
);
