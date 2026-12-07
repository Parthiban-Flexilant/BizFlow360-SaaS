namespace BizFlow360.Domain.Enums;

/// <summary>Roles a user may hold within a Tenant.</summary>
public enum UserRole
{
    TenantAdmin = 1,
    Manager = 2,
    Staff = 3,
    ReadOnly = 4
}
