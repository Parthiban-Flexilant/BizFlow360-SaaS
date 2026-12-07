using System.Security.Claims;
using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Infrastructure.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Xunit;

namespace BizFlow360.Tests.Security;

/// <summary>
/// Security tests proving that OrganizationId and TenantId remain strictly independent identifiers
/// and that Organization context is resolved exclusively from the authenticated 'organization_id' claim.
/// </summary>
public class TenantSeparationSecurityTests
{
    private static (DefaultHttpContext httpContext, Mock<IHttpContextAccessor> accessorMock) CreateHttpContext()
    {
        var httpContext = new DefaultHttpContext();
        var accessorMock = new Mock<IHttpContextAccessor>();
        accessorMock.Setup(a => a.HttpContext).Returns(httpContext);
        return (httpContext, accessorMock);
    }

    [Fact]
    public void OrganizationId_WithValidOrganizationIdClaim_ResolvesCorrectOrganization()
    {
        // Arrange
        var expectedOrgId = Guid.NewGuid();
        var (httpContext, accessorMock) = CreateHttpContext();
        var identity = new ClaimsIdentity(
            [new Claim("organization_id", expectedOrgId.ToString())],
            "TestAuth");
        httpContext.User = new ClaimsPrincipal(identity);

        var service = new CurrentOrganizationService(accessorMock.Object);

        // Act
        var resolvedOrgId = service.OrganizationId;
        var directOrgId = service.GetCurrentOrganizationId();

        // Assert
        resolvedOrgId.Should().Be(expectedOrgId);
        directOrgId.Should().Be(expectedOrgId);
    }

    [Fact]
    public void OrganizationId_WithOnlyTenantIdClaim_CannotEstablishOrganizationContext()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var (httpContext, accessorMock) = CreateHttpContext();
        var identity = new ClaimsIdentity(
            [new Claim("tenant_id", tenantId.ToString())],
            "TestAuth");
        httpContext.User = new ClaimsPrincipal(identity);

        var service = new CurrentOrganizationService(accessorMock.Object);

        // Act & Assert
        service.OrganizationId.Should().BeNull(
            "tenant_id claim must never fall back or be substituted for OrganizationId");

        var act = () => service.GetCurrentOrganizationId();
        act.Should().Throw<ForbiddenException>()
            .WithMessage("*No active organization context found*");
    }

    [Fact]
    public void OrganizationId_WithOnlyGroupSidClaim_CannotEstablishOrganizationContext()
    {
        // Arrange
        var groupSidId = Guid.NewGuid();
        var (httpContext, accessorMock) = CreateHttpContext();
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.GroupSid, groupSidId.ToString())],
            "TestAuth");
        httpContext.User = new ClaimsPrincipal(identity);

        var service = new CurrentOrganizationService(accessorMock.Object);

        // Act & Assert
        service.OrganizationId.Should().BeNull(
            "ClaimTypes.GroupSid must never fall back or be substituted for OrganizationId");

        var act = () => service.GetCurrentOrganizationId();
        act.Should().Throw<ForbiddenException>()
            .WithMessage("*No active organization context found*");
    }

    [Fact]
    public void OrganizationId_WithUnscopedToken_CannotAccessOrganizationScopedOperations()
    {
        // Arrange: Unscoped token with user identity but no organization_id
        var (httpContext, accessorMock) = CreateHttpContext();
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, "user-unscoped-1"),
                new Claim("sub", "user-unscoped-1"),
                new Claim(ClaimTypes.Email, "user@test.com")
            ],
            "TestAuth");
        httpContext.User = new ClaimsPrincipal(identity);

        var service = new CurrentOrganizationService(accessorMock.Object);

        // Act & Assert
        service.IsAuthenticated.Should().BeTrue();
        service.OrganizationId.Should().BeNull();

        var act = () => service.GetCurrentOrganizationId();
        act.Should().Throw<ForbiddenException>()
            .WithMessage("*Access denied: No active organization context found*");
    }

    [Fact]
    public void OrganizationId_WithClientSuppliedHeader_CannotOverrideOrEstablishOrganizationContext()
    {
        // Arrange
        var genuineOrgId = Guid.NewGuid();
        var spoofedOrgId = Guid.NewGuid();
        var (httpContext, accessorMock) = CreateHttpContext();

        // Client sends malicious/spoofed headers
        httpContext.Request.Headers["X-Organization-Id"] = spoofedOrgId.ToString();
        httpContext.Request.Headers["OrganizationId"] = spoofedOrgId.ToString();

        // 1. When authenticated with genuine organization_id claim
        var genuineIdentity = new ClaimsIdentity(
            [new Claim("organization_id", genuineOrgId.ToString())],
            "TestAuth");
        httpContext.User = new ClaimsPrincipal(genuineIdentity);

        var service = new CurrentOrganizationService(accessorMock.Object);
        service.OrganizationId.Should().Be(genuineOrgId, "client header must not override authenticated claim");
        service.OrganizationId.Should().NotBe(spoofedOrgId);

        // 2. When unauthenticated or unscoped, header cannot establish context
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity());
        service.OrganizationId.Should().BeNull("client header must never establish organization context");
    }

    [Fact]
    public void OrganizationId_And_TenantId_AreNeverSilentlyInterchanged()
    {
        // Arrange: Distinct GUIDs for Organization and Tenant
        var orgId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        orgId.Should().NotBe(tenantId);

        var (httpContext, accessorMock) = CreateHttpContext();

        // Scenario A: Both claims present simultaneously
        var identityWithBoth = new ClaimsIdentity(
            [
                new Claim("organization_id", orgId.ToString()),
                new Claim("tenant_id", tenantId.ToString())
            ],
            "TestAuth");
        httpContext.User = new ClaimsPrincipal(identityWithBoth);

        var orgService = new CurrentOrganizationService(accessorMock.Object);
        var tenantContext = new HttpTenantContext(accessorMock.Object);

        orgService.OrganizationId.Should().Be(orgId);
        orgService.OrganizationId.Should().NotBe(tenantId);

        tenantContext.TenantId.Should().Be(tenantId);
        tenantContext.TenantId.Should().NotBe(orgId);

        // Scenario B: Token has ONLY tenant_id
        var identityWithTenantOnly = new ClaimsIdentity(
            [new Claim("tenant_id", tenantId.ToString())],
            "TestAuth");
        httpContext.User = new ClaimsPrincipal(identityWithTenantOnly);

        orgService.OrganizationId.Should().BeNull("OrganizationId must not adopt TenantId");
        tenantContext.TenantId.Should().Be(tenantId);

        // Scenario C: Token has ONLY organization_id
        var identityWithOrgOnly = new ClaimsIdentity(
            [new Claim("organization_id", orgId.ToString())],
            "TestAuth");
        httpContext.User = new ClaimsPrincipal(identityWithOrgOnly);

        orgService.OrganizationId.Should().Be(orgId);
        tenantContext.TryGetTenantId(out var resolvedTenantId).Should().BeFalse();
        resolvedTenantId.Should().Be(Guid.Empty, "TenantId must not adopt OrganizationId");
    }
}
