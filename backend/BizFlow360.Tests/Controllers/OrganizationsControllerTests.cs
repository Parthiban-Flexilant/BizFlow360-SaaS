using System.Security.Claims;
using BizFlow360.API.Controllers;
using BizFlow360.Application.Auth.Commands.Login;
using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Organizations.Queries.GetUserOrganizations;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace BizFlow360.Tests.Controllers;

public class OrganizationsControllerTests
{
    private static (OrganizationsController Controller, Mock<IMediator> MediatorMock) CreateController(string? userId = null)
    {
        var mediatorMock = new Mock<IMediator>();
        var controller = new OrganizationsController(mediatorMock.Object);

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
    public void GetMyOrganizations_RequiresAuthorizeAttribute()
    {
        var method = typeof(OrganizationsController).GetMethod(nameof(OrganizationsController.GetMyOrganizations));
        method.Should().NotBeNull();
        method!.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true).Should().NotBeEmpty();
    }

    [Fact]
    public async Task GetMyOrganizations_WhenUnauthenticated_ThrowsUnauthorizedAccessException()
    {
        var (controller, _) = CreateController(userId: null);

        var act = () => controller.GetMyOrganizations(CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*identity claim not found*");
    }

    [Fact]
    public async Task GetMyOrganizations_DerivesUserIdExclusivelyFromClaimsPrincipal()
    {
        const string claimsUserId = "user-claims-org-123";
        var (controller, mediatorMock) = CreateController(userId: claimsUserId);

        var sampleOrgs = new List<OrganizationMembershipDto>
        {
            new(Guid.NewGuid(), "Org Alpha", "org-alpha", "Owner"),
            new(Guid.NewGuid(), "Org Beta", "org-beta", "Admin")
        }.AsReadOnly();

        mediatorMock.Setup(m => m.Send(It.IsAny<GetUserOrganizationsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(sampleOrgs);

        // Act
        var actionResult = await controller.GetMyOrganizations(CancellationToken.None);

        // Assert
        actionResult.Should().BeOfType<OkObjectResult>();
        var okResult = (OkObjectResult)actionResult;
        okResult.Value.Should().BeOfType<ApiResponse<IReadOnlyList<OrganizationMembershipDto>>>();

        var response = (ApiResponse<IReadOnlyList<OrganizationMembershipDto>>)okResult.Value!;
        response.Success.Should().BeTrue();
        response.Data.Should().HaveCount(2);

        // Verify that UserId came exclusively from ClaimsPrincipal
        mediatorMock.Verify(m => m.Send(
            It.Is<GetUserOrganizationsQuery>(q => q.UserId == claimsUserId),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
