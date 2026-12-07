using System.Security.Cryptography;
using System.Text;
using BizFlow360.Application.Common.Interfaces;

namespace BizFlow360.Infrastructure.Services;

/// <summary>
/// Cryptographically secure implementation of refresh token generation, hashing, and verification.
/// Uses 64 bytes (512 bits) of CSPRNG entropy, SHA-256 one-way hashing, and constant-time comparisons.
/// </summary>
public sealed class RefreshTokenService : IRefreshTokenService
{
    private const int TokenEntropyBytes = 64; // 512 bits of cryptographically secure entropy

    public int RefreshTokenExpiryDays => 7;

    public string GenerateRefreshTokenString()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(TokenEntropyBytes);
        return Convert.ToBase64String(randomBytes)
            .Replace("+", "-")
            .Replace("/", "_")
            .TrimEnd('=');
    }

    public string HashToken(string rawToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawToken);
        var bytes = Encoding.UTF8.GetBytes(rawToken);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexStringLower(hash);
    }

    public bool VerifyTokenHash(string rawToken, string tokenHash)
    {
        if (string.IsNullOrWhiteSpace(rawToken) || string.IsNullOrWhiteSpace(tokenHash))
            return false;

        var computedHash = HashToken(rawToken);
        var computedBytes = Encoding.UTF8.GetBytes(computedHash);
        var targetBytes = Encoding.UTF8.GetBytes(tokenHash);

        return CryptographicOperations.FixedTimeEquals(computedBytes, targetBytes);
    }
}
