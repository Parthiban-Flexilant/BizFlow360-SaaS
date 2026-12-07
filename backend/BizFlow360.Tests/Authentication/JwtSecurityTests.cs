using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BizFlow360.API.Extensions;
using BizFlow360.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace BizFlow360.Tests.Authentication;

public class JwtSecurityTests
{
    private const string ValidSecret = "ThisIsAStrongSecretKeyForBizFlow360Tests2026!#Min32Bytes";
    private const string WeakSecret = "TooShortKey";
    private const string Issuer = "BizFlow360.API";
    private const string Audience = "BizFlow360.Clients";

    private static IConfiguration CreateConfiguration(string? secret = ValidSecret, string? expiryMinutes = "60")
    {
        var inMemorySettings = new Dictionary<string, string?>();
        if (secret is not null) inMemorySettings["Jwt:Secret"] = secret;
        if (expiryMinutes is not null) inMemorySettings["Jwt:ExpiryMinutes"] = expiryMinutes;
        inMemorySettings["Jwt:Issuer"] = Issuer;
        inMemorySettings["Jwt:Audience"] = Audience;

        return new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();
    }

    [Fact]
    public void GenerateToken_WithValidParameters_EmitsStandardAndCustomClaims()
    {
        // Arrange
        var config = CreateConfiguration();
        var service = new JwtTokenService(config);
        var userId = Guid.NewGuid().ToString();
        var email = "admin@bizflow360.com";
        var name = "Jane Doe";
        var orgId = Guid.NewGuid();
        var roles = new[] { "Admin", "Manager" };

        // Act
        var token = service.GenerateToken(userId, email, name, orgId, roles, isPlatformAdmin: true);

        // Assert
        token.Should().NotBeNullOrWhiteSpace();

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token);

        jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Sub && c.Value == userId);
        jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Email && c.Value == email);
        jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Name && c.Value == name);
        jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Jti && !string.IsNullOrEmpty(c.Value));
        jwt.Claims.Should().Contain(c => c.Type == "organization_id" && c.Value == orgId.ToString());
        jwt.Claims.Should().Contain(c => c.Type == "is_platform_admin" && c.Value == "true");
        jwt.Claims.Where(c => c.Type == ClaimTypes.Role).Select(c => c.Value).Should().BeEquivalentTo(roles);
    }

    [Fact]
    public void GenerateToken_WhenPlatformAdminIsFalse_EmitsFalseClaim()
    {
        // Arrange
        var config = CreateConfiguration();
        var service = new JwtTokenService(config);

        // Act
        var token = service.GenerateToken("user-1", "user@bizflow.com", "User", null, []);

        // Assert
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        jwt.Claims.Should().Contain(c => c.Type == "is_platform_admin" && c.Value == "false");
    }

    [Fact]
    public void GenerateToken_WhenOrganizationIdIsNull_DoesNotEmitOrganizationIdClaim()
    {
        // Arrange
        var config = CreateConfiguration();
        var service = new JwtTokenService(config);

        // Act
        var token = service.GenerateToken("user-1", "user@bizflow.com", "User", null, ["Member"]);

        // Assert
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        jwt.Claims.Should().NotContain(c => c.Type == "organization_id");
    }

    [Fact]
    public void GenerateToken_DoesNotConfuseOrganizationIdAndTenantId()
    {
        // Arrange
        var config = CreateConfiguration();
        var service = new JwtTokenService(config);
        var orgId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();

        // Act: distinct OrganizationId and TenantId
        var token = service.GenerateToken("user-1", "user@bizflow.com", "User", orgId, [], isPlatformAdmin: false, tenantId: tenantId);

        // Assert
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        var orgClaim = jwt.Claims.FirstOrDefault(c => c.Type == "organization_id");
        var tenantClaim = jwt.Claims.FirstOrDefault(c => c.Type == "tenant_id");

        orgClaim.Should().NotBeNull();
        tenantClaim.Should().NotBeNull();

        orgClaim!.Value.Should().Be(orgId.ToString());
        tenantClaim!.Value.Should().Be(tenantId.ToString());
        orgClaim.Value.Should().NotBe(tenantClaim.Value);
    }

    [Fact]
    public void GenerateToken_WhenTenantIdNotProvided_DoesNotEmitTenantIdClaim()
    {
        // Arrange
        var config = CreateConfiguration();
        var service = new JwtTokenService(config);
        var orgId = Guid.NewGuid();

        // Act
        var token = service.GenerateToken("user-1", "user@bizflow.com", "User", orgId, [], isPlatformAdmin: false, tenantId: null);

        // Assert
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        jwt.Claims.Should().Contain(c => c.Type == "organization_id" && c.Value == orgId.ToString());
        jwt.Claims.Should().NotContain(c => c.Type == "tenant_id");
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void GenerateToken_WhenSecretMissingOrEmpty_ThrowsInvalidOperationException(string? secret)
    {
        // Arrange
        var config = CreateConfiguration(secret: secret);
        var service = new JwtTokenService(config);

        // Act
        var act = () => service.GenerateToken("u1", "u1@bizflow.com", "User", null, []);

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*JWT secret is not configured*");
    }

    [Fact]
    public void GenerateToken_WhenSecretTooWeak_ThrowsInvalidOperationException()
    {
        // Arrange
        var config = CreateConfiguration(secret: WeakSecret);
        var service = new JwtTokenService(config);

        // Act
        var act = () => service.GenerateToken("u1", "u1@bizflow.com", "User", null, []);

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*at least 32 bytes*");
    }

    [Fact]
    public void ValidateToken_WithValidToken_ReturnsTrueAndExtractsUserId()
    {
        // Arrange
        var config = CreateConfiguration();
        var service = new JwtTokenService(config);
        var expectedUserId = "user-abc-123";
        var token = service.GenerateToken(expectedUserId, "test@bizflow.com", "Tester", Guid.NewGuid(), ["Staff"]);

        // Act
        var isValid = service.ValidateToken(token, out string userId);

        // Assert
        isValid.Should().BeTrue();
        userId.Should().Be(expectedUserId);
    }

    [Fact]
    public void ValidateToken_WithForgedSignature_ReturnsFalse()
    {
        // Arrange
        var config = CreateConfiguration();
        var service = new JwtTokenService(config);
        var token = service.GenerateToken("user-1", "test@bizflow.com", "Tester", null, []);

        // Tamper with the token signature (last segment after second dot)
        var parts = token.Split('.');
        parts[2] = Convert.ToBase64String(Encoding.UTF8.GetBytes("forged-signature-bytes-12345678"));
        var tamperedToken = string.Join('.', parts);

        // Act
        var isValid = service.ValidateToken(tamperedToken, out string userId);

        // Assert
        isValid.Should().BeFalse();
        userId.Should().BeEmpty();
    }

    [Fact]
    public void ValidateToken_WithExpiredToken_ReturnsFalse()
    {
        // Arrange: expired 5 minutes ago
        var config = CreateConfiguration(expiryMinutes: "-5");
        var service = new JwtTokenService(config);
        var token = service.GenerateToken("user-expired", "exp@bizflow.com", "Expired User", null, []);

        // Act
        var isValid = service.ValidateToken(token, out string userId);

        // Assert
        isValid.Should().BeFalse();
        userId.Should().BeEmpty();
    }

    [Fact]
    public void AddJwtAuthentication_WhenSecretMissing_ThrowsInvalidOperationException()
    {
        // Arrange
        var services = new ServiceCollection();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:Secret"] = "" })
            .Build();

        // Act
        var act = () => services.AddJwtAuthentication(config);

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*JWT signing secret is not configured*");
    }

    [Fact]
    public void AddJwtAuthentication_WhenSecretTooWeak_ThrowsInvalidOperationException()
    {
        // Arrange
        var services = new ServiceCollection();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:Secret"] = WeakSecret })
            .Build();

        // Act
        var act = () => services.AddJwtAuthentication(config);

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*at least 32 bytes*");
    }

    [Fact]
    public void AddJwtAuthentication_WithValidSecret_RegistersAuthenticationServicesSuccessfully()
    {
        // Arrange
        var services = new ServiceCollection();
        var config = CreateConfiguration();

        // Act
        services.AddJwtAuthentication(config);
        var provider = services.BuildServiceProvider();

        // Assert
        provider.Should().NotBeNull();
    }
}
