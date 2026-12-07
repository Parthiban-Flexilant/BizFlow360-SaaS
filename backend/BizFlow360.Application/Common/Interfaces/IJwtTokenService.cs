namespace BizFlow360.Application.Common.Interfaces;

/// <summary>
/// Service abstraction for JWT generation and validation.
/// Implemented in Infrastructure; consumed by Application use cases.
/// </summary>
public interface IJwtTokenService
{
    /// <summary>
    /// Configured access token lifespan in minutes.
    /// </summary>
    int ExpiryMinutes { get; }

    /// <summary>
    /// Generates a signed JWT with strict claims for user identification, organization context, and role authorizations.
    /// </summary>
    string GenerateToken(
        string userId,
        string email,
        string name,
        Guid? organizationId,
        IEnumerable<string> roles,
        bool isPlatformAdmin = false,
        Guid? tenantId = null);

    /// <summary>
    /// Validates token integrity, lifetime, and signature. Returns user subject ID if valid.
    /// </summary>
    bool ValidateToken(string token, out string userId);

    /// <summary>
    /// Validates token integrity, lifetime, and signature. Returns validated ClaimsPrincipal if valid.
    /// </summary>
    bool ValidateToken(string token, out System.Security.Claims.ClaimsPrincipal? principal);
}
