using System.Reflection;
using System.Security.Claims;
using BizFlow360.API.Controllers;
using BizFlow360.Application.Auth.Commands.Login;
using BizFlow360.Application.Auth.Commands.RefreshToken;
using BizFlow360.Application.Auth.Commands.Register;
using BizFlow360.Application.Auth.Commands.RevokeToken;
using BizFlow360.Application.Auth.Commands.SelectOrganization;
using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Organizations.Commands.OnboardOrganization;
using BizFlow360.Domain.Enums;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace BizFlow360.Tests.Controllers;

public class AuthControllerTests
{
    private static (AuthController Controller, Mock<IMediator> MediatorMock) CreateController(string? userId = null)
    {
        var mediatorMock = new Mock<IMediator>();
        var controller = new AuthController(mediatorMock.Object);

        var httpContext = new DefaultHttpContext();
        if (!string.IsNullOrWhiteSpace(userId))
        {
            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim("sub", userId)
            }, "TestAuth");

            httpContext.User = new ClaimsPrincipal(identity);
        }

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };

        return (controller, mediatorMock);
    }

    [Fact]
    public void Endpoints_HaveExpectedAuthorizationAttributes()
    {
        // 1. SelectOrganization requires [Authorize]
        var selectMethod = typeof(AuthController).GetMethod(nameof(AuthController.SelectOrganization));
        selectMethod.Should().NotBeNull();
        selectMethod!.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true).Should().NotBeEmpty();
        selectMethod.GetCustomAttributes(typeof(AllowAnonymousAttribute), inherit: true).Should().BeEmpty();

        // 2. OnboardOrganization requires [Authorize]
        var onboardMethod = typeof(AuthController).GetMethod(nameof(AuthController.OnboardOrganization));
        onboardMethod.Should().NotBeNull();
        onboardMethod!.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true).Should().NotBeEmpty();
        onboardMethod.GetCustomAttributes(typeof(AllowAnonymousAttribute), inherit: true).Should().BeEmpty();

        // 3. Logout requires [Authorize]
        var logoutMethod = typeof(AuthController).GetMethod(nameof(AuthController.Logout));
        logoutMethod.Should().NotBeNull();
        logoutMethod!.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true).Should().NotBeEmpty();
        logoutMethod.GetCustomAttributes(typeof(AllowAnonymousAttribute), inherit: true).Should().BeEmpty();

        // 4. Register, Login, Refresh must be publicly accessible [AllowAnonymous]
        var registerMethod = typeof(AuthController).GetMethod(nameof(AuthController.Register));
        registerMethod!.GetCustomAttributes(typeof(AllowAnonymousAttribute), inherit: true).Should().NotBeEmpty();

        var loginMethod = typeof(AuthController).GetMethod(nameof(AuthController.Login));
        loginMethod!.GetCustomAttributes(typeof(AllowAnonymousAttribute), inherit: true).Should().NotBeEmpty();

        var refreshMethod = typeof(AuthController).GetMethod(nameof(AuthController.Refresh));
        refreshMethod!.GetCustomAttributes(typeof(AllowAnonymousAttribute), inherit: true).Should().NotBeEmpty();
    }

    [Fact]
    public async Task SelectOrganization_WhenUnauthenticated_ThrowsUnauthorizedAccessException()
    {
        // Arrange: Controller without authenticated claims
        var (controller, _) = CreateController(userId: null);
        var request = new SelectOrganizationRequest(Guid.NewGuid(), "raw-refresh-token");

        // Act
        var act = () => controller.SelectOrganization(request, CancellationToken.None);

        // Assert: Throws UnauthorizedAccessException if identity claim is missing
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*identity claim not found*");
    }

    [Fact]
    public async Task SelectOrganization_DerivesUserIdExclusivelyFromClaimsPrincipal()
    {
        // Arrange
        const string claimsUserId = "user-claims-id-123";
        var (controller, mediatorMock) = CreateController(userId: claimsUserId);

        var targetOrgId = Guid.NewGuid();
        var request = new SelectOrganizationRequest(targetOrgId, "current-raw-refresh");

        var expectedResult = new SelectOrganizationResult(
            AccessToken: "new-access-token",
            RefreshToken: "new-refresh-token",
            AccessTokenExpiresAtUtc: DateTime.UtcNow.AddMinutes(60),
            RefreshTokenExpiresAtUtc: DateTime.UtcNow.AddDays(7),
            User: new UserInfoDto(claimsUserId, "u@b.com", "U B", false),
            SelectedOrganization: new OrganizationInfoDto(targetOrgId, "Target Org", "target-org", "Member"));

        mediatorMock.Setup(m => m.Send(It.IsAny<SelectOrganizationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResult);

        // Act
        var actionResult = await controller.SelectOrganization(request, CancellationToken.None);

        // Assert
        actionResult.Should().BeOfType<OkObjectResult>();
        var okResult = (OkObjectResult)actionResult;
        okResult.Value.Should().BeOfType<ApiResponse<SelectOrganizationResult>>();

        // Verify that UserId in SelectOrganizationCommand was bound strictly from the authenticated ClaimsPrincipal
        mediatorMock.Verify(m => m.Send(
            It.Is<SelectOrganizationCommand>(c =>
                c.UserId == claimsUserId &&
                c.OrganizationId == targetOrgId &&
                c.CurrentRefreshToken == "current-raw-refresh"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SelectOrganization_WhenMembershipInvalid_PropagatesForbiddenException()
    {
        // Arrange
        var (controller, mediatorMock) = CreateController(userId: "user-1");
        var request = new SelectOrganizationRequest(Guid.NewGuid(), "current-raw-refresh");

        mediatorMock.Setup(m => m.Send(It.IsAny<SelectOrganizationCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ForbiddenException("You do not have active access to the specified organization."));

        // Act
        var act = () => controller.SelectOrganization(request, CancellationToken.None);

        // Assert: Exception is propagated for GlobalExceptionMiddleware to map to 403 Forbidden
        await act.Should().ThrowAsync<ForbiddenException>()
            .WithMessage("*not have active access*");
    }

    [Fact]
    public async Task OnboardOrganization_DerivesUserIdExclusivelyFromClaimsPrincipal()
    {
        // Arrange
        const string claimsUserId = "creator-claims-456";
        var (controller, mediatorMock) = CreateController(userId: claimsUserId);

        var request = new OnboardOrganizationRequest(
            Name: "New Enterprise",
            Slug: "new-enterprise",
            BusinessType: BusinessType.ProfessionalServices,
            Currency: "USD");

        var expectedResult = new OnboardOrganizationResult(
            OrganizationId: Guid.NewGuid(),
            Name: "New Enterprise",
            Slug: "new-enterprise",
            MainBranchId: Guid.NewGuid(),
            OwnerMembershipId: Guid.NewGuid());

        mediatorMock.Setup(m => m.Send(It.IsAny<OnboardOrganizationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResult);

        // Act
        var actionResult = await controller.OnboardOrganization(request, CancellationToken.None);

        // Assert
        actionResult.Should().BeOfType<OkObjectResult>();

        // Verify that the UserId was strictly populated from claims
        mediatorMock.Verify(m => m.Send(
            It.Is<OnboardOrganizationCommand>(c => c.UserId == claimsUserId && c.Slug == "new-enterprise"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Refresh_ForwardsRawTokenAndUntrustedOrganizationIdHint()
    {
        // Arrange
        var (controller, mediatorMock) = CreateController();
        var orgHint = Guid.NewGuid();
        var request = new RefreshTokenRequest("raw-refresh-input", orgHint);

        var expectedResult = new RefreshTokenResult(
            AccessToken: "rotated-jwt",
            RefreshToken: "new-raw-refresh",
            AccessTokenExpiresAtUtc: DateTime.UtcNow.AddMinutes(60),
            RefreshTokenExpiresAtUtc: DateTime.UtcNow.AddDays(7));

        mediatorMock.Setup(m => m.Send(It.IsAny<RefreshTokenCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResult);

        // Act
        var actionResult = await controller.Refresh(request, CancellationToken.None);

        // Assert
        actionResult.Should().BeOfType<OkObjectResult>();

        mediatorMock.Verify(m => m.Send(
            It.Is<RefreshTokenCommand>(c => c.RawRefreshToken == "raw-refresh-input" && c.OrganizationId == orgHint),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Logout_RevokesSuppliedToken_AndDoesNotClaimSuccessOnFailure()
    {
        // Arrange
        const string claimsUserId = "user-logout-789";
        var (controller, mediatorMock) = CreateController(userId: claimsUserId);

        var request = new LogoutRequest(RefreshToken: "token-to-revoke", RevokeAllSessions: false);

        mediatorMock.Setup(m => m.Send(It.IsAny<RevokeTokenCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ForbiddenException("You do not have permission to revoke this token."));

        // Act
        var act = () => controller.Logout(request, CancellationToken.None);

        // Assert: Does not claim success; error propagates
        await act.Should().ThrowAsync<ForbiddenException>();

        mediatorMock.Verify(m => m.Send(
            It.Is<RevokeTokenCommand>(c => c.CurrentUserId == claimsUserId && c.RawRefreshToken == "token-to-revoke"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void RequestDtos_CannotAcceptPrivilegeOrAdminOrUserFields()
    {
        // 1. SelectOrganizationRequest: No UserId, Role, or Admin
        var selectProps = typeof(SelectOrganizationRequest).GetProperties();
        selectProps.Should().NotContain(p => p.Name.Contains("User", StringComparison.OrdinalIgnoreCase));
        selectProps.Should().NotContain(p => p.Name.Contains("Role", StringComparison.OrdinalIgnoreCase));
        selectProps.Should().NotContain(p => p.Name.Contains("Admin", StringComparison.OrdinalIgnoreCase));
        selectProps.Should().NotContain(p => p.Name.Contains("Tenant", StringComparison.OrdinalIgnoreCase));

        // 2. OnboardOrganizationRequest: No UserId, Role, or Admin
        var onboardProps = typeof(OnboardOrganizationRequest).GetProperties();
        onboardProps.Should().NotContain(p => p.Name.Contains("User", StringComparison.OrdinalIgnoreCase));
        onboardProps.Should().NotContain(p => p.Name.Contains("Role", StringComparison.OrdinalIgnoreCase));
        onboardProps.Should().NotContain(p => p.Name.Contains("Admin", StringComparison.OrdinalIgnoreCase));
        onboardProps.Should().NotContain(p => p.Name.Contains("Tenant", StringComparison.OrdinalIgnoreCase));

        // 3. RefreshTokenRequest: No UserId, Role, or Admin
        var refreshProps = typeof(RefreshTokenRequest).GetProperties();
        refreshProps.Should().NotContain(p => p.Name.Contains("User", StringComparison.OrdinalIgnoreCase));
        refreshProps.Should().NotContain(p => p.Name.Contains("Role", StringComparison.OrdinalIgnoreCase));
        refreshProps.Should().NotContain(p => p.Name.Contains("Admin", StringComparison.OrdinalIgnoreCase));
        refreshProps.Should().NotContain(p => p.Name.Contains("Tenant", StringComparison.OrdinalIgnoreCase));

        // 4. RegisterCommand: No Role, Admin, Organization, or Tenant
        var registerProps = typeof(RegisterCommand).GetProperties();
        registerProps.Should().NotContain(p => p.Name.Contains("Role", StringComparison.OrdinalIgnoreCase));
        registerProps.Should().NotContain(p => p.Name.Contains("Admin", StringComparison.OrdinalIgnoreCase));
        registerProps.Should().NotContain(p => p.Name.Contains("Organization", StringComparison.OrdinalIgnoreCase));
        registerProps.Should().NotContain(p => p.Name.Contains("Tenant", StringComparison.OrdinalIgnoreCase));
    }
}
