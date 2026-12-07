namespace BizFlow360.Domain.Enums;

/// <summary>
/// Lifecycle status of an Organization tenant account.
/// </summary>
public enum OrganizationStatus
{
    PendingVerification = 0,
    Active = 1,
    Suspended = 2,
    Inactive = 3,
    Terminated = 4
}
