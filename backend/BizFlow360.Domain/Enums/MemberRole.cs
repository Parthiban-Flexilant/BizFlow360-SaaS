namespace BizFlow360.Domain.Enums;

/// <summary>
/// Functional role of a member within an Organization tenant.
/// </summary>
public enum MemberRole
{
    Owner = 1,
    Admin = 2,
    Manager = 3,
    Staff = 4,
    Technician = 5,
    Viewer = 6
}
