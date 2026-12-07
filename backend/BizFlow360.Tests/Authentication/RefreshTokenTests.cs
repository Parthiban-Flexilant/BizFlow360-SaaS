using System.Security.Cryptography;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Events;
using BizFlow360.Infrastructure.Persistence;
using BizFlow360.Infrastructure.Persistence.Repositories;
using BizFlow360.Infrastructure.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BizFlow360.Tests.Authentication;

public class RefreshTokenTests
{
    private readonly RefreshTokenService _tokenService = new();

    private static ApplicationDbContext CreateInMemoryDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new ApplicationDbContext(options);
    }

    [Fact]
    public void GenerateRefreshTokenString_GeneratesCryptographicallySecureToken_WithHighEntropy()
    {
        // Act
        var token1 = _tokenService.GenerateRefreshTokenString();
        var token2 = _tokenService.GenerateRefreshTokenString();

        // Assert
        token1.Should().NotBeNullOrWhiteSpace();
        token2.Should().NotBeNullOrWhiteSpace();
        token1.Should().NotBe(token2);
        token1.Length.Should().BeGreaterThanOrEqualTo(64); // 64 bytes base64url encoded is ~86 chars (512 bits)
    }

    [Fact]
    public void GenerateRefreshTokenString_GeneratesUniqueTokens_AcrossLargeBatch()
    {
        // Act
        var tokens = Enumerable.Range(0, 100)
            .Select(_ => _tokenService.GenerateRefreshTokenString())
            .ToHashSet();

        // Assert: All 100 tokens must be completely distinct
        tokens.Count.Should().Be(100);
    }

    [Fact]
    public void HashToken_ProducesConsistentSha256HexHash()
    {
        // Arrange
        var rawToken = _tokenService.GenerateRefreshTokenString();

        // Act
        var hash1 = _tokenService.HashToken(rawToken);
        var hash2 = _tokenService.HashToken(rawToken);

        // Assert
        hash1.Should().NotBeNullOrWhiteSpace();
        hash1.Length.Should().Be(64); // SHA-256 in hex is exactly 64 characters
        hash1.Should().Be(hash2);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void HashToken_WithEmptyOrWhitespace_ThrowsArgumentException(string? invalidToken)
    {
        // Act
        var act = () => _tokenService.HashToken(invalidToken!);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void VerifyTokenHash_WithMatchingToken_ReturnsTrue_AndMismatch_ReturnsFalse()
    {
        // Arrange
        var rawToken = _tokenService.GenerateRefreshTokenString();
        var correctHash = _tokenService.HashToken(rawToken);
        var differentToken = _tokenService.GenerateRefreshTokenString();

        // Act & Assert
        _tokenService.VerifyTokenHash(rawToken, correctHash).Should().BeTrue();
        _tokenService.VerifyTokenHash(differentToken, correctHash).Should().BeFalse();
        _tokenService.VerifyTokenHash("", correctHash).Should().BeFalse();
        _tokenService.VerifyTokenHash(rawToken, "").Should().BeFalse();
    }

    [Fact]
    public void RefreshToken_Create_WithValidParameters_InitializesCorrectly()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var rawToken = _tokenService.GenerateRefreshTokenString();
        var tokenHash = _tokenService.HashToken(rawToken);
        var expiresAt = DateTime.UtcNow.AddDays(7);
        var ip = "192.168.1.100";

        // Act
        var token = RefreshToken.Create(userId, tokenHash, expiresAt, createdByIp: ip);

        // Assert
        token.Id.Should().NotBeEmpty();
        token.UserId.Should().Be(userId);
        token.TokenHash.Should().Be(tokenHash);
        token.ExpiresAtUtc.Should().Be(expiresAt);
        token.CreatedByIp.Should().Be(ip);
        token.TokenFamily.Should().NotBeEmpty();
        token.IsRevoked.Should().BeFalse();
        token.IsActive(DateTime.UtcNow).Should().BeTrue();
        token.IsExpired(DateTime.UtcNow).Should().BeFalse();

        // Verify Domain Event
        token.DomainEvents.Should().ContainSingle(e => e is RefreshTokenCreatedEvent);
    }

    [Fact]
    public void RefreshToken_Create_WithPastOrCurrentExpiration_ThrowsBusinessRuleException()
    {
        // Arrange
        var userId = "user-123";
        var tokenHash = "dummy-hash";
        var pastExpiration = DateTime.UtcNow.AddSeconds(-10);

        // Act
        var act = () => RefreshToken.Create(userId, tokenHash, pastExpiration);

        // Assert
        act.Should().Throw<BusinessRuleException>()
            .WithMessage("*must be set in the future*");
    }

    [Fact]
    public void RefreshToken_IsActive_WhenNotExpiredAndNotRevoked_ReturnsTrue()
    {
        // Arrange
        var token = RefreshToken.Create("u1", "hash1", DateTime.UtcNow.AddHours(2));

        // Act & Assert
        token.IsActive(DateTime.UtcNow).Should().BeTrue();
        token.IsExpired(DateTime.UtcNow).Should().BeFalse();
    }

    [Fact]
    public void RefreshToken_IsActive_WhenExpired_ReturnsFalse()
    {
        // Arrange
        var expiry = DateTime.UtcNow.AddHours(1);
        var token = RefreshToken.Create("u1", "hash1", expiry);
        var checkTime = expiry.AddMinutes(5);

        // Act & Assert
        token.IsActive(checkTime).Should().BeFalse();
        token.IsExpired(checkTime).Should().BeTrue();
    }

    [Fact]
    public void RefreshToken_Revoke_MarksTokenRevoked_AndEmitsDomainEvent()
    {
        // Arrange
        var token = RefreshToken.Create("u1", "hash1", DateTime.UtcNow.AddDays(1));
        var revokeTime = DateTime.UtcNow;

        // Act
        token.Revoke("User logged out", "10.0.0.1", revokeTime);

        // Assert
        token.IsRevoked.Should().BeTrue();
        token.RevokedAtUtc.Should().Be(revokeTime);
        token.RevokedByIp.Should().Be("10.0.0.1");
        token.ReasonRevoked.Should().Be("User logged out");
        token.IsActive(DateTime.UtcNow).Should().BeFalse();

        token.DomainEvents.Should().Contain(e => e is RefreshTokenRevokedEvent);
    }

    [Fact]
    public void RefreshToken_Revoke_WhenAlreadyRevoked_ThrowsBusinessRuleException()
    {
        // Arrange
        var token = RefreshToken.Create("u1", "hash1", DateTime.UtcNow.AddDays(1));
        token.Revoke("First revocation", "10.0.0.1", DateTime.UtcNow);

        // Act
        var act = () => token.Revoke("Second revocation attempt", "10.0.0.1", DateTime.UtcNow);

        // Assert
        act.Should().Throw<BusinessRuleException>()
            .WithMessage("*already been revoked*");
    }

    [Fact]
    public void RefreshToken_Rotate_WhenActive_RevokesOldToken_AndReturnsNewTokenInSameFamily()
    {
        // Arrange
        var userId = "u1";
        var oldHash = "hash-old";
        var token = RefreshToken.Create(userId, oldHash, DateTime.UtcNow.AddDays(7), createdByIp: "127.0.0.1");
        var originalFamily = token.TokenFamily;

        var newHash = "hash-new";
        var newExpires = DateTime.UtcNow.AddDays(7);
        var rotateTime = DateTime.UtcNow;

        // Act
        var newToken = token.Rotate(newHash, newExpires, "127.0.0.2", rotateTime);

        // Assert Old Token
        token.IsRevoked.Should().BeTrue();
        token.RevokedAtUtc.Should().Be(rotateTime);
        token.ReplacedByTokenHash.Should().Be(newHash);
        token.IsActive(DateTime.UtcNow).Should().BeFalse();

        // Assert New Token
        newToken.Should().NotBeNull();
        newToken.Id.Should().NotBe(token.Id);
        newToken.UserId.Should().Be(userId);
        newToken.TokenHash.Should().Be(newHash);
        newToken.TokenFamily.Should().Be(originalFamily);
        newToken.CreatedByIp.Should().Be("127.0.0.2");
        newToken.IsActive(DateTime.UtcNow).Should().BeTrue();

        // Verify Domain Events
        token.DomainEvents.Should().Contain(e => e is RefreshTokenRotatedEvent);
    }

    [Fact]
    public void RefreshToken_Rotate_WhenAlreadyRevoked_ThrowsBusinessRuleException_AndRaisesReuseDetectedEvent()
    {
        // Arrange: A token that has already been rotated/revoked
        var token = RefreshToken.Create("u1", "hash-1", DateTime.UtcNow.AddDays(7));
        token.Revoke("Previously rotated", "127.0.0.1", DateTime.UtcNow);

        // Act: Attempt to rotate the already revoked token (Replay Attack)
        var act = () => token.Rotate("hash-tamper", DateTime.UtcNow.AddDays(7), "attacker-ip", DateTime.UtcNow);

        // Assert
        act.Should().Throw<BusinessRuleException>()
            .WithMessage("*Potential token theft detected*");

        token.DomainEvents.Should().Contain(e => e is RefreshTokenReuseDetectedEvent);
    }

    [Fact]
    public void RefreshToken_Rotate_WhenExpired_ThrowsBusinessRuleException()
    {
        // Arrange
        var expiry = DateTime.UtcNow.AddMinutes(5);
        var token = RefreshToken.Create("u1", "hash-1", expiry);
        var checkTime = expiry.AddMinutes(10); // Attempt rotation after expiration

        // Act
        var act = () => token.Rotate("hash-new", checkTime.AddDays(7), "127.0.0.1", checkTime);

        // Assert
        act.Should().Throw<BusinessRuleException>()
            .WithMessage("*Cannot rotate an expired refresh token*");
    }

    [Fact]
    public async Task RefreshTokenRepository_GetByTokenHashAsync_RetrievesMatchingToken()
    {
        // Arrange
        using var context = CreateInMemoryDbContext("Test_GetByHash");
        var repository = new RefreshTokenRepository(context);

        var tokenHash = _tokenService.HashToken(_tokenService.GenerateRefreshTokenString());
        var token = RefreshToken.Create("user-xyz", tokenHash, DateTime.UtcNow.AddDays(3));

        await repository.AddAsync(token);
        await context.SaveChangesAsync();

        // Act
        var retrieved = await repository.GetByTokenHashAsync(tokenHash);

        // Assert
        retrieved.Should().NotBeNull();
        retrieved!.Id.Should().Be(token.Id);
        retrieved.UserId.Should().Be("user-xyz");
    }

    [Fact]
    public async Task RefreshTokenRepository_RevokeTokenFamilyAsync_RevokesAllTokensInFamily()
    {
        // Arrange: 3 tokens in the same family (e.g. sequence of rotations)
        using var context = CreateInMemoryDbContext("Test_RevokeFamily");
        var repository = new RefreshTokenRepository(context);

        var familyId = Guid.NewGuid();
        var token1 = RefreshToken.Create("user-1", "hash-f1", DateTime.UtcNow.AddDays(1), tokenFamily: familyId);
        var token2 = RefreshToken.Create("user-1", "hash-f2", DateTime.UtcNow.AddDays(2), tokenFamily: familyId);
        var token3 = RefreshToken.Create("user-1", "hash-f3", DateTime.UtcNow.AddDays(3), tokenFamily: familyId);

        // token1 was already revoked during first rotation
        token1.Revoke("Rotated to token2", "127.0.0.1", DateTime.UtcNow, "hash-f2");

        await repository.AddAsync(token1);
        await repository.AddAsync(token2);
        await repository.AddAsync(token3);
        await context.SaveChangesAsync();

        // Act: Reuse detected -> Revoke entire family
        var revokeTime = DateTime.UtcNow;
        await repository.RevokeTokenFamilyAsync(familyId, "Token reuse detected", "threat-ip", revokeTime);
        await context.SaveChangesAsync();

        // Assert: All tokens in family must now be revoked
        var familyTokens = await repository.GetByFamilyIdAsync(familyId);
        familyTokens.Should().HaveCount(3);
        familyTokens.Should().OnlyContain(t => t.IsRevoked);
    }

    [Fact]
    public async Task RefreshTokenRepository_GetActiveByUserIdAsync_ReturnsOnlyActiveTokensForUser()
    {
        // Arrange
        using var context = CreateInMemoryDbContext("Test_GetActiveByUserId");
        var repository = new RefreshTokenRepository(context);
        var targetUser = "user-active-test";
        var otherUser = "user-other";

        // Active token for target user
        var activeToken = RefreshToken.Create(targetUser, "active-hash", DateTime.UtcNow.AddDays(1));
        // Revoked token for target user
        var revokedToken = RefreshToken.Create(targetUser, "revoked-hash", DateTime.UtcNow.AddDays(1));
        revokedToken.Revoke("Manual revoke", "127.0.0.1", DateTime.UtcNow);
        // Expired token for target user
        var expiredToken = RefreshToken.Create(targetUser, "expired-hash", DateTime.UtcNow.AddMilliseconds(50));
        await Task.Delay(100);
        // Active token for OTHER user
        var otherUserToken = RefreshToken.Create(otherUser, "other-hash", DateTime.UtcNow.AddDays(1));

        await repository.AddAsync(activeToken);
        await repository.AddAsync(revokedToken);
        await repository.AddAsync(expiredToken);
        await repository.AddAsync(otherUserToken);
        await context.SaveChangesAsync();

        // Act
        var activeTokens = await repository.GetActiveByUserIdAsync(targetUser);

        // Assert
        activeTokens.Should().ContainSingle();
        activeTokens.First().TokenHash.Should().Be("active-hash");
    }

    [Fact]
    public void RefreshToken_UserOwnership_ValidatesTokenBelongsToExpectedUser()
    {
        // Arrange
        var legitimateUser = "user-alice";
        var attackerUser = "user-eve";
        var token = RefreshToken.Create(legitimateUser, "secure-hash", DateTime.UtcNow.AddDays(1));

        // Act & Assert
        token.UserId.Should().Be(legitimateUser);
        (token.UserId == attackerUser).Should().BeFalse();
    }

    [Fact]
    public void RefreshTokenConfiguration_ModelBuilder_HasUniqueTokenHashIndex()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "Test_ModelConfig")
            .Options;
        using var context = new ApplicationDbContext(options);

        // Act
        var entityType = context.Model.FindEntityType(typeof(RefreshToken));

        // Assert
        entityType.Should().NotBeNull();
        var hashIndex = entityType!.GetIndexes().FirstOrDefault(i => i.Properties.Any(p => p.Name == nameof(RefreshToken.TokenHash)));
        hashIndex.Should().NotBeNull();
        hashIndex!.IsUnique.Should().BeTrue();
    }

    [Fact]
    public void RefreshTokenConfiguration_RevokedAtUtc_IsConfiguredAsConcurrencyToken()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "Test_ConcurrencyTokenConfig")
            .Options;
        using var context = new ApplicationDbContext(options);

        // Act
        var entityType = context.Model.FindEntityType(typeof(RefreshToken));

        // Assert
        entityType.Should().NotBeNull();
        var revokedAtProp = entityType!.FindProperty(nameof(RefreshToken.RevokedAtUtc));
        revokedAtProp.Should().NotBeNull();
        revokedAtProp!.IsConcurrencyToken.Should().BeTrue();
    }
}
