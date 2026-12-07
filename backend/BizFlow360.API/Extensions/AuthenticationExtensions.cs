using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace BizFlow360.API.Extensions;

/// <summary>
/// Configures JWT Bearer authentication with strict validation parameters.
/// Reads from configuration: Jwt:Secret (or Jwt__Secret), Jwt:Issuer, Jwt:Audience.
/// Enforces minimum 256-bit (32-byte) signing key and HmacSha256 algorithm restriction.
/// </summary>
public static class AuthenticationExtensions
{
    private const int MinimumSecretKeyByteLength = 32;

    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var secret = configuration["Jwt:Secret"];
        if (string.IsNullOrWhiteSpace(secret))
        {
            throw new InvalidOperationException(
                "JWT signing secret is not configured. Configure 'Jwt:Secret' via environment variable 'Jwt__Secret' or .NET User Secrets.");
        }

        if (Encoding.UTF8.GetByteCount(secret) < MinimumSecretKeyByteLength)
        {
            throw new InvalidOperationException(
                $"JWT signing secret is insecure. The secret must be at least {MinimumSecretKeyByteLength} bytes (256 bits) in length.");
        }

        var issuer = configuration["Jwt:Issuer"] ?? "BizFlow360.API";
        var audience = configuration["Jwt:Audience"] ?? "BizFlow360.Clients";

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.RequireHttpsMetadata = false;
            options.SaveToken = true;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
                ValidateIssuer = true,
                ValidIssuer = issuer,
                ValidateAudience = true,
                ValidAudience = audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
            };
        });

        services.AddAuthorizationBuilder()
            .AddPolicy("RequireOrganization", policy =>
            {
                policy.RequireAuthenticatedUser();
                policy.RequireAssertion(context =>
                {
                    var orgClaim = context.User.FindFirst("organization_id")?.Value;
                    return Guid.TryParse(orgClaim, out var orgId) && orgId != Guid.Empty;
                });
            });
        return services;
    }
}
