using BizFlow360.Application.Common.Models;

namespace BizFlow360.Application.Common.Interfaces;

/// <summary>
/// Service abstraction for ASP.NET Identity user management.
/// Keeps the Application layer decoupled from ASP.NET Core Identity and EF Core types.
/// </summary>
public interface IIdentityService
{
    Task<(bool Succeeded, string? UserId, IEnumerable<string> Errors)> CreateUserAsync(
        string firstName,
        string lastName,
        string email,
        string password,
        CancellationToken cancellationToken = default);

    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);

    Task<(bool Succeeded, UserDto? User, bool IsLockedOut, bool IsInactive)> ValidateCredentialsAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default);

    Task<UserDto?> GetUserByIdAsync(string userId, CancellationToken cancellationToken = default);

    Task<UserDto?> GetUserByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, UserDto>> GetUsersByIdsAsync(IEnumerable<string> userIds, CancellationToken cancellationToken = default);

    Task<(bool Succeeded, IEnumerable<string> Errors)> ChangePasswordAsync(
        string userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetRolesAsync(string userId, CancellationToken cancellationToken = default);

    Task<bool> IsPlatformAdminAsync(string userId, CancellationToken cancellationToken = default);
}
