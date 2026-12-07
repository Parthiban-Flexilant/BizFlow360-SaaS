namespace BizFlow360.Application.Common.Models;

/// <summary>
/// Safe user DTO for application workflows. Excludes passwords, hashes, and internal security stamps.
/// </summary>
public sealed record UserDto(
    string Id,
    string FirstName,
    string LastName,
    string Email,
    bool IsActive,
    DateTime CreatedAtUtc
)
{
    public string FullName => $"{FirstName} {LastName}".Trim();
}
