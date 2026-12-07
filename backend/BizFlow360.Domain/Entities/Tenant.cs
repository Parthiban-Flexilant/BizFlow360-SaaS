using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;
using BizFlow360.Domain.Events;

namespace BizFlow360.Domain.Entities;

/// <summary>
/// The Tenant aggregate root — represents a single subscribing organisation.
/// Inherits from AuditableEntity with CreatedAtUtc and UpdatedAtUtc.
/// </summary>
public sealed class Tenant : AuditableEntity
{
    private Tenant() { } // EF Core

    public string Name { get; private set; } = default!;
    public string Subdomain { get; private set; } = default!;
    public TenantStatus Status { get; private set; }
    public SubscriptionPlan Plan { get; private set; }
    public DateTime? SubscriptionExpiresAt { get; private set; }

    // Navigation
    public ICollection<TenantUser> TenantUsers { get; private set; } = [];

    public static Tenant Create(string name, string subdomain, SubscriptionPlan plan)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(subdomain);

        var tenant = new Tenant
        {
            Name = name.Trim(),
            Subdomain = subdomain.ToLowerInvariant().Trim(),
            Status = TenantStatus.PendingSetup,
            Plan = plan
        };

        tenant.AddDomainEvent(new TenantCreatedEvent(tenant.Id, tenant.Name, tenant.Subdomain));
        return tenant;
    }

    public void Activate()
    {
        Status = TenantStatus.Active;
        SetUpdatedAt();
    }

    public void Suspend(string reason)
    {
        if (Status == TenantStatus.Cancelled)
            throw new BusinessRuleException("TenantSuspension", "A cancelled tenant cannot be suspended.");

        Status = TenantStatus.Suspended;
        AddDomainEvent(new TenantSuspendedEvent(Id, reason));
        SetUpdatedAt();
    }

    public void Reactivate()
    {
        if (Status != TenantStatus.Suspended)
            throw new BusinessRuleException("TenantReactivation", "Only suspended tenants can be reactivated.");

        Status = TenantStatus.Active;
        SetUpdatedAt();
    }

    public void UpdatePlan(SubscriptionPlan plan, DateTime expiresAt)
    {
        Plan = plan;
        SubscriptionExpiresAt = expiresAt;
        SetUpdatedAt();
    }

    public void Rename(string newName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(newName);
        Name = newName.Trim();
        SetUpdatedAt();
    }
}
