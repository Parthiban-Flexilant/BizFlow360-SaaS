using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Application.Common.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Infrastructure.Identity;

/// <summary>
/// Implements IIdentityService using ASP.NET Core Identity's UserManager and SignInManager.
/// </summary>
public sealed class IdentityService : IIdentityService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public IdentityService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    public async Task<(bool Succeeded, string? UserId, IEnumerable<string> Errors)> CreateUserAsync(
        string firstName,
        string lastName,
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = new ApplicationUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            FirstName = firstName.Trim(),
            LastName = lastName.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, password);
        if (result.Succeeded)
        {
            return (true, user.Id, []);
        }

        return (false, null, result.Errors.Select(e => e.Description));
    }

    public async Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        var normalized = email.Trim().ToUpperInvariant();
        return await _userManager.Users.AnyAsync(u => u.NormalizedEmail == normalized, cancellationToken);
    }

    public async Task<(bool Succeeded, UserDto? User, bool IsLockedOut, bool IsInactive)> ValidateCredentialsAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalized);
        if (user is null)
        {
            return (false, null, false, false);
        }

        if (!user.IsActive)
        {
            return (false, null, false, true);
        }

        var result = await _signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            user.LastLoginAt = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);

            var userDto = new UserDto(user.Id, user.FirstName, user.LastName, user.Email!, user.IsActive, user.CreatedAt);
            return (true, userDto, false, false);
        }

        return (false, null, result.IsLockedOut, false);
    }

    public async Task<UserDto?> GetUserByIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId)) return null;
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return null;

        return new UserDto(user.Id, user.FirstName, user.LastName, user.Email!, user.IsActive, user.CreatedAt);
    }

    public async Task<UserDto?> GetUserByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email)) return null;
        var user = await _userManager.FindByEmailAsync(email.Trim().ToLowerInvariant());
        if (user is null) return null;

        return new UserDto(user.Id, user.FirstName, user.LastName, user.Email!, user.IsActive, user.CreatedAt);
    }

    public async Task<IReadOnlyDictionary<string, UserDto>> GetUsersByIdsAsync(IEnumerable<string> userIds, CancellationToken cancellationToken = default)
    {
        var ids = userIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<string, UserDto>();

        var users = await _userManager.Users
            .AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .ToListAsync(cancellationToken);

        return users.ToDictionary(
            u => u.Id,
            u => new UserDto(u.Id, u.FirstName, u.LastName, u.Email!, u.IsActive, u.CreatedAt));
    }

    public async Task<(bool Succeeded, IEnumerable<string> Errors)> ChangePasswordAsync(
        string userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return (false, ["User account not found."]);

        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (result.Succeeded) return (true, []);

        return (false, result.Errors.Select(e => e.Description));
    }

    public async Task<IReadOnlyList<string>> GetRolesAsync(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId)) return [];
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return [];

        var roles = await _userManager.GetRolesAsync(user);
        return roles.ToList().AsReadOnly();
    }

    public async Task<bool> IsPlatformAdminAsync(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId)) return false;
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return false;

        var roles = await _userManager.GetRolesAsync(user);
        if (roles.Contains("PlatformAdmin") || roles.Contains("SuperAdmin"))
        {
            return true;
        }

        var claims = await _userManager.GetClaimsAsync(user);
        return claims.Any(c => c.Type == "is_platform_admin" && c.Value == "true");
    }
}
