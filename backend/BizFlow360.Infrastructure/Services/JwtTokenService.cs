using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BizFlow360.Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace BizFlow360.Infrastructure.Services;

/// <summary>
/// Generates and validates JWT tokens with strict validation and claims alignment.
/// Configuration is read from appsettings / environment variables:
/// Jwt:Secret (or Jwt__Secret), Jwt:Issuer, Jwt:Audience, Jwt:ExpiryMinutes.
/// </summary>
public sealed class JwtTokenService : IJwtTokenService
{
    private const int MinimumSecretKeyByteLength = 32; // 256 bits for HMAC-SHA256
    private readonly IConfiguration _configuration;

    public JwtTokenService(IConfiguration configuration) =>
        _configuration = configuration;

    public int ExpiryMinutes => int.Parse(_configuration["Jwt:ExpiryMinutes"] ?? "60");

    public string GenerateToken(
        string userId,
        string email,
        string name,
        Guid? organizationId,
        IEnumerable<string> roles,
        bool isPlatformAdmin = false,
        Guid? tenantId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        var secret = _configuration["Jwt:Secret"];
        if (string.IsNullOrWhiteSpace(secret))
        {
            throw new InvalidOperationException(
                "JWT secret is not configured. Configure 'Jwt:Secret' via environment variable 'Jwt__Secret' or .NET User Secrets.");
        }

        if (Encoding.UTF8.GetByteCount(secret) < MinimumSecretKeyByteLength)
        {
            throw new InvalidOperationException(
                $"JWT signing secret is insecure. The secret must be at least {MinimumSecretKeyByteLength} bytes (256 bits) in length.");
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiry = int.Parse(_configuration["Jwt:ExpiryMinutes"] ?? "60");

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId),
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Name, string.IsNullOrWhiteSpace(name) ? email : name),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("is_platform_admin", isPlatformAdmin ? "true" : "false")
        };

        // Emit organization_id ONLY when a valid organization context is explicitly supplied
        if (organizationId.HasValue && organizationId.Value != Guid.Empty)
        {
            claims.Add(new Claim("organization_id", organizationId.Value.ToString()));
        }

        // Emit tenant_id ONLY when a legacy tenant context is explicitly supplied (do not confuse with organization_id)
        if (tenantId.HasValue && tenantId.Value != Guid.Empty)
        {
            claims.Add(new Claim("tenant_id", tenantId.Value.ToString()));
        }

        if (roles is not null)
        {
            claims.AddRange(roles
                .Where(r => !string.IsNullOrWhiteSpace(r))
                .Select(r => new Claim(ClaimTypes.Role, r)));
        }

        var issuer = _configuration["Jwt:Issuer"] ?? "BizFlow360.API";
        var audience = _configuration["Jwt:Audience"] ?? "BizFlow360.Clients";

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expiry),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public bool ValidateToken(string token, out string userId)
    {
        userId = string.Empty;
        if (ValidateToken(token, out ClaimsPrincipal? principal) && principal is not null)
        {
            userId = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? string.Empty;
            return !string.IsNullOrEmpty(userId);
        }
        return false;
    }

    public bool ValidateToken(string token, out ClaimsPrincipal? principal)
    {
        principal = null;
        if (string.IsNullOrWhiteSpace(token)) return false;

        try
        {
            var secret = _configuration["Jwt:Secret"];
            if (string.IsNullOrWhiteSpace(secret) || Encoding.UTF8.GetByteCount(secret) < MinimumSecretKeyByteLength)
            {
                return false;
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
            var handler = new JwtSecurityTokenHandler();

            var issuer = _configuration["Jwt:Issuer"] ?? "BizFlow360.API";
            var audience = _configuration["Jwt:Audience"] ?? "BizFlow360.Clients";

            principal = handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,
                ValidateIssuer = true,
                ValidIssuer = issuer,
                ValidateAudience = true,
                ValidAudience = audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
            }, out var validatedToken);

            return validatedToken is JwtSecurityToken;
        }
        catch
        {
            principal = null;
            return false;
        }
    }
}
