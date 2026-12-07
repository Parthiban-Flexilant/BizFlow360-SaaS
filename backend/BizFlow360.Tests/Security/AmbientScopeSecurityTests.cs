using System.Security.Claims;
using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Infrastructure;
using BizFlow360.Infrastructure.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace BizFlow360.Tests.Security;

/// <summary>
/// Security tests proving ambient organization scope isolation, lifetime boundaries,
/// absolute JWT claim precedence, and prevention of cross-request state leakage.
/// </summary>
public class AmbientScopeSecurityTests
{
    private static (DefaultHttpContext httpContext, Mock<IHttpContextAccessor> accessorMock) CreateHttpContext()
    {
        var httpContext = new DefaultHttpContext();
        var accessorMock = new Mock<IHttpContextAccessor>();
        accessorMock.Setup(a => a.HttpContext).Returns(httpContext);
        return (httpContext, accessorMock);
    }

    [Fact]
    public void AmbientScope_CannotBeSetFromRequestHeadersOrQuery()
    {
        // Arrange
        var spoofedId = Guid.NewGuid();
        var (httpContext, accessorMock) = CreateHttpContext();
        httpContext.Request.Headers["X-Organization-Id"] = spoofedId.ToString();
        httpContext.Request.QueryString = new QueryString($"?organization_id={spoofedId}");

        var service = new CurrentOrganizationService(accessorMock.Object);

        // Act & Assert
        service.OrganizationId.Should().BeNull("Client-supplied headers and query strings must never set ambient scope");
        var act = () => service.GetCurrentOrganizationId();
        act.Should().Throw<ForbiddenException>();
    }

    [Fact]
    public void AmbientScope_HttpRequestsCannotInheritAmbientFromAnotherRequest()
    {
        // Arrange: Request 1 establishes request-bound ambient scope (e.g. during onboarding)
        var orgId1 = Guid.NewGuid();
        var (httpContext1, accessorMock1) = CreateHttpContext();
        var service1 = new CurrentOrganizationService(accessorMock1.Object);

        using (service1.SetCurrentOrganization(orgId1))
        {
            service1.OrganizationId.Should().Be(orgId1);

            // Act: Request 2 arrives concurrently or afterwards with an unscoped/unauthenticated context
            var (httpContext2, accessorMock2) = CreateHttpContext();
            var service2 = new CurrentOrganizationService(accessorMock2.Object);

            // Assert: Request 2 must NOT inherit Request 1's ambient organization context
            service2.OrganizationId.Should().BeNull("Request 2 must never inherit ambient context from Request 1");
            var act = () => service2.GetCurrentOrganizationId();
            act.Should().Throw<ForbiddenException>();
        }
    }

    [Fact]
    public async Task AmbientScope_IsIsolatedAcrossConcurrentAsyncRequests()
    {
        // Arrange: 20 concurrent background workers executing concurrently
        const int concurrencyLevel = 20;
        var tasks = new Task[concurrencyLevel];

        for (int i = 0; i < concurrencyLevel; i++)
        {
            var expectedOrgId = Guid.NewGuid();

            tasks[i] = Task.Run(async () =>
            {
                var accessorMock = new Mock<IHttpContextAccessor>();
                accessorMock.Setup(a => a.HttpContext).Returns((HttpContext?)null);
                var service = new CurrentOrganizationService(accessorMock.Object);

                using (service.SetCurrentOrganization(expectedOrgId))
                {
                    // Introduce async jitter to ensure interleaved execution
                    await Task.Delay(Random.Shared.Next(10, 50));

                    // Assert: Each async branch must resolve its exact assigned GUID without cross-talk
                    service.OrganizationId.Should().Be(expectedOrgId);
                    service.GetCurrentOrganizationId().Should().Be(expectedOrgId);
                }

                // Verify clean teardown
                service.OrganizationId.Should().BeNull();
            });
        }

        // Act & Assert
        await Task.WhenAll(tasks);
    }

    [Fact]
    public void AmbientScope_AlwaysRestoredViaUsingScope_EvenWhenExceptionThrown()
    {
        // Arrange
        var initialId = Guid.NewGuid();
        var temporaryId = Guid.NewGuid();
        var accessorMock = new Mock<IHttpContextAccessor>();
        accessorMock.Setup(a => a.HttpContext).Returns((HttpContext?)null);
        var service = new CurrentOrganizationService(accessorMock.Object);

        using (service.SetCurrentOrganization(initialId))
        {
            service.OrganizationId.Should().Be(initialId);

            // Act: Scope nested and throws exception
            var act = () =>
            {
                using (service.SetCurrentOrganization(temporaryId))
                {
                    service.OrganizationId.Should().Be(temporaryId);
                    throw new InvalidOperationException("Simulation of mid-operation failure");
                }
            };

            act.Should().Throw<InvalidOperationException>();

            // Assert: Prior ambient context must be cleanly restored
            service.OrganizationId.Should().Be(initialId);
        }

        // Reverts to null after outer using block
        service.OrganizationId.Should().BeNull();
    }

    [Fact]
    public void AmbientScope_AuthenticatedHttpRequestCannotBeOverriddenByAmbientState()
    {
        // Arrange: User has authenticated JWT with OrgA
        var authenticatedOrgId = Guid.NewGuid();
        var attemptedAmbientId = Guid.NewGuid();
        authenticatedOrgId.Should().NotBe(attemptedAmbientId);

        var (httpContext, accessorMock) = CreateHttpContext();
        var identity = new ClaimsIdentity(
            [new Claim("organization_id", authenticatedOrgId.ToString())],
            "TestAuth");
        httpContext.User = new ClaimsPrincipal(identity);

        var service = new CurrentOrganizationService(accessorMock.Object);

        // Act: Code or background invocation attempts to set an ambient organization
        using (service.SetCurrentOrganization(attemptedAmbientId))
        {
            // Assert: Authenticated JWT claims take absolute precedence for HTTP requests!
            service.OrganizationId.Should().Be(authenticatedOrgId,
                "Authenticated JWT claims must take absolute precedence over ambient state");
            service.OrganizationId.Should().NotBe(attemptedAmbientId);
            service.GetCurrentOrganizationId().Should().Be(authenticatedOrgId);
        }
    }

    [Fact]
    public void AmbientScope_MissingOrganizationClaimCannotBecomeAuthorizedByStaleAmbientValue()
    {
        // Arrange: Unscoped authenticated user (e.g. multi-org user who has not selected an organization)
        var (httpContext, accessorMock) = CreateHttpContext();
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, "user-multi-org"),
                new Claim("sub", "user-multi-org")
            ],
            "TestAuth");
        httpContext.User = new ClaimsPrincipal(identity);

        // Simulate a background job setting an ambient AsyncLocal on the same thread/process
        var bgAccessorMock = new Mock<IHttpContextAccessor>();
        bgAccessorMock.Setup(a => a.HttpContext).Returns((HttpContext?)null);
        var bgService = new CurrentOrganizationService(bgAccessorMock.Object);

        var bgOrgId = Guid.NewGuid();
        using (bgService.SetCurrentOrganization(bgOrgId))
        {
            // Now the HTTP request executes
            var httpService = new CurrentOrganizationService(accessorMock.Object);

            // Assert: The HTTP request has NO organization claim in JWT and was not explicitly scoped in HttpContext.Items.
            // It MUST NOT adopt the background job's ambient value!
            httpService.OrganizationId.Should().BeNull(
                "An HTTP request with missing organization claims cannot become authorized by unrelated ambient state");

            var act = () => httpService.GetCurrentOrganizationId();
            act.Should().Throw<ForbiddenException>()
                .WithMessage("*No active organization context found*");
        }
    }

    [Fact]
    public void AmbientScope_DependencyInjectionLifetimeIsScoped()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "Server=localhost;Database=Dummy;Trusted_Connection=True;",
            ["Jwt:Secret"] = "a_very_secret_key_that_is_at_least_32_bytes_long_12345!"
        }).Build();

        services.AddInfrastructure(configuration);

        // Act & Assert
        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(ICurrentOrganizationService));
        descriptor.Should().NotBeNull();
        descriptor!.Lifetime.Should().Be(ServiceLifetime.Scoped,
            "ICurrentOrganizationService must be Scoped to prevent cross-request leakage");
    }
}
