using BizFlow360.Application.Auth.Commands.RevokeToken;
using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities;
using FluentAssertions;
using Moq;
using Xunit;

namespace BizFlow360.Tests.Security;

/// <summary>
/// Security tests proving refresh token ownership validation and ensuring that
/// session revocation is strictly bounded to the authenticated user.
/// </summary>
public class TokenOwnershipSecurityTests
{
    private readonly Mock<IRefreshTokenRepository> _refreshTokenRepositoryMock = new();
    private readonly Mock<IRefreshTokenService> _refreshTokenServiceMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly RevokeTokenCommandHandler _handler;

    public TokenOwnershipSecurityTests()
    {
        _handler = new RevokeTokenCommandHandler(
            _refreshTokenRepositoryMock.Object,
            _refreshTokenServiceMock.Object,
            _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task RevokeToken_WithMissingCurrentUserId_ThrowsUnauthorizedAccessException()
    {
        // Arrange: CurrentUserId is null
        var command = new RevokeTokenCommand(
            RawRefreshToken: "some-raw-token",
            CurrentUserId: null);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*Current user identifier is required*");

        // Verify validator also rejects null CurrentUserId
        var validator = new RevokeTokenCommandValidator();
        var validationResult = validator.Validate(command);
        validationResult.IsValid.Should().BeFalse();
        validationResult.Errors.Should().Contain(e => e.PropertyName == nameof(RevokeTokenCommand.CurrentUserId));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task RevokeToken_WithEmptyCurrentUserId_ThrowsUnauthorizedAccessException(string emptyUserId)
    {
        // Arrange: CurrentUserId is empty or whitespace
        var command = new RevokeTokenCommand(
            RawRefreshToken: "some-raw-token",
            CurrentUserId: emptyUserId);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*Current user identifier is required*");

        // Verify validator rejects empty CurrentUserId
        var validator = new RevokeTokenCommandValidator();
        var validationResult = validator.Validate(command);
        validationResult.IsValid.Should().BeFalse();
        validationResult.Errors.Should().Contain(e => e.PropertyName == nameof(RevokeTokenCommand.CurrentUserId));
    }

    [Fact]
    public async Task RevokeToken_WhenUserAAttemptsToRevokeUserBToken_ThrowsForbiddenException()
    {
        // Arrange
        const string userA = "user-attacker-a";
        const string userB = "user-victim-b";
        const string rawToken = "user-b-raw-refresh-token";
        const string tokenHash = "user-b-token-hash";

        var victimToken = RefreshToken.Create(userB, tokenHash, DateTime.UtcNow.AddDays(7));

        _refreshTokenServiceMock.Setup(s => s.HashToken(rawToken)).Returns(tokenHash);
        _refreshTokenRepositoryMock.Setup(r => r.GetByTokenHashAsync(tokenHash, It.IsAny<CancellationToken>()))
            .ReturnsAsync(victimToken);

        var command = new RevokeTokenCommand(
            RawRefreshToken: rawToken,
            CurrentUserId: userA);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert: Ownership mismatch rejected
        await act.Should().ThrowAsync<ForbiddenException>()
            .WithMessage("*You do not have permission to revoke this token*");

        victimToken.IsRevoked.Should().BeFalse("Victim's token must not be modified or revoked");
        _refreshTokenRepositoryMock.Verify(r => r.Update(It.IsAny<RefreshToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RevokeToken_WhenUserARevokesTheirOwnToken_SucceedsAndMarksRevoked()
    {
        // Arrange
        const string userA = "user-legitimate-a";
        const string rawToken = "user-a-raw-refresh-token";
        const string tokenHash = "user-a-token-hash";

        var userToken = RefreshToken.Create(userA, tokenHash, DateTime.UtcNow.AddDays(7));

        _refreshTokenServiceMock.Setup(s => s.HashToken(rawToken)).Returns(tokenHash);
        _refreshTokenRepositoryMock.Setup(r => r.GetByTokenHashAsync(tokenHash, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userToken);

        var command = new RevokeTokenCommand(
            RawRefreshToken: rawToken,
            Reason: "User signed out",
            IpAddress: "192.168.1.10",
            CurrentUserId: userA);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Succeeded.Should().BeTrue();
        result.Message.Should().Be("Token revoked successfully.");
        userToken.IsRevoked.Should().BeTrue();
        userToken.ReasonRevoked.Should().Be("User signed out");
        userToken.RevokedByIp.Should().Be("192.168.1.10");

        _refreshTokenRepositoryMock.Verify(r => r.Update(userToken), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RevokeAllSessions_AffectsOnlyAuthenticatedUserTokens()
    {
        // Arrange
        const string userA = "user-alice";
        const string userB = "user-bob";

        var aliceToken1 = RefreshToken.Create(userA, "alice-hash-1", DateTime.UtcNow.AddDays(5));
        var aliceToken2 = RefreshToken.Create(userA, "alice-hash-2", DateTime.UtcNow.AddDays(5));
        var bobToken = RefreshToken.Create(userB, "bob-hash-1", DateTime.UtcNow.AddDays(5));

        // Repository returns only userA's active tokens when queried for userA
        _refreshTokenRepositoryMock.Setup(r => r.GetActiveByUserIdAsync(userA, It.IsAny<CancellationToken>()))
            .ReturnsAsync([aliceToken1, aliceToken2]);

        _refreshTokenRepositoryMock.Setup(r => r.GetActiveByUserIdAsync(userB, It.IsAny<CancellationToken>()))
            .ReturnsAsync([bobToken]);

        var command = new RevokeTokenCommand(
            RevokeAllSessions: true,
            Reason: "Alice global logout",
            IpAddress: "10.0.0.1",
            CurrentUserId: userA);

        // Act: Alice revokes all sessions
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Succeeded.Should().BeTrue();
        result.Message.Should().Be("All active sessions have been revoked.");

        // Alice's tokens are revoked
        aliceToken1.IsRevoked.Should().BeTrue();
        aliceToken2.IsRevoked.Should().BeTrue();
        _refreshTokenRepositoryMock.Verify(r => r.Update(aliceToken1), Times.Once);
        _refreshTokenRepositoryMock.Verify(r => r.Update(aliceToken2), Times.Once);

        // Bob's tokens are completely untouched
        bobToken.IsRevoked.Should().BeFalse();
        _refreshTokenRepositoryMock.Verify(r => r.Update(bobToken), Times.Never);
        _refreshTokenRepositoryMock.Verify(r => r.GetActiveByUserIdAsync(userB, It.IsAny<CancellationToken>()), Times.Never);

        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
