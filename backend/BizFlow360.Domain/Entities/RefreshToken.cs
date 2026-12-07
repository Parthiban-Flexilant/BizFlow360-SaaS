using BizFlow360.Domain.Common;
using BizFlow360.Domain.Events;

namespace BizFlow360.Domain.Entities;

/// <summary>
/// RefreshToken entity for maintaining long-lived user authentication sessions.
/// Features:
///  - Zero plaintext storage: only a cryptographically secure SHA-256 hash is persisted.
///  - Cryptographic entropy: pairs with high-entropy (>256-bit) randomly generated raw tokens.
///  - Token rotation: rotating a token revokes the old one and issues a linked child token in the same family.
///  - Reuse detection: presenting an already-revoked token flags theft and triggers family revocation.
///  - Strict user binding: tokens are strictly bound to UserId.
/// </summary>
public sealed class RefreshToken : AuditableEntity
{
    private RefreshToken() { } // EF Core

    public string UserId { get; private set; } = default!;
    public string TokenHash { get; private set; } = default!;
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime? RevokedAtUtc { get; private set; }
    public string? ReplacedByTokenHash { get; private set; }
    public string? CreatedByIp { get; private set; }
    public string? RevokedByIp { get; private set; }
    public Guid TokenFamily { get; private set; }
    public string? ReasonRevoked { get; private set; }

    // Convenience accessors
    public DateTime ExpiresAt => ExpiresAtUtc;
    public DateTime? RevokedAt => RevokedAtUtc;
    public Guid TokenFamilyId => TokenFamily;

    public bool IsRevoked => RevokedAtUtc.HasValue;

    public bool IsActive(DateTime utcNow) => !IsRevoked && !IsExpired(utcNow);

    public bool IsExpired(DateTime utcNow) => utcNow >= ExpiresAtUtc;

    public static RefreshToken Create(
        string userId,
        string tokenHash,
        DateTime expiresAtUtc,
        string? createdByIp = null,
        Guid? tokenFamily = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);

        var now = DateTime.UtcNow;
        if (expiresAtUtc <= now)
        {
            throw new BusinessRuleException(
                "InvalidTokenExpiration",
                "Refresh token expiration must be set in the future.");
        }

        var family = tokenFamily ?? Guid.NewGuid();

        var token = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId.Trim(),
            TokenHash = tokenHash.Trim(),
            ExpiresAtUtc = expiresAtUtc,
            CreatedByIp = createdByIp?.Trim(),
            TokenFamily = family,
            CreatedAtUtc = now,
            CreatedBy = userId.Trim()
        };

        token.AddDomainEvent(new RefreshTokenCreatedEvent(token.Id, token.UserId, token.TokenFamily, token.ExpiresAtUtc));

        return token;
    }

    public void Revoke(string? reason, string? ipAddress, DateTime utcNow, string? replacedByTokenHash = null)
    {
        if (IsRevoked)
        {
            throw new BusinessRuleException(
                "TokenAlreadyRevoked",
                "Refresh token has already been revoked.");
        }

        RevokedAtUtc = utcNow;
        RevokedByIp = ipAddress?.Trim();
        ReasonRevoked = string.IsNullOrWhiteSpace(reason) ? "Revoked" : reason.Trim();
        ReplacedByTokenHash = replacedByTokenHash?.Trim();
        SetUpdatedAt(UserId);

        AddDomainEvent(new RefreshTokenRevokedEvent(Id, UserId, TokenFamily, ReasonRevoked));
    }

    public RefreshToken Rotate(
        string newTokenHash,
        DateTime newExpiresAtUtc,
        string? ipAddress,
        DateTime utcNow,
        string? revocationReason = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(newTokenHash);

        if (IsRevoked)
        {
            AddDomainEvent(new RefreshTokenReuseDetectedEvent(Id, UserId, TokenFamily, ipAddress));
            throw new BusinessRuleException(
                "TokenReuseDetected",
                "Attempted to rotate an already revoked token. Potential token theft detected.");
        }

        if (IsExpired(utcNow))
        {
            throw new BusinessRuleException(
                "TokenExpired",
                "Cannot rotate an expired refresh token.");
        }

        // Revoke current token and record replacement
        var reason = string.IsNullOrWhiteSpace(revocationReason)
            ? "Replaced by token rotation"
            : revocationReason.Trim();
        Revoke(reason, ipAddress, utcNow, replacedByTokenHash: newTokenHash);

        // Create new token preserving the token family and user binding
        var newToken = Create(UserId, newTokenHash, newExpiresAtUtc, createdByIp: ipAddress, tokenFamily: TokenFamily);

        AddDomainEvent(new RefreshTokenRotatedEvent(Id, newToken.Id, UserId, TokenFamily));

        return newToken;
    }
}
