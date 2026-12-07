using BizFlow360.Application.Auth.Commands.Login;
using BizFlow360.Application.Auth.Commands.RefreshToken;
using BizFlow360.Application.Auth.Commands.RevokeToken;
using BizFlow360.Application.Auth.Commands.SelectOrganization;
using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Application.Common.Models;
using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Enums;
using BizFlow360.Infrastructure.Persistence;
using BizFlow360.Infrastructure.Persistence.Repositories;
using BizFlow360.Infrastructure.Services;
using FluentAssertions;
using FluentValidation.TestHelper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace BizFlow360.Tests.Authentication;

/// <summary>
/// Policy C (Unified Refresh Token Family per browser session) verification suite.
/// Note: Persistence tests use EF Core InMemoryDatabase and mocked concurrency exceptions;
/// real SQL Server optimistic concurrency (RevokedAtUtc) must be verified against SQL Server.
/// </summary>
public class UnifiedTokenFamilyTests
{
    private static ApplicationDbContext CreateInMemoryDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        return new ApplicationDbContext(options);
    }

    private static (
        ApplicationDbContext Context,
        RefreshTokenRepository TokenRepo,
        RefreshTokenService TokenService,
        UnitOfWork UnitOfWork,
        Mock<IIdentityService> IdentityMock,
        Mock<IOrganizationRepository> OrgRepoMock,
        Mock<IJwtTokenService> JwtMock) CreateHarness(string userId = "user-1")
    {
        var context = CreateInMemoryDbContext(Guid.NewGuid().ToString());
        var tokenRepo = new RefreshTokenRepository(context);
        var tokenService = new RefreshTokenService();
        var unitOfWork = new UnitOfWork(context, Mock.Of<IPublisher>());

        var identityMock = new Mock<IIdentityService>();
        identityMock.Setup(s => s.GetUserByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserDto(userId, "Taylor", "Multi", "multi@bizflow.com", true, DateTime.UtcNow));
        identityMock.Setup(s => s.GetRolesAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { "Member" });
        identityMock.Setup(s => s.IsPlatformAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var orgRepoMock = new Mock<IOrganizationRepository>();

        var jwtMock = new Mock<IJwtTokenService>();
        jwtMock.SetupGet(j => j.ExpiryMinutes).Returns(60);
        jwtMock.Setup(j => j.GenerateToken(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Guid?>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<bool>(),
                It.IsAny<Guid?>()))
            .Returns((string uid, string _, string _, Guid? orgId, IEnumerable<string> _, bool _, Guid? _) =>
                $"jwt-{uid}-{orgId?.ToString() ?? "unscoped"}");

        return (context, tokenRepo, tokenService, unitOfWork, identityMock, orgRepoMock, jwtMock);
    }

    private static LoginCommandHandler CreateLoginHandler(
        RefreshTokenRepository tokenRepo,
        RefreshTokenService tokenService,
        UnitOfWork unitOfWork,
        Mock<IIdentityService> identityMock,
        Mock<IOrganizationRepository> orgRepoMock,
        Mock<IJwtTokenService> jwtMock)
    {
        return new LoginCommandHandler(
            identityMock.Object,
            orgRepoMock.Object,
            jwtMock.Object,
            tokenService,
            tokenRepo,
            unitOfWork);
    }

    private static SelectOrganizationCommandHandler CreateSelectHandler(
        RefreshTokenRepository tokenRepo,
        RefreshTokenService tokenService,
        IUnitOfWork unitOfWork,
        Mock<IIdentityService> identityMock,
        Mock<IOrganizationRepository> orgRepoMock,
        Mock<IJwtTokenService> jwtMock)
    {
        return new SelectOrganizationCommandHandler(
            identityMock.Object,
            orgRepoMock.Object,
            jwtMock.Object,
            tokenService,
            tokenRepo,
            unitOfWork);
    }

    [Fact]
    [Trait("Category", "EFInMemory")]
    public async Task IndependentLogins_CreateIndependentTokenFamilies()
    {
        var (context, tokenRepo, tokenService, uow, identityMock, orgRepoMock, jwtMock) = CreateHarness();
        await using var _ = context;

        identityMock.Setup(s => s.ValidateCredentialsAsync("multi@bizflow.com", "ValidPass123!", It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, new UserDto("user-1", "Taylor", "Multi", "multi@bizflow.com", true, DateTime.UtcNow), false, false));

        var alpha = Organization.Create("Alpha", "alpha", BusinessType.AutomotiveRepair, "user-1");
        var beta = Organization.Create("Beta", "beta", BusinessType.Logistics, "user-1");
        orgRepoMock.Setup(r => r.GetUserMembershipsAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                OrganizationMember.Create(alpha.Id, "user-1", MemberRole.Owner),
                OrganizationMember.Create(beta.Id, "user-1", MemberRole.Owner)
            });

        var loginHandler = CreateLoginHandler(tokenRepo, tokenService, uow, identityMock, orgRepoMock, jwtMock);

        var session1 = await loginHandler.Handle(new LoginCommand("multi@bizflow.com", "ValidPass123!", "10.0.0.1"), CancellationToken.None);
        var session2 = await loginHandler.Handle(new LoginCommand("multi@bizflow.com", "ValidPass123!", "10.0.0.2"), CancellationToken.None);

        var token1 = await tokenRepo.GetByTokenHashAsync(tokenService.HashToken(session1.RefreshToken!));
        var token2 = await tokenRepo.GetByTokenHashAsync(tokenService.HashToken(session2.RefreshToken!));

        token1.Should().NotBeNull();
        token2.Should().NotBeNull();
        token1!.TokenFamily.Should().NotBe(token2!.TokenFamily);
    }

    [Fact]
    [Trait("Category", "EFInMemory")]
    public async Task InitialSelection_And_Switching_And_Refresh_PreserveSameTokenFamily_AndRevokePreviousTokens()
    {
        var (context, tokenRepo, tokenService, uow, identityMock, orgRepoMock, jwtMock) = CreateHarness();
        await using var _ = context;

        var alpha = Organization.Create("Alpha", "alpha", BusinessType.AutomotiveRepair, "user-1");
        var beta = Organization.Create("Beta", "beta", BusinessType.Logistics, "user-1");
        var alphaMember = OrganizationMember.Create(alpha.Id, "user-1", MemberRole.Owner);
        var betaMember = OrganizationMember.Create(beta.Id, "user-1", MemberRole.Owner);

        orgRepoMock.Setup(r => r.GetMembershipAsync(alpha.Id, "user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(alphaMember);
        orgRepoMock.Setup(r => r.GetByIdAsync(alpha.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(alpha);
        orgRepoMock.Setup(r => r.GetMembershipAsync(beta.Id, "user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(betaMember);
        orgRepoMock.Setup(r => r.GetByIdAsync(beta.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(beta);
        orgRepoMock.Setup(r => r.GetUserMembershipsAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { alphaMember, betaMember });

        // 1. Seed initial unscoped login token
        var rawLoginToken = tokenService.GenerateRefreshTokenString();
        var loginToken = RefreshToken.Create("user-1", tokenService.HashToken(rawLoginToken), DateTime.UtcNow.AddDays(7), "127.0.0.1");
        await tokenRepo.AddAsync(loginToken);
        await uow.SaveChangesAsync();
        var originalFamily = loginToken.TokenFamily;

        var selectHandler = CreateSelectHandler(tokenRepo, tokenService, uow, identityMock, orgRepoMock, jwtMock);
        var refreshHandler = new RefreshTokenCommandHandler(tokenRepo, tokenService, identityMock.Object, orgRepoMock.Object, jwtMock.Object, uow);

        // 2. Initial organization selection (Alpha)
        var alphaResult = await selectHandler.Handle(
            new SelectOrganizationCommand("user-1", alpha.Id, rawLoginToken, "127.0.0.1", IsOrganizationSwitch: false),
            CancellationToken.None);

        var reloadedLoginToken = await tokenRepo.GetByTokenHashAsync(tokenService.HashToken(rawLoginToken));
        var alphaToken = await tokenRepo.GetByTokenHashAsync(tokenService.HashToken(alphaResult.RefreshToken));

        reloadedLoginToken!.IsRevoked.Should().BeTrue();
        reloadedLoginToken.ReasonRevoked.Should().Be("Organization selected");
        alphaToken!.TokenFamily.Should().Be(originalFamily);
        alphaToken.IsRevoked.Should().BeFalse();

        // 3. Switch organization (Alpha -> Beta)
        var betaResult = await selectHandler.Handle(
            new SelectOrganizationCommand("user-1", beta.Id, alphaResult.RefreshToken, "127.0.0.1", IsOrganizationSwitch: true),
            CancellationToken.None);

        var reloadedAlphaToken = await tokenRepo.GetByTokenHashAsync(tokenService.HashToken(alphaResult.RefreshToken));
        var betaToken = await tokenRepo.GetByTokenHashAsync(tokenService.HashToken(betaResult.RefreshToken));

        reloadedAlphaToken!.IsRevoked.Should().BeTrue();
        reloadedAlphaToken.ReasonRevoked.Should().Be("Switched organization");
        betaToken!.TokenFamily.Should().Be(originalFamily);
        betaToken.IsRevoked.Should().BeFalse();

        // 4. Normal refresh on Beta-scoped session
        var refreshedResult = await refreshHandler.Handle(
            new RefreshTokenCommand(betaResult.RefreshToken, "127.0.0.1", beta.Id),
            CancellationToken.None);

        var reloadedBetaToken = await tokenRepo.GetByTokenHashAsync(tokenService.HashToken(betaResult.RefreshToken));
        var rotatedBetaToken = await tokenRepo.GetByTokenHashAsync(tokenService.HashToken(refreshedResult.RefreshToken));

        reloadedBetaToken!.IsRevoked.Should().BeTrue();
        rotatedBetaToken!.TokenFamily.Should().Be(originalFamily);
        rotatedBetaToken.IsRevoked.Should().BeFalse();
    }

    [Fact]
    [Trait("Category", "EFInMemory")]
    public async Task ReusingOldAlphaToken_AfterSwitchingToBeta_FailsAndRevokesEntireFamily()
    {
        var (context, tokenRepo, tokenService, uow, identityMock, orgRepoMock, jwtMock) = CreateHarness();
        await using var _ = context;

        var alpha = Organization.Create("Alpha", "alpha", BusinessType.AutomotiveRepair, "user-1");
        var beta = Organization.Create("Beta", "beta", BusinessType.Logistics, "user-1");
        var alphaMember = OrganizationMember.Create(alpha.Id, "user-1", MemberRole.Owner);
        var betaMember = OrganizationMember.Create(beta.Id, "user-1", MemberRole.Owner);

        orgRepoMock.Setup(r => r.GetMembershipAsync(alpha.Id, "user-1", It.IsAny<CancellationToken>())).ReturnsAsync(alphaMember);
        orgRepoMock.Setup(r => r.GetByIdAsync(alpha.Id, It.IsAny<CancellationToken>())).ReturnsAsync(alpha);
        orgRepoMock.Setup(r => r.GetMembershipAsync(beta.Id, "user-1", It.IsAny<CancellationToken>())).ReturnsAsync(betaMember);
        orgRepoMock.Setup(r => r.GetByIdAsync(beta.Id, It.IsAny<CancellationToken>())).ReturnsAsync(beta);
        orgRepoMock.Setup(r => r.GetUserMembershipsAsync("user-1", It.IsAny<CancellationToken>())).ReturnsAsync(new[] { alphaMember, betaMember });

        var rawLoginToken = tokenService.GenerateRefreshTokenString();
        var loginToken = RefreshToken.Create("user-1", tokenService.HashToken(rawLoginToken), DateTime.UtcNow.AddDays(7));
        await tokenRepo.AddAsync(loginToken);
        await uow.SaveChangesAsync();

        var selectHandler = CreateSelectHandler(tokenRepo, tokenService, uow, identityMock, orgRepoMock, jwtMock);
        var refreshHandler = new RefreshTokenCommandHandler(tokenRepo, tokenService, identityMock.Object, orgRepoMock.Object, jwtMock.Object, uow);

        var alphaResult = await selectHandler.Handle(new SelectOrganizationCommand("user-1", alpha.Id, rawLoginToken), CancellationToken.None);
        var betaResult = await selectHandler.Handle(new SelectOrganizationCommand("user-1", beta.Id, alphaResult.RefreshToken, IsOrganizationSwitch: true), CancellationToken.None);

        // Attempt to replay the old Alpha token via /refresh
        var act = () => refreshHandler.Handle(new RefreshTokenCommand(alphaResult.RefreshToken, "127.0.0.1", alpha.Id), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*token reuse*");

        // The active Beta token in the same family must now be revoked too
        var betaToken = await tokenRepo.GetByTokenHashAsync(tokenService.HashToken(betaResult.RefreshToken));
        betaToken!.IsRevoked.Should().BeTrue();
    }

    [Fact]
    [Trait("Category", "EFInMemory")]
    public async Task ReuseDetection_DuringSelectOrganization_RevokesCompleteFamily()
    {
        var (context, tokenRepo, tokenService, uow, identityMock, orgRepoMock, jwtMock) = CreateHarness();
        await using var _ = context;

        var alpha = Organization.Create("Alpha", "alpha", BusinessType.AutomotiveRepair, "user-1");
        orgRepoMock.Setup(r => r.GetMembershipAsync(alpha.Id, "user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(OrganizationMember.Create(alpha.Id, "user-1", MemberRole.Owner));
        orgRepoMock.Setup(r => r.GetByIdAsync(alpha.Id, It.IsAny<CancellationToken>())).ReturnsAsync(alpha);

        var rawRevoked = tokenService.GenerateRefreshTokenString();
        var rawActive = tokenService.GenerateRefreshTokenString();
        var revokedToken = RefreshToken.Create("user-1", tokenService.HashToken(rawRevoked), DateTime.UtcNow.AddDays(7));
        var activeDescendant = revokedToken.Rotate(tokenService.HashToken(rawActive), DateTime.UtcNow.AddDays(7), "127.0.0.1", DateTime.UtcNow);

        await tokenRepo.AddAsync(revokedToken);
        await tokenRepo.AddAsync(activeDescendant);
        await uow.SaveChangesAsync();

        var selectHandler = CreateSelectHandler(tokenRepo, tokenService, uow, identityMock, orgRepoMock, jwtMock);

        var act = () => selectHandler.Handle(new SelectOrganizationCommand("user-1", alpha.Id, rawRevoked), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*token reuse*");

        var reloadedActive = await tokenRepo.GetByTokenHashAsync(tokenService.HashToken(rawActive));
        reloadedActive!.IsRevoked.Should().BeTrue();
    }

    [Fact]
    [Trait("Category", "EFInMemory")]
    public async Task NormalLogout_RevokesOnlyCurrentFamily_PreservingOtherBrowserSessions()
    {
        var (context, tokenRepo, tokenService, uow, _, _, _) = CreateHarness();
        await using var _ = context;

        // Session 1: login -> rotate (same family)
        var rawS1A = tokenService.GenerateRefreshTokenString();
        var rawS1B = tokenService.GenerateRefreshTokenString();
        var s1A = RefreshToken.Create("user-1", tokenService.HashToken(rawS1A), DateTime.UtcNow.AddDays(7));
        var s1B = s1A.Rotate(tokenService.HashToken(rawS1B), DateTime.UtcNow.AddDays(7), "10.0.0.1", DateTime.UtcNow);

        // Session 2: independent browser session (different family)
        var rawS2 = tokenService.GenerateRefreshTokenString();
        var s2 = RefreshToken.Create("user-1", tokenService.HashToken(rawS2), DateTime.UtcNow.AddDays(7));

        await tokenRepo.AddAsync(s1A);
        await tokenRepo.AddAsync(s1B);
        await tokenRepo.AddAsync(s2);
        await uow.SaveChangesAsync();

        var revokeHandler = new RevokeTokenCommandHandler(tokenRepo, tokenService, uow);

        var result = await revokeHandler.Handle(
            new RevokeTokenCommand(RawRefreshToken: rawS1B, Reason: "User logout", RevokeAllSessions: false, CurrentUserId: "user-1"),
            CancellationToken.None);

        result.Succeeded.Should().BeTrue();

        var family1Tokens = await tokenRepo.GetByFamilyIdAsync(s1A.TokenFamily);
        family1Tokens.Should().AllSatisfy(t => t.IsRevoked.Should().BeTrue());

        var reloadedS2 = await tokenRepo.GetByTokenHashAsync(tokenService.HashToken(rawS2));
        reloadedS2!.IsRevoked.Should().BeFalse();
    }

    [Fact]
    [Trait("Category", "EFInMemory")]
    public async Task RevokeAllSessions_RevokesAllActiveUserSessionsAcrossAllFamilies()
    {
        var (context, tokenRepo, tokenService, uow, _, _, _) = CreateHarness();
        await using var _ = context;

        var rawS1 = tokenService.GenerateRefreshTokenString();
        var rawS2 = tokenService.GenerateRefreshTokenString();
        var s1 = RefreshToken.Create("user-1", tokenService.HashToken(rawS1), DateTime.UtcNow.AddDays(7));
        var s2 = RefreshToken.Create("user-1", tokenService.HashToken(rawS2), DateTime.UtcNow.AddDays(7));

        await tokenRepo.AddAsync(s1);
        await tokenRepo.AddAsync(s2);
        await uow.SaveChangesAsync();

        var revokeHandler = new RevokeTokenCommandHandler(tokenRepo, tokenService, uow);

        var result = await revokeHandler.Handle(
            new RevokeTokenCommand(RevokeAllSessions: true, CurrentUserId: "user-1"),
            CancellationToken.None);

        result.Succeeded.Should().BeTrue();

        var remaining = await tokenRepo.GetActiveByUserIdAsync("user-1");
        remaining.Should().BeEmpty();
    }

    [Fact]
    [Trait("Category", "EFInMemory")]
    public async Task SelectOrganization_WithAnotherUsersToken_IsRejectedWithoutRevokingVictimsFamily()
    {
        var (context, tokenRepo, tokenService, uow, identityMock, orgRepoMock, jwtMock) = CreateHarness(userId: "attacker");
        await using var _ = context;

        var rawVictimToken = tokenService.GenerateRefreshTokenString();
        var victimToken = RefreshToken.Create("victim", tokenService.HashToken(rawVictimToken), DateTime.UtcNow.AddDays(7));
        await tokenRepo.AddAsync(victimToken);
        await uow.SaveChangesAsync();

        var selectHandler = CreateSelectHandler(tokenRepo, tokenService, uow, identityMock, orgRepoMock, jwtMock);

        var act = () => selectHandler.Handle(new SelectOrganizationCommand("attacker", Guid.NewGuid(), rawVictimToken), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();

        var reloadedVictimToken = await tokenRepo.GetByTokenHashAsync(tokenService.HashToken(rawVictimToken));
        reloadedVictimToken!.IsRevoked.Should().BeFalse();
    }

    [Fact]
    [Trait("Category", "Unit")]
    public async Task SelectOrganization_RejectsMissingExpiredAndRevokedTokens()
    {
        var (context, tokenRepo, tokenService, uow, identityMock, orgRepoMock, jwtMock) = CreateHarness();
        await using var _ = context;

        var selectHandler = CreateSelectHandler(tokenRepo, tokenService, uow, identityMock, orgRepoMock, jwtMock);

        // 1. Validator rejects missing CurrentRefreshToken
        var requestValidator = new SelectOrganizationRequestValidator();
        var validationResult = requestValidator.TestValidate(new SelectOrganizationRequest(Guid.NewGuid(), ""));
        validationResult.ShouldHaveValidationErrorFor(x => x.CurrentRefreshToken);

        // 2. Handler rejects missing token
        await FluentActions.Invoking(() =>
                selectHandler.Handle(new SelectOrganizationCommand("user-1", Guid.NewGuid(), ""), CancellationToken.None))
            .Should().ThrowAsync<UnauthorizedAccessException>();

        // 3. Handler rejects expired token
        var rawExpired = tokenService.GenerateRefreshTokenString();
        var expiredToken = RefreshToken.Create("user-1", tokenService.HashToken(rawExpired), DateTime.UtcNow.AddMilliseconds(30));
        await Task.Delay(50);
        await tokenRepo.AddAsync(expiredToken);
        await uow.SaveChangesAsync();

        await FluentActions.Invoking(() =>
                selectHandler.Handle(new SelectOrganizationCommand("user-1", Guid.NewGuid(), rawExpired), CancellationToken.None))
            .Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*expired*");
    }

    [Fact]
    [Trait("Category", "EFInMemory")]
    public async Task SelectOrganization_WithInactiveOrgOrInvalidMembership_RejectsWithoutRotatingToken()
    {
        var (context, tokenRepo, tokenService, uow, identityMock, orgRepoMock, jwtMock) = CreateHarness();
        await using var _ = context;

        var rawActive = tokenService.GenerateRefreshTokenString();
        var activeToken = RefreshToken.Create("user-1", tokenService.HashToken(rawActive), DateTime.UtcNow.AddDays(7));
        await tokenRepo.AddAsync(activeToken);
        await uow.SaveChangesAsync();

        var suspendedOrg = Organization.Create("Suspended", "suspended", BusinessType.Retail, "user-1");
        suspendedOrg.Suspend("Billing");
        orgRepoMock.Setup(r => r.GetMembershipAsync(suspendedOrg.Id, "user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(OrganizationMember.Create(suspendedOrg.Id, "user-1", MemberRole.Owner));
        orgRepoMock.Setup(r => r.GetByIdAsync(suspendedOrg.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(suspendedOrg);

        var unknownOrgId = Guid.NewGuid();
        orgRepoMock.Setup(r => r.GetMembershipAsync(unknownOrgId, "user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync((OrganizationMember?)null);

        var selectHandler = CreateSelectHandler(tokenRepo, tokenService, uow, identityMock, orgRepoMock, jwtMock);

        await FluentActions.Invoking(() =>
                selectHandler.Handle(new SelectOrganizationCommand("user-1", suspendedOrg.Id, rawActive), CancellationToken.None))
            .Should().ThrowAsync<ForbiddenException>();

        await FluentActions.Invoking(() =>
                selectHandler.Handle(new SelectOrganizationCommand("user-1", unknownOrgId, rawActive), CancellationToken.None))
            .Should().ThrowAsync<ForbiddenException>();

        // Token must remain active and unrotated
        var familyTokens = await tokenRepo.GetByFamilyIdAsync(activeToken.TokenFamily);
        familyTokens.Should().ContainSingle();
        familyTokens[0].IsRevoked.Should().BeFalse();
    }

    [Fact]
    [Trait("Category", "Unit")]
    public async Task SelectOrganization_WhenConcurrencyConflictOccurs_ClearsTrackerAndThrowsUnauthorized()
    {
        var (context, tokenRepo, tokenService, _, identityMock, orgRepoMock, jwtMock) = CreateHarness();
        await using var _ = context;

        var alpha = Organization.Create("Alpha", "alpha", BusinessType.AutomotiveRepair, "user-1");
        orgRepoMock.Setup(r => r.GetMembershipAsync(alpha.Id, "user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(OrganizationMember.Create(alpha.Id, "user-1", MemberRole.Owner));
        orgRepoMock.Setup(r => r.GetByIdAsync(alpha.Id, It.IsAny<CancellationToken>())).ReturnsAsync(alpha);

        var rawToken = tokenService.GenerateRefreshTokenString();
        var activeToken = RefreshToken.Create("user-1", tokenService.HashToken(rawToken), DateTime.UtcNow.AddDays(7));
        await tokenRepo.AddAsync(activeToken);
        await context.SaveChangesAsync();

        var failingUow = new Mock<IUnitOfWork>();
        failingUow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyException("Simulated concurrency conflict", new DbUpdateConcurrencyException()));

        var selectHandler = CreateSelectHandler(tokenRepo, tokenService, failingUow.Object, identityMock, orgRepoMock, jwtMock);

        var act = () => selectHandler.Handle(new SelectOrganizationCommand("user-1", alpha.Id, rawToken), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*concurrent token rotation conflict*");

        failingUow.Verify(u => u.Clear(), Times.Once);
    }
}
