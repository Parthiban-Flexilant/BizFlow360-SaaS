namespace BizFlow360.Domain.Enums;

/// <summary>Lifecycle status of a Tenant account.</summary>
public enum TenantStatus
{
    Active = 1,
    Suspended = 2,
    Cancelled = 3,
    PendingSetup = 4
}
