using BizFlow360.Application.Auth.Commands.Login;
using BizFlow360.Application.Auth.Commands.RefreshToken;
using BizFlow360.Application.Auth.Commands.Register;
using BizFlow360.Application.Auth.Commands.RevokeToken;
using BizFlow360.Application.Auth.Commands.SelectOrganization;
using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Organizations.Commands.OnboardOrganization;
using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Enums;
using FluentAssertions;
using FluentValidation.TestHelper;
using Moq;
using Xunit;

namespace BizFlow360.Tests.Authentication;

public class AuthWorkflowTests
{
    // ==========================================
    // 1. REGISTRATION WORKFLOW TESTS
    // ==========================================

    [Fact]
    public async Task RegisterCommandHandler_WithValidData_CreatesUserAndReturnsSafeResult()
    {
        // Arrange
        var identityMock = new Mock<IIdentityService>();
        identityMock.Setup(s => s.EmailExistsAsync("jane.doe@bizflow.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        identityMock.Setup(s => s.CreateUserAsync("Jane", "Doe", "jane.doe@bizflow.com", "Password123!", It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "user-id-123", Array.Empty<string>()));

        var handler = new RegisterCommandHandler(identityMock.Object);
        var command = new RegisterCommand("Jane", "Doe", "JANE.DOE@bizflow.com ", "Password123!");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.UserId.Should().Be("user-id-123");
        result.Email.Should().Be("jane.doe@bizflow.com");
        result.FullName.Should().Be("Jane Doe");
    }

    [Fact]
    public async Task RegisterCommandHandler_WhenEmailExists_ThrowsValidationException()
    {
        // Arrange
        var identityMock = new Mock<IIdentityService>();
        identityMock.Setup(s => s.EmailExistsAsync("existing@bizflow.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new RegisterCommandHandler(identityMock.Object);
        var command = new RegisterCommand("Jane", "Doe", "existing@bizflow.com", "Password123!");

        // Act
        var act = () => handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ValidationException>()
            .Where(e => e.Errors.ContainsKey("Email"));
    }

    [Fact]
    public void RegisterCommandValidator_WithInvalidEmailOrShortPassword_HasValidationErrors()
    {
        var validator = new RegisterCommandValidator();

        var invalidEmailCommand = new RegisterCommand("Jane", "Doe", "not-an-email", "StrongPass1!");
        var shortPassCommand = new RegisterCommand("Jane", "Doe", "valid@email.com", "short");

        validator.TestValidate(invalidEmailCommand).ShouldHaveValidationErrorFor(x => x.Email);
        validator.TestValidate(shortPassCommand).ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void RegisterCommand_DoesNotExposePlatformAdminOrRoleProperties()
    {
        // Verify via reflection that RegisterCommand cannot accept IsPlatformAdmin, Roles, or OrganizationId
        var properties = typeof(RegisterCommand).GetProperties();
        properties.Should().NotContain(p => p.Name.Contains("Admin", StringComparison.OrdinalIgnoreCase));
        properties.Should().NotContain(p => p.Name.Contains("Role", StringComparison.OrdinalIgnoreCase));
        properties.Should().NotContain(p => p.Name.Contains("Organization", StringComparison.OrdinalIgnoreCase));
        properties.Should().NotContain(p => p.Name.Contains("Tenant", StringComparison.OrdinalIgnoreCase));
    }

    // ==========================================
    // 2. LOGIN WORKFLOW TESTS
    // ==========================================

    [Fact]
    public async Task LoginCommandHandler_WithValidCredentialsAndSingleOrg_ReturnsTokensAndActiveOrg()
    {
        // Arrange
        var identityMock = new Mock<IIdentityService>();
        var userDto = new UserDto("user-1", "John", "Smith", "john@bizflow.com", true, DateTime.UtcNow);
        identityMock.Setup(s => s.ValidateCredentialsAsync("john@bizflow.com", "SecretPass1!", It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, userDto, false, false));
        identityMock.Setup(s => s.GetRolesAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { "Manager" });
        identityMock.Setup(s => s.IsPlatformAdminAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var org = Organization.Create("Global Corp", "global-corp", BusinessType.ProfessionalServices, "user-1");
        var member = org.Members.First();

        var orgRepoMock = new Mock<IOrganizationRepository>();
        orgRepoMock.Setup(r => r.GetUserMembershipsAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { member });

        var jwtMock = new Mock<IJwtTokenService>();
        jwtMock.Setup(j => j.GenerateToken("user-1", "john@bizflow.com", "John Smith", org.Id, It.IsAny<IEnumerable<string>>(), false, null))
            .Returns("mock-jwt-token");
        jwtMock.SetupGet(j => j.ExpiryMinutes).Returns(60);

        var refreshServiceMock = new Mock<IRefreshTokenService>();
        refreshServiceMock.Setup(r => r.GenerateRefreshTokenString()).Returns("raw-refresh-token");
        refreshServiceMock.Setup(r => r.HashToken("raw-refresh-token")).Returns("hashed-refresh-token");
        refreshServiceMock.SetupGet(r => r.RefreshTokenExpiryDays).Returns(7);

        var refreshRepoMock = new Mock<IRefreshTokenRepository>();
        var unitOfWorkMock = new Mock<IUnitOfWork>();

        var handler = new LoginCommandHandler(
            identityMock.Object,
            orgRepoMock.Object,
            jwtMock.Object,
            refreshServiceMock.Object,
            refreshRepoMock.Object,
            unitOfWorkMock.Object);

        // Act
        var result = await handler.Handle(new LoginCommand("john@bizflow.com", "SecretPass1!"), CancellationToken.None);

        // Assert
        result.RequiresOrganizationSelection.Should().BeFalse();
        result.AccessToken.Should().Be("mock-jwt-token");
        result.RefreshToken.Should().Be("raw-refresh-token");
        result.ActiveOrganization.Should().NotBeNull();
        result.ActiveOrganization!.Id.Should().Be(org.Id);
        result.ActiveOrganization.Role.Should().Be(MemberRole.Owner.ToString());

        refreshRepoMock.Verify(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Once);
        unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(false, false, false)] // Invalid password
    [InlineData(true, true, false)]   // Inactive user
    [InlineData(true, false, true)]   // Locked out user
    public async Task LoginCommandHandler_WhenCredentialsInvalidOrInactive_ThrowsUnauthorized_WithGenericMessage(
        bool succeeded, bool isInactive, bool isLockedOut)
    {
        // Arrange
        var identityMock = new Mock<IIdentityService>();
        var userDto = succeeded ? new UserDto("user-1", "John", "Doe", "test@bizflow.com", !isInactive, DateTime.UtcNow) : null;

        identityMock.Setup(s => s.ValidateCredentialsAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((succeeded, userDto, isLockedOut, isInactive));

        var handler = new LoginCommandHandler(
            identityMock.Object,
            Mock.Of<IOrganizationRepository>(),
            Mock.Of<IJwtTokenService>(),
            Mock.Of<IRefreshTokenService>(),
            Mock.Of<IRefreshTokenRepository>(),
            Mock.Of<IUnitOfWork>());

        // Act
        var act = () => handler.Handle(new LoginCommand("any@bizflow.com", "wrong"), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("Invalid email or password.");
    }

    [Fact]
    public async Task LoginCommandHandler_WithMultipleOrganizations_ReturnsRequiresOrganizationSelectionTrue_AndUnscopedTokens()
    {
        // Arrange
        var identityMock = new Mock<IIdentityService>();
        var userDto = new UserDto("user-1", "John", "Smith", "john@bizflow.com", true, DateTime.UtcNow);
        identityMock.Setup(s => s.ValidateCredentialsAsync("john@bizflow.com", "SecretPass1!", It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, userDto, false, false));
        identityMock.Setup(s => s.GetRolesAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<string>());
        identityMock.Setup(s => s.IsPlatformAdminAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var org1 = Organization.Create("Org One", "org-one", BusinessType.Retail, "user-1");
        var org2 = Organization.Create("Org Two", "org-two", BusinessType.ProfessionalServices, "user-1");

        var orgRepoMock = new Mock<IOrganizationRepository>();
        orgRepoMock.Setup(r => r.GetUserMembershipsAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { org1.Members.First(), org2.Members.First() });

        var jwtMock = new Mock<IJwtTokenService>();
        jwtMock.Setup(j => j.GenerateToken("user-1", "john@bizflow.com", "John Smith", null, It.IsAny<IEnumerable<string>>(), false, null))
            .Returns("unscoped-jwt-token");
        jwtMock.SetupGet(j => j.ExpiryMinutes).Returns(60);

        var refreshServiceMock = new Mock<IRefreshTokenService>();
        refreshServiceMock.Setup(r => r.GenerateRefreshTokenString()).Returns("multi-raw-refresh");
        refreshServiceMock.Setup(r => r.HashToken("multi-raw-refresh")).Returns("multi-hash-refresh");
        refreshServiceMock.SetupGet(r => r.RefreshTokenExpiryDays).Returns(7);

        var refreshRepoMock = new Mock<IRefreshTokenRepository>();
        var unitOfWorkMock = new Mock<IUnitOfWork>();

        var handler = new LoginCommandHandler(
            identityMock.Object,
            orgRepoMock.Object,
            jwtMock.Object,
            refreshServiceMock.Object,
            refreshRepoMock.Object,
            unitOfWorkMock.Object);

        // Act
        var result = await handler.Handle(new LoginCommand("john@bizflow.com", "SecretPass1!"), CancellationToken.None);

        // Assert
        result.RequiresOrganizationSelection.Should().BeTrue();
        result.AccessToken.Should().Be("unscoped-jwt-token");
        result.RefreshToken.Should().Be("multi-raw-refresh");
        result.ActiveOrganization.Should().BeNull();
        result.AvailableOrganizations.Should().HaveCount(2);

        // Verify that JWT was minted with organizationId = null (unscoped)
        jwtMock.Verify(j => j.GenerateToken("user-1", "john@bizflow.com", "John Smith", null, It.IsAny<IEnumerable<string>>(), false, null), Times.Once);
        refreshRepoMock.Verify(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Once);
        unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LoginCommandHandler_WithZeroOrganizations_ReturnsUnscopedTokensAndRequiresSelectionFalse()
    {
        // Arrange
        var identityMock = new Mock<IIdentityService>();
        var userDto = new UserDto("user-zero", "Fresh", "User", "fresh@bizflow.com", true, DateTime.UtcNow);
        identityMock.Setup(s => s.ValidateCredentialsAsync("fresh@bizflow.com", "SecretPass1!", It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, userDto, false, false));
        identityMock.Setup(s => s.GetRolesAsync("user-zero", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<string>());
        identityMock.Setup(s => s.IsPlatformAdminAsync("user-zero", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var orgRepoMock = new Mock<IOrganizationRepository>();
        orgRepoMock.Setup(r => r.GetUserMembershipsAsync("user-zero", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<OrganizationMember>());

        var jwtMock = new Mock<IJwtTokenService>();
        jwtMock.Setup(j => j.GenerateToken("user-zero", "fresh@bizflow.com", "Fresh User", null, It.IsAny<IEnumerable<string>>(), false, null))
            .Returns("zero-org-unscoped-jwt");
        jwtMock.SetupGet(j => j.ExpiryMinutes).Returns(60);

        var refreshServiceMock = new Mock<IRefreshTokenService>();
        refreshServiceMock.Setup(r => r.GenerateRefreshTokenString()).Returns("zero-raw-refresh");
        refreshServiceMock.Setup(r => r.HashToken("zero-raw-refresh")).Returns("zero-hash-refresh");
        refreshServiceMock.SetupGet(r => r.RefreshTokenExpiryDays).Returns(7);

        var refreshRepoMock = new Mock<IRefreshTokenRepository>();
        var unitOfWorkMock = new Mock<IUnitOfWork>();

        var handler = new LoginCommandHandler(
            identityMock.Object,
            orgRepoMock.Object,
            jwtMock.Object,
            refreshServiceMock.Object,
            refreshRepoMock.Object,
            unitOfWorkMock.Object);

        // Act
        var result = await handler.Handle(new LoginCommand("fresh@bizflow.com", "SecretPass1!"), CancellationToken.None);

        // Assert
        result.RequiresOrganizationSelection.Should().BeFalse();
        result.AccessToken.Should().Be("zero-org-unscoped-jwt");
        result.RefreshToken.Should().Be("zero-raw-refresh");
        result.ActiveOrganization.Should().BeNull();
        result.AvailableOrganizations.Should().BeEmpty();

        jwtMock.Verify(j => j.GenerateToken("user-zero", "fresh@bizflow.com", "Fresh User", null, It.IsAny<IEnumerable<string>>(), false, null), Times.Once);
    }

    // ==========================================
    // 3. ORGANIZATION SELECTION WORKFLOW TESTS
    // ==========================================

    [Fact]
    public async Task SelectOrganizationCommandHandler_WithActiveMembership_ReturnsScopedToken()
    {
        // Arrange
        var targetOrgId = Guid.NewGuid();
        var userDto = new UserDto("u1", "Alice", "Wonder", "alice@bizflow.com", true, DateTime.UtcNow);

        var identityMock = new Mock<IIdentityService>();
        identityMock.Setup(s => s.GetUserByIdAsync("u1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(userDto);
        identityMock.Setup(s => s.GetRolesAsync("u1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { "Member" });
        identityMock.Setup(s => s.IsPlatformAdminAsync("u1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var member = OrganizationMember.Create(targetOrgId, "u1", MemberRole.Admin);
        var org = Organization.Create("Selected Org", "selected-org", BusinessType.Manufacturing, "other-user");

        var orgRepoMock = new Mock<IOrganizationRepository>();
        orgRepoMock.Setup(r => r.GetMembershipAsync(targetOrgId, "u1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(member);
        orgRepoMock.Setup(r => r.GetByIdAsync(targetOrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(org);

        var jwtMock = new Mock<IJwtTokenService>();
        jwtMock.Setup(j => j.GenerateToken("u1", "alice@bizflow.com", "Alice Wonder", org.Id, It.IsAny<IEnumerable<string>>(), false, null))
            .Returns("org-scoped-jwt");
        jwtMock.SetupGet(j => j.ExpiryMinutes).Returns(60);

        var existingToken = RefreshToken.Create("u1", "current-hash", DateTime.UtcNow.AddDays(7), "127.0.0.1");

        var refreshServiceMock = new Mock<IRefreshTokenService>();
        refreshServiceMock.Setup(r => r.HashToken("current-raw-refresh")).Returns("current-hash");
        refreshServiceMock.Setup(r => r.GenerateRefreshTokenString()).Returns("org-raw-refresh");
        refreshServiceMock.Setup(r => r.HashToken("org-raw-refresh")).Returns("org-hash-refresh");
        refreshServiceMock.SetupGet(r => r.RefreshTokenExpiryDays).Returns(7);

        var refreshRepoMock = new Mock<IRefreshTokenRepository>();
        refreshRepoMock.Setup(r => r.GetByTokenHashAsync("current-hash", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingToken);

        var handler = new SelectOrganizationCommandHandler(
            identityMock.Object,
            orgRepoMock.Object,
            jwtMock.Object,
            refreshServiceMock.Object,
            refreshRepoMock.Object,
            Mock.Of<IUnitOfWork>());

        // Act
        var result = await handler.Handle(new SelectOrganizationCommand("u1", targetOrgId, "current-raw-refresh"), CancellationToken.None);

        // Assert
        result.AccessToken.Should().Be("org-scoped-jwt");
        result.RefreshToken.Should().Be("org-raw-refresh");
        result.SelectedOrganization.Id.Should().Be(org.Id);
        result.SelectedOrganization.Role.Should().Be(MemberRole.Admin.ToString());
    }

    [Fact]
    public async Task SelectOrganizationCommandHandler_WhenUserNotMember_ThrowsForbiddenException()
    {
        // Arrange
        var identityMock = new Mock<IIdentityService>();
        identityMock.Setup(s => s.GetUserByIdAsync("u1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserDto("u1", "A", "B", "a@b.com", true, DateTime.UtcNow));

        var orgRepoMock = new Mock<IOrganizationRepository>();
        orgRepoMock.Setup(r => r.GetMembershipAsync(It.IsAny<Guid>(), "u1", It.IsAny<CancellationToken>()))
            .ReturnsAsync((OrganizationMember?)null);

        var existingToken = RefreshToken.Create("u1", "current-hash", DateTime.UtcNow.AddDays(7), "127.0.0.1");
        var refreshServiceMock = new Mock<IRefreshTokenService>();
        refreshServiceMock.Setup(r => r.HashToken("current-raw-refresh")).Returns("current-hash");
        var refreshRepoMock = new Mock<IRefreshTokenRepository>();
        refreshRepoMock.Setup(r => r.GetByTokenHashAsync("current-hash", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingToken);

        var handler = new SelectOrganizationCommandHandler(
            identityMock.Object,
            orgRepoMock.Object,
            Mock.Of<IJwtTokenService>(),
            refreshServiceMock.Object,
            refreshRepoMock.Object,
            Mock.Of<IUnitOfWork>());

        // Act
        var act = () => handler.Handle(new SelectOrganizationCommand("u1", Guid.NewGuid(), "current-raw-refresh"), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>()
            .WithMessage("*not have active access*");
    }

    [Fact]
    public async Task SelectOrganizationCommandHandler_WhenOrganizationIsSuspended_ThrowsForbiddenException()
    {
        // Arrange
        var targetOrgId = Guid.NewGuid();
        var userDto = new UserDto("u1", "A", "B", "a@b.com", true, DateTime.UtcNow);

        var identityMock = new Mock<IIdentityService>();
        identityMock.Setup(s => s.GetUserByIdAsync("u1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(userDto);

        var member = OrganizationMember.Create(targetOrgId, "u1", MemberRole.Admin);
        var org = Organization.Create("Suspended Org", "suspended-org", BusinessType.Manufacturing, "owner-id");
        org.Suspend("Non-payment of subscription fee");

        var orgRepoMock = new Mock<IOrganizationRepository>();
        orgRepoMock.Setup(r => r.GetMembershipAsync(targetOrgId, "u1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(member);
        orgRepoMock.Setup(r => r.GetByIdAsync(targetOrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(org);

        var existingToken = RefreshToken.Create("u1", "current-hash", DateTime.UtcNow.AddDays(7), "127.0.0.1");
        var refreshServiceMock = new Mock<IRefreshTokenService>();
        refreshServiceMock.Setup(r => r.HashToken("current-raw-refresh")).Returns("current-hash");
        var refreshRepoMock = new Mock<IRefreshTokenRepository>();
        refreshRepoMock.Setup(r => r.GetByTokenHashAsync("current-hash", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingToken);

        var handler = new SelectOrganizationCommandHandler(
            identityMock.Object,
            orgRepoMock.Object,
            Mock.Of<IJwtTokenService>(),
            refreshServiceMock.Object,
            refreshRepoMock.Object,
            Mock.Of<IUnitOfWork>());

        // Act
        var act = () => handler.Handle(new SelectOrganizationCommand("u1", targetOrgId, "current-raw-refresh"), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>()
            .WithMessage("*not active*");
    }

    [Fact]
    public void SelectOrganizationRequest_DoesNotExposeUserIdOrRoleProperties()
    {
        // Verify via reflection that the client-facing SelectOrganizationRequest does NOT accept UserId or roles
        var properties = typeof(SelectOrganizationRequest).GetProperties();
        properties.Should().NotContain(p => p.Name.Contains("User", StringComparison.OrdinalIgnoreCase));
        properties.Should().NotContain(p => p.Name.Contains("Role", StringComparison.OrdinalIgnoreCase));
        properties.Should().NotContain(p => p.Name.Contains("Admin", StringComparison.OrdinalIgnoreCase));
        properties.Should().ContainSingle(p => p.Name == "OrganizationId");
    }

    // ==========================================
    // 4. ORGANIZATION ONBOARDING WORKFLOW TESTS
    // ==========================================

    [Fact]
    public async Task OnboardOrganizationCommandHandler_WithValidData_CreatesOrganizationHeadquartersAndOwner()
    {
        // Arrange
        var identityMock = new Mock<IIdentityService>();
        identityMock.Setup(s => s.GetUserByIdAsync("creator-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserDto("creator-1", "Founder", "User", "founder@bizflow.com", true, DateTime.UtcNow));

        var orgRepoMock = new Mock<IOrganizationRepository>();
        orgRepoMock.Setup(r => r.SlugExistsAsync("acme-tech", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var currentOrgMock = new Mock<ICurrentOrganizationService>();
        currentOrgMock.Setup(c => c.SetCurrentOrganization(It.IsAny<Guid>()))
            .Returns(Mock.Of<IDisposable>());

        var unitOfWorkMock = new Mock<IUnitOfWork>();

        var handler = new OnboardOrganizationCommandHandler(
            orgRepoMock.Object,
            identityMock.Object,
            currentOrgMock.Object,
            unitOfWorkMock.Object);

        var command = new OnboardOrganizationCommand(
            UserId: "creator-1",
            Name: "Acme Tech",
            Slug: "acme-tech",
            BusinessType: BusinessType.ProfessionalServices);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.OrganizationId.Should().NotBeEmpty();
        result.Slug.Should().Be("acme-tech");
        result.MainBranchId.Should().NotBeEmpty();
        result.OwnerMembershipId.Should().NotBeEmpty();

        orgRepoMock.Verify(r => r.AddAsync(It.Is<Organization>(o =>
            o.Slug == "acme-tech" &&
            o.Members.Any(m => m.UserId == "creator-1" && m.Role == MemberRole.Owner) &&
            o.Branches.Any(b => b.IsMainBranch)), It.IsAny<CancellationToken>()), Times.Once);

        unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task OnboardOrganizationCommandHandler_WhenSlugAlreadyExists_ThrowsValidationException()
    {
        // Arrange
        var identityMock = new Mock<IIdentityService>();
        identityMock.Setup(s => s.GetUserByIdAsync("u1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserDto("u1", "F", "U", "f@b.com", true, DateTime.UtcNow));

        var orgRepoMock = new Mock<IOrganizationRepository>();
        orgRepoMock.Setup(r => r.SlugExistsAsync("duplicate-slug", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new OnboardOrganizationCommandHandler(
            orgRepoMock.Object,
            identityMock.Object,
            Mock.Of<ICurrentOrganizationService>(),
            Mock.Of<IUnitOfWork>());

        var command = new OnboardOrganizationCommand("u1", "Duplicate Org", "duplicate-slug", BusinessType.Retail);

        // Act
        var act = () => handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ValidationException>()
            .Where(e => e.Errors.ContainsKey("Slug"));
    }

    // ==========================================
    // 5. REFRESH TOKEN ROTATION & REUSE TESTS
    // ==========================================

    [Fact]
    public async Task RefreshTokenCommandHandler_WithActiveToken_RotatesTokenAndReturnsNewSession()
    {
        // Arrange
        var token = RefreshToken.Create("user-1", "old-hash", DateTime.UtcNow.AddDays(7));
        var refreshRepoMock = new Mock<IRefreshTokenRepository>();
        refreshRepoMock.Setup(r => r.GetByTokenHashAsync("incoming-hash", It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);

        var refreshServiceMock = new Mock<IRefreshTokenService>();
        refreshServiceMock.Setup(s => s.HashToken("raw-refresh-input")).Returns("incoming-hash");
        refreshServiceMock.Setup(s => s.GenerateRefreshTokenString()).Returns("new-raw-refresh");
        refreshServiceMock.Setup(s => s.HashToken("new-raw-refresh")).Returns("new-hash");
        refreshServiceMock.SetupGet(s => s.RefreshTokenExpiryDays).Returns(7);

        var identityMock = new Mock<IIdentityService>();
        identityMock.Setup(s => s.GetUserByIdAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserDto("user-1", "U", "1", "u1@b.com", true, DateTime.UtcNow));
        identityMock.Setup(s => s.GetRolesAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<string>());
        identityMock.Setup(s => s.IsPlatformAdminAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var jwtMock = new Mock<IJwtTokenService>();
        jwtMock.Setup(j => j.GenerateToken("user-1", "u1@b.com", "U 1", null, It.IsAny<IEnumerable<string>>(), false, null))
            .Returns("new-jwt");
        jwtMock.SetupGet(j => j.ExpiryMinutes).Returns(60);

        var orgRepoMock = new Mock<IOrganizationRepository>();
        orgRepoMock.Setup(r => r.GetUserMembershipsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<OrganizationMember>());

        var unitOfWorkMock = new Mock<IUnitOfWork>();

        var handler = new RefreshTokenCommandHandler(
            refreshRepoMock.Object,
            refreshServiceMock.Object,
            identityMock.Object,
            orgRepoMock.Object,
            jwtMock.Object,
            unitOfWorkMock.Object);

        // Act
        var result = await handler.Handle(new RefreshTokenCommand("raw-refresh-input"), CancellationToken.None);

        // Assert
        result.AccessToken.Should().Be("new-jwt");
        result.RefreshToken.Should().Be("new-raw-refresh");
        token.IsRevoked.Should().BeTrue();
        token.ReplacedByTokenHash.Should().Be("new-hash");

        refreshRepoMock.Verify(r => r.Update(token), Times.Once);
        refreshRepoMock.Verify(r => r.AddAsync(It.Is<RefreshToken>(t => t.TokenHash == "new-hash"), It.IsAny<CancellationToken>()), Times.Once);
        unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RefreshTokenCommandHandler_WhenTokenIsRevoked_DetectsReuse_RevokesFamily_AndThrowsUnauthorized()
    {
        // Arrange: A token that has already been rotated/revoked (Replay Attack)
        var token = RefreshToken.Create("user-1", "stolen-hash", DateTime.UtcNow.AddDays(7));
        token.Revoke("Previous rotation", "127.0.0.1", DateTime.UtcNow);

        var refreshRepoMock = new Mock<IRefreshTokenRepository>();
        refreshRepoMock.Setup(r => r.GetByTokenHashAsync("stolen-hash", It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);

        var refreshServiceMock = new Mock<IRefreshTokenService>();
        refreshServiceMock.Setup(s => s.HashToken("stolen-raw-token")).Returns("stolen-hash");

        var unitOfWorkMock = new Mock<IUnitOfWork>();

        var handler = new RefreshTokenCommandHandler(
            refreshRepoMock.Object,
            refreshServiceMock.Object,
            Mock.Of<IIdentityService>(),
            Mock.Of<IOrganizationRepository>(),
            Mock.Of<IJwtTokenService>(),
            unitOfWorkMock.Object);

        // Act
        var act = () => handler.Handle(new RefreshTokenCommand("stolen-raw-token", "attacker-ip"), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*token reuse*");

        // Verify that the entire family was revoked and changes persisted immediately
        refreshRepoMock.Verify(r => r.RevokeTokenFamilyAsync(
            token.TokenFamily,
            It.Is<string>(msg => msg.Contains("reuse", StringComparison.OrdinalIgnoreCase)),
            "attacker-ip",
            It.IsAny<DateTime>(),
            It.IsAny<CancellationToken>()), Times.Once);

        unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // ==========================================
    // 6. REVOCATION & LOGOUT TESTS
    // ==========================================

    [Fact]
    public async Task RevokeTokenCommandHandler_WithValidToken_RevokesToken()
    {
        // Arrange
        var token = RefreshToken.Create("user-1", "hash-to-revoke", DateTime.UtcNow.AddDays(7));
        var refreshRepoMock = new Mock<IRefreshTokenRepository>();
        refreshRepoMock.Setup(r => r.GetByTokenHashAsync("hash-to-revoke", It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);

        var refreshServiceMock = new Mock<IRefreshTokenService>();
        refreshServiceMock.Setup(s => s.HashToken("raw-to-revoke")).Returns("hash-to-revoke");

        var unitOfWorkMock = new Mock<IUnitOfWork>();

        var handler = new RevokeTokenCommandHandler(
            refreshRepoMock.Object,
            refreshServiceMock.Object,
            unitOfWorkMock.Object);

        // Act
        var result = await handler.Handle(
            new RevokeTokenCommand(RawRefreshToken: "raw-to-revoke", CurrentUserId: "user-1"),
            CancellationToken.None);

        // Assert
        result.Succeeded.Should().BeTrue();
        token.IsRevoked.Should().BeTrue();
        refreshRepoMock.Verify(r => r.Update(token), Times.Once);
        unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RevokeTokenCommandHandler_WhenUserDoesNotOwnToken_ThrowsForbiddenException()
    {
        // Arrange
        var token = RefreshToken.Create("user-victim", "hash-victim", DateTime.UtcNow.AddDays(7));
        var refreshRepoMock = new Mock<IRefreshTokenRepository>();
        refreshRepoMock.Setup(r => r.GetByTokenHashAsync("hash-victim", It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);

        var refreshServiceMock = new Mock<IRefreshTokenService>();
        refreshServiceMock.Setup(s => s.HashToken("raw-token")).Returns("hash-victim");

        var handler = new RevokeTokenCommandHandler(
            refreshRepoMock.Object,
            refreshServiceMock.Object,
            Mock.Of<IUnitOfWork>());

        // Act: Attacker tries to revoke victim's token
        var act = () => handler.Handle(new RevokeTokenCommand(
            RawRefreshToken: "raw-token",
            CurrentUserId: "user-attacker"), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>()
            .WithMessage("*do not have permission to revoke this token*");
    }

    [Fact]
    public async Task RevokeTokenCommandHandler_WithRevokeAllSessions_RevokesAllUserTokens()
    {
        // Arrange
        var token1 = RefreshToken.Create("user-alice", "h1", DateTime.UtcNow.AddDays(1));
        var token2 = RefreshToken.Create("user-alice", "h2", DateTime.UtcNow.AddDays(2));

        var refreshRepoMock = new Mock<IRefreshTokenRepository>();
        refreshRepoMock.Setup(r => r.GetActiveByUserIdAsync("user-alice", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { token1, token2 });

        var unitOfWorkMock = new Mock<IUnitOfWork>();

        var handler = new RevokeTokenCommandHandler(
            refreshRepoMock.Object,
            Mock.Of<IRefreshTokenService>(),
            unitOfWorkMock.Object);

        // Act
        var result = await handler.Handle(new RevokeTokenCommand(
            RevokeAllSessions: true,
            CurrentUserId: "user-alice"), CancellationToken.None);

        // Assert
        result.Succeeded.Should().BeTrue();
        token1.IsRevoked.Should().BeTrue();
        token2.IsRevoked.Should().BeTrue();

        refreshRepoMock.Verify(r => r.Update(token1), Times.Once);
        refreshRepoMock.Verify(r => r.Update(token2), Times.Once);
        unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RefreshTokenCommandHandler_WhenConcurrencyConflictOccurs_ThrowsUnauthorizedAndClearsUnitOfWork()
    {
        // Arrange
        var token = RefreshToken.Create("user-1", "hash-1", DateTime.UtcNow.AddDays(7));
        var refreshRepoMock = new Mock<IRefreshTokenRepository>();
        refreshRepoMock.Setup(r => r.GetByTokenHashAsync("incoming-hash", It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);

        var refreshServiceMock = new Mock<IRefreshTokenService>();
        refreshServiceMock.Setup(s => s.HashToken("raw-token")).Returns("incoming-hash");
        refreshServiceMock.Setup(s => s.GenerateRefreshTokenString()).Returns("new-raw");
        refreshServiceMock.Setup(s => s.HashToken("new-raw")).Returns("new-hash");
        refreshServiceMock.SetupGet(s => s.RefreshTokenExpiryDays).Returns(7);

        var identityMock = new Mock<IIdentityService>();
        identityMock.Setup(s => s.GetUserByIdAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserDto("user-1", "U", "1", "u1@b.com", true, DateTime.UtcNow));

        var unitOfWorkMock = new Mock<IUnitOfWork>();
        unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyException("Simulated DbUpdateConcurrencyException"));

        var handler = new RefreshTokenCommandHandler(
            refreshRepoMock.Object,
            refreshServiceMock.Object,
            identityMock.Object,
            Mock.Of<IOrganizationRepository>(),
            Mock.Of<IJwtTokenService>(),
            unitOfWorkMock.Object);

        // Act
        var act = () => handler.Handle(new RefreshTokenCommand("raw-token"), CancellationToken.None);

        // Assert: The losing request is strictly denied and unit of work is cleared
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*concurrent conflict*");

        unitOfWorkMock.Verify(u => u.Clear(), Times.Once);
    }

    [Fact]
    public void JwtTokenService_WhenOrganizationIdIsNull_EmitsNoOrganizationIdClaim()
    {
        // Arrange
        var configMock = new Mock<Microsoft.Extensions.Configuration.IConfiguration>();
        configMock.Setup(c => c["Jwt:Secret"]).Returns("SuperSecretKeyForTestingJwtTokens1234567890!");
        configMock.Setup(c => c["Jwt:ExpiryMinutes"]).Returns("60");
        configMock.Setup(c => c["Jwt:Issuer"]).Returns("BizFlow360.API");
        configMock.Setup(c => c["Jwt:Audience"]).Returns("BizFlow360.Clients");

        var jwtService = new BizFlow360.Infrastructure.Services.JwtTokenService(configMock.Object);

        // Act
        var tokenString = jwtService.GenerateToken(
            userId: "user-1",
            email: "user@bizflow.com",
            name: "Test User",
            organizationId: null,
            roles: Array.Empty<string>(),
            isPlatformAdmin: false);

        // Assert
        var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(tokenString);

        jwt.Claims.Should().NotContain(c => c.Type == "organization_id");
        jwt.Claims.Should().NotContain(c => c.Type == "tenant_id");
        jwt.Claims.First(c => c.Type == System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub).Value.Should().Be("user-1");
    }

    // ==========================================
    // 7. PHASE 4.2 MULTI-ORG REFRESH CONTEXT TESTS
    // ==========================================

    [Fact]
    public async Task RefreshTokenCommandHandler_WithMultipleOrgs_AndOrgASupplied_ReturnsOrgAScopedToken()
    {
        // Arrange
        var userDto = new UserDto("user-1", "Alice", "Smith", "alice@bizflow.com", true, DateTime.UtcNow);
        var orgA = Organization.Create("Org Alpha", "org-alpha", BusinessType.ProfessionalServices, "user-1");
        var orgB = Organization.Create("Org Beta", "org-beta", BusinessType.Retail, "user-1");

        var token = RefreshToken.Create("user-1", "hash-in", DateTime.UtcNow.AddDays(7));

        var refreshRepoMock = new Mock<IRefreshTokenRepository>();
        refreshRepoMock.Setup(r => r.GetByTokenHashAsync("hash-in", It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);

        var refreshServiceMock = new Mock<IRefreshTokenService>();
        refreshServiceMock.Setup(s => s.HashToken("raw-in")).Returns("hash-in");
        refreshServiceMock.Setup(s => s.GenerateRefreshTokenString()).Returns("raw-out");
        refreshServiceMock.Setup(s => s.HashToken("raw-out")).Returns("hash-out");
        refreshServiceMock.SetupGet(s => s.RefreshTokenExpiryDays).Returns(7);

        var identityMock = new Mock<IIdentityService>();
        identityMock.Setup(s => s.GetUserByIdAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(userDto);
        identityMock.Setup(s => s.GetRolesAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<string>());
        identityMock.Setup(s => s.IsPlatformAdminAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var orgRepoMock = new Mock<IOrganizationRepository>();
        orgRepoMock.Setup(r => r.GetUserMembershipsAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { orgA.Members.First(), orgB.Members.First() });
        orgRepoMock.Setup(r => r.GetMembershipAsync(orgA.Id, "user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(orgA.Members.First());
        orgRepoMock.Setup(r => r.GetByIdAsync(orgA.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(orgA);

        var jwtMock = new Mock<IJwtTokenService>();
        jwtMock.Setup(j => j.GenerateToken("user-1", "alice@bizflow.com", "Alice Smith", orgA.Id, It.IsAny<IEnumerable<string>>(), false, null))
            .Returns("jwt-scoped-to-org-a");
        jwtMock.SetupGet(j => j.ExpiryMinutes).Returns(60);

        var unitOfWorkMock = new Mock<IUnitOfWork>();

        var handler = new RefreshTokenCommandHandler(
            refreshRepoMock.Object,
            refreshServiceMock.Object,
            identityMock.Object,
            orgRepoMock.Object,
            jwtMock.Object,
            unitOfWorkMock.Object);

        // Act: Supply Org A as the selection hint
        var command = new RefreshTokenCommand(
            RawRefreshToken: "raw-in",
            IpAddress: "127.0.0.1",
            OrganizationId: orgA.Id);

        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.AccessToken.Should().Be("jwt-scoped-to-org-a");
        result.RefreshToken.Should().Be("raw-out");

        jwtMock.Verify(j => j.GenerateToken("user-1", "alice@bizflow.com", "Alice Smith", orgA.Id, It.IsAny<IEnumerable<string>>(), false, null), Times.Once);
        refreshRepoMock.Verify(r => r.Update(token), Times.Once);
        refreshRepoMock.Verify(r => r.AddAsync(It.Is<RefreshToken>(t => t.TokenHash == "hash-out"), It.IsAny<CancellationToken>()), Times.Once);
        unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RefreshTokenCommandHandler_WithMultipleOrgs_AndOrgBSupplied_ReturnsOrgBScopedToken()
    {
        // Arrange
        var userDto = new UserDto("user-1", "Alice", "Smith", "alice@bizflow.com", true, DateTime.UtcNow);
        var orgA = Organization.Create("Org Alpha", "org-alpha", BusinessType.ProfessionalServices, "user-1");
        var orgB = Organization.Create("Org Beta", "org-beta", BusinessType.Retail, "user-1");

        var token = RefreshToken.Create("user-1", "hash-in", DateTime.UtcNow.AddDays(7));

        var refreshRepoMock = new Mock<IRefreshTokenRepository>();
        refreshRepoMock.Setup(r => r.GetByTokenHashAsync("hash-in", It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);

        var refreshServiceMock = new Mock<IRefreshTokenService>();
        refreshServiceMock.Setup(s => s.HashToken("raw-in")).Returns("hash-in");
        refreshServiceMock.Setup(s => s.GenerateRefreshTokenString()).Returns("raw-out-b");
        refreshServiceMock.Setup(s => s.HashToken("raw-out-b")).Returns("hash-out-b");
        refreshServiceMock.SetupGet(s => s.RefreshTokenExpiryDays).Returns(7);

        var identityMock = new Mock<IIdentityService>();
        identityMock.Setup(s => s.GetUserByIdAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(userDto);
        identityMock.Setup(s => s.GetRolesAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<string>());
        identityMock.Setup(s => s.IsPlatformAdminAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var orgRepoMock = new Mock<IOrganizationRepository>();
        orgRepoMock.Setup(r => r.GetUserMembershipsAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { orgA.Members.First(), orgB.Members.First() });
        orgRepoMock.Setup(r => r.GetMembershipAsync(orgB.Id, "user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(orgB.Members.First());
        orgRepoMock.Setup(r => r.GetByIdAsync(orgB.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(orgB);

        var jwtMock = new Mock<IJwtTokenService>();
        jwtMock.Setup(j => j.GenerateToken("user-1", "alice@bizflow.com", "Alice Smith", orgB.Id, It.IsAny<IEnumerable<string>>(), false, null))
            .Returns("jwt-scoped-to-org-b");
        jwtMock.SetupGet(j => j.ExpiryMinutes).Returns(60);

        var handler = new RefreshTokenCommandHandler(
            refreshRepoMock.Object,
            refreshServiceMock.Object,
            identityMock.Object,
            orgRepoMock.Object,
            jwtMock.Object,
            Mock.Of<IUnitOfWork>());

        // Act: Supply Org B as the selection hint
        var command = new RefreshTokenCommand(
            RawRefreshToken: "raw-in",
            IpAddress: "127.0.0.1",
            OrganizationId: orgB.Id);

        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.AccessToken.Should().Be("jwt-scoped-to-org-b");
        jwtMock.Verify(j => j.GenerateToken("user-1", "alice@bizflow.com", "Alice Smith", orgB.Id, It.IsAny<IEnumerable<string>>(), false, null), Times.Once);
    }

    [Fact]
    public async Task RefreshTokenCommandHandler_WithUnauthorizedOrgId_ThrowsForbiddenException_AndDoesNotRotate()
    {
        // Arrange
        var unauthorizedOrgId = Guid.NewGuid();
        var userDto = new UserDto("user-1", "A", "B", "a@b.com", true, DateTime.UtcNow);
        var token = RefreshToken.Create("user-1", "hash-in", DateTime.UtcNow.AddDays(7));

        var refreshRepoMock = new Mock<IRefreshTokenRepository>();
        refreshRepoMock.Setup(r => r.GetByTokenHashAsync("hash-in", It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);

        var refreshServiceMock = new Mock<IRefreshTokenService>();
        refreshServiceMock.Setup(s => s.HashToken("raw-in")).Returns("hash-in");

        var identityMock = new Mock<IIdentityService>();
        identityMock.Setup(s => s.GetUserByIdAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(userDto);

        var orgRepoMock = new Mock<IOrganizationRepository>();
        orgRepoMock.Setup(r => r.GetUserMembershipsAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<OrganizationMember>());
        orgRepoMock.Setup(r => r.GetMembershipAsync(unauthorizedOrgId, "user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync((OrganizationMember?)null);

        var unitOfWorkMock = new Mock<IUnitOfWork>();

        var handler = new RefreshTokenCommandHandler(
            refreshRepoMock.Object,
            refreshServiceMock.Object,
            identityMock.Object,
            orgRepoMock.Object,
            Mock.Of<IJwtTokenService>(),
            unitOfWorkMock.Object);

        // Act: Supply an unauthorized organization ID
        var act = () => handler.Handle(new RefreshTokenCommand("raw-in", "127.0.0.1", unauthorizedOrgId), CancellationToken.None);

        // Assert: Strictly rejected; no credentials issued; no token rotation persisted
        await act.Should().ThrowAsync<ForbiddenException>()
            .WithMessage("*not have active access*");

        token.IsRevoked.Should().BeFalse();
        refreshRepoMock.Verify(r => r.Update(It.IsAny<RefreshToken>()), Times.Never);
        refreshRepoMock.Verify(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Never);
        unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RefreshTokenCommandHandler_WithSuspendedOrg_ThrowsForbiddenException_AndDoesNotRotate()
    {
        // Arrange
        var suspendedOrgId = Guid.NewGuid();
        var userDto = new UserDto("user-1", "A", "B", "a@b.com", true, DateTime.UtcNow);
        var token = RefreshToken.Create("user-1", "hash-in", DateTime.UtcNow.AddDays(7));

        var suspendedOrg = Organization.Create("Suspended Org", "suspended-org", BusinessType.Retail, "other-owner");
        suspendedOrg.Suspend("Payment default");

        var member = OrganizationMember.Create(suspendedOrgId, "user-1", MemberRole.Staff);

        var refreshRepoMock = new Mock<IRefreshTokenRepository>();
        refreshRepoMock.Setup(r => r.GetByTokenHashAsync("hash-in", It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);

        var refreshServiceMock = new Mock<IRefreshTokenService>();
        refreshServiceMock.Setup(s => s.HashToken("raw-in")).Returns("hash-in");

        var identityMock = new Mock<IIdentityService>();
        identityMock.Setup(s => s.GetUserByIdAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(userDto);

        var orgRepoMock = new Mock<IOrganizationRepository>();
        orgRepoMock.Setup(r => r.GetUserMembershipsAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { member });
        orgRepoMock.Setup(r => r.GetMembershipAsync(suspendedOrgId, "user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(member);
        orgRepoMock.Setup(r => r.GetByIdAsync(suspendedOrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(suspendedOrg);

        var unitOfWorkMock = new Mock<IUnitOfWork>();

        var handler = new RefreshTokenCommandHandler(
            refreshRepoMock.Object,
            refreshServiceMock.Object,
            identityMock.Object,
            orgRepoMock.Object,
            Mock.Of<IJwtTokenService>(),
            unitOfWorkMock.Object);

        // Act
        var act = () => handler.Handle(new RefreshTokenCommand("raw-in", "127.0.0.1", suspendedOrgId), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>()
            .WithMessage("*not active*");

        token.IsRevoked.Should().BeFalse();
        unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RefreshTokenCommandHandler_WithInactiveMembership_ThrowsForbiddenException_AndDoesNotRotate()
    {
        // Arrange
        var orgId = Guid.NewGuid();
        var userDto = new UserDto("user-1", "A", "B", "a@b.com", true, DateTime.UtcNow);
        var token = RefreshToken.Create("user-1", "hash-in", DateTime.UtcNow.AddDays(7));

        var member = OrganizationMember.Create(orgId, "user-1", MemberRole.Staff);
        member.Deactivate(); // Inactive membership

        var refreshRepoMock = new Mock<IRefreshTokenRepository>();
        refreshRepoMock.Setup(r => r.GetByTokenHashAsync("hash-in", It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);

        var refreshServiceMock = new Mock<IRefreshTokenService>();
        refreshServiceMock.Setup(s => s.HashToken("raw-in")).Returns("hash-in");

        var identityMock = new Mock<IIdentityService>();
        identityMock.Setup(s => s.GetUserByIdAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(userDto);

        var orgRepoMock = new Mock<IOrganizationRepository>();
        orgRepoMock.Setup(r => r.GetMembershipAsync(orgId, "user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(member);

        var unitOfWorkMock = new Mock<IUnitOfWork>();

        var handler = new RefreshTokenCommandHandler(
            refreshRepoMock.Object,
            refreshServiceMock.Object,
            identityMock.Object,
            orgRepoMock.Object,
            Mock.Of<IJwtTokenService>(),
            unitOfWorkMock.Object);

        // Act
        var act = () => handler.Handle(new RefreshTokenCommand("raw-in", "127.0.0.1", orgId), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>()
            .WithMessage("*not have active access*");

        token.IsRevoked.Should().BeFalse();
        unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RefreshTokenCommandHandler_WhenOrgOmitted_WithSingleOrg_ReturnsScopedToken()
    {
        // Arrange
        var userDto = new UserDto("user-1", "U", "1", "u1@b.com", true, DateTime.UtcNow);
        var singleOrg = Organization.Create("Solo Org", "solo-org", BusinessType.Retail, "user-1");
        var token = RefreshToken.Create("user-1", "hash-in", DateTime.UtcNow.AddDays(7));

        var refreshRepoMock = new Mock<IRefreshTokenRepository>();
        refreshRepoMock.Setup(r => r.GetByTokenHashAsync("hash-in", It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);

        var refreshServiceMock = new Mock<IRefreshTokenService>();
        refreshServiceMock.Setup(s => s.HashToken("raw-in")).Returns("hash-in");
        refreshServiceMock.Setup(s => s.GenerateRefreshTokenString()).Returns("raw-out");
        refreshServiceMock.Setup(s => s.HashToken("raw-out")).Returns("hash-out");
        refreshServiceMock.SetupGet(s => s.RefreshTokenExpiryDays).Returns(7);

        var identityMock = new Mock<IIdentityService>();
        identityMock.Setup(s => s.GetUserByIdAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(userDto);
        identityMock.Setup(s => s.GetRolesAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<string>());
        identityMock.Setup(s => s.IsPlatformAdminAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var orgRepoMock = new Mock<IOrganizationRepository>();
        orgRepoMock.Setup(r => r.GetUserMembershipsAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { singleOrg.Members.First() });

        var jwtMock = new Mock<IJwtTokenService>();
        jwtMock.Setup(j => j.GenerateToken("user-1", "u1@b.com", "U 1", singleOrg.Id, It.IsAny<IEnumerable<string>>(), false, null))
            .Returns("jwt-single-scoped");
        jwtMock.SetupGet(j => j.ExpiryMinutes).Returns(60);

        var handler = new RefreshTokenCommandHandler(
            refreshRepoMock.Object,
            refreshServiceMock.Object,
            identityMock.Object,
            orgRepoMock.Object,
            jwtMock.Object,
            Mock.Of<IUnitOfWork>());

        // Act: OrganizationId is omitted (null)
        var result = await handler.Handle(new RefreshTokenCommand("raw-in"), CancellationToken.None);

        // Assert: Automatically retains single-org scope
        result.AccessToken.Should().Be("jwt-single-scoped");
        jwtMock.Verify(j => j.GenerateToken("user-1", "u1@b.com", "U 1", singleOrg.Id, It.IsAny<IEnumerable<string>>(), false, null), Times.Once);
    }

    [Fact]
    public async Task RefreshTokenCommandHandler_WhenOrgOmitted_WithMultipleOrgs_ReturnsUnscopedToken()
    {
        // Arrange
        var userDto = new UserDto("user-1", "U", "1", "u1@b.com", true, DateTime.UtcNow);
        var org1 = Organization.Create("Org 1", "org-1", BusinessType.Retail, "user-1");
        var org2 = Organization.Create("Org 2", "org-2", BusinessType.Manufacturing, "user-1");
        var token = RefreshToken.Create("user-1", "hash-in", DateTime.UtcNow.AddDays(7));

        var refreshRepoMock = new Mock<IRefreshTokenRepository>();
        refreshRepoMock.Setup(r => r.GetByTokenHashAsync("hash-in", It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);

        var refreshServiceMock = new Mock<IRefreshTokenService>();
        refreshServiceMock.Setup(s => s.HashToken("raw-in")).Returns("hash-in");
        refreshServiceMock.Setup(s => s.GenerateRefreshTokenString()).Returns("raw-out");
        refreshServiceMock.Setup(s => s.HashToken("raw-out")).Returns("hash-out");
        refreshServiceMock.SetupGet(s => s.RefreshTokenExpiryDays).Returns(7);

        var identityMock = new Mock<IIdentityService>();
        identityMock.Setup(s => s.GetUserByIdAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(userDto);
        identityMock.Setup(s => s.GetRolesAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<string>());
        identityMock.Setup(s => s.IsPlatformAdminAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var orgRepoMock = new Mock<IOrganizationRepository>();
        orgRepoMock.Setup(r => r.GetUserMembershipsAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { org1.Members.First(), org2.Members.First() });

        var jwtMock = new Mock<IJwtTokenService>();
        jwtMock.Setup(j => j.GenerateToken("user-1", "u1@b.com", "U 1", null, It.IsAny<IEnumerable<string>>(), false, null))
            .Returns("jwt-unscoped-multi");
        jwtMock.SetupGet(j => j.ExpiryMinutes).Returns(60);

        var handler = new RefreshTokenCommandHandler(
            refreshRepoMock.Object,
            refreshServiceMock.Object,
            identityMock.Object,
            orgRepoMock.Object,
            jwtMock.Object,
            Mock.Of<IUnitOfWork>());

        // Act: OrganizationId is omitted (null)
        var result = await handler.Handle(new RefreshTokenCommand("raw-in"), CancellationToken.None);

        // Assert: Unscoped token returned (organizationId: null)
        result.AccessToken.Should().Be("jwt-unscoped-multi");
        jwtMock.Verify(j => j.GenerateToken("user-1", "u1@b.com", "U 1", null, It.IsAny<IEnumerable<string>>(), false, null), Times.Once);
    }

    [Fact]
    public void RefreshTokenRequest_DoesNotExposeUserIdOrRoleProperties()
    {
        // Verify via reflection that the client-facing RefreshTokenRequest does NOT accept UserId or roles
        var properties = typeof(RefreshTokenRequest).GetProperties();
        properties.Should().NotContain(p => p.Name.Contains("User", StringComparison.OrdinalIgnoreCase));
        properties.Should().NotContain(p => p.Name.Contains("Role", StringComparison.OrdinalIgnoreCase));
        properties.Should().NotContain(p => p.Name.Contains("Admin", StringComparison.OrdinalIgnoreCase));
        properties.Should().Contain(p => p.Name == "RefreshToken");
        properties.Should().Contain(p => p.Name == "OrganizationId");
    }
}
