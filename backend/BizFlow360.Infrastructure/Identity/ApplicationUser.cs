using Microsoft.AspNetCore.Identity;

namespace BizFlow360.Infrastructure.Identity;

/// <summary>
/// Extends IdentityUser with BizFlow 360-specific profile fields.
/// Stored in the MySQL 'AspNetUsers' table via ASP.NET Core Identity + EF Core.
/// </summary>
public sealed class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = default!;
    public string LastName { get; set; } = default!;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }

    public string FullName => $"{FirstName} {LastName}".Trim();
}
