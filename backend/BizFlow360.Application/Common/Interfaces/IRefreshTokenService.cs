namespace BizFlow360.Application.Common.Interfaces;

/// <summary>
/// Service abstraction for secure refresh token generation, hashing, and verification.
/// </summary>
public interface IRefreshTokenService
{
    /// <summary>
    /// Default refresh token lifespan in days.
    /// </summary>
    int RefreshTokenExpiryDays { get; }

    /// <summary>
    /// Generates a cryptographically secure random refresh token string (512 bits / 64 bytes of entropy).
    /// </summary>
    string GenerateRefreshTokenString();

    /// <summary>
    /// Computes a cryptographically secure SHA-256 hash of the raw token for safe database storage and lookup.
    /// </summary>
    string HashToken(string rawToken);

    /// <summary>
    /// Securely verifies a raw token against a stored token hash in constant time.
    /// </summary>
    bool VerifyTokenHash(string rawToken, string tokenHash);
}
