using System.Security.Claims;
using BizFlow360.Application.Auth.Commands.Login;
using BizFlow360.Application.Auth.Commands.RefreshToken;
using BizFlow360.Application.Auth.Commands.Register;
using BizFlow360.Application.Auth.Commands.RevokeToken;
using BizFlow360.Application.Auth.Commands.SelectOrganization;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Application.Common.Models;
using BizFlow360.Application.CoreSaas;
using BizFlow360.Application.Organizations.Commands.OnboardOrganization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

/// <summary>
/// Authentication and organization session management endpoints.
/// </summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuthController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Register a new user account.
    /// Does not accept roles, platform-admin flags, or tenant privileges.
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<RegisterResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<RegisterResult>.Ok(result, "User registered successfully."));
    }

    /// <summary>
    /// Authenticate credentials and establish an authentication session.
    /// Returns scoped or unscoped tokens depending on user's organization memberships.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<LoginResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var command = new LoginCommand(request.Email, request.Password, ipAddress);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<LoginResult>.Ok(result, "Authenticated successfully."));
    }

    /// <summary>
    /// Select active organization context for a multi-organization user session.
    /// Requires authenticated ClaimsPrincipal — UserId is never accepted from client body.
    /// </summary>
    [HttpPost("select-organization")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<SelectOrganizationResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SelectOrganization(
        [FromBody] SelectOrganizationRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var isOrganizationSwitch = !string.IsNullOrWhiteSpace(User.FindFirstValue("organization_id"));
        var command = new SelectOrganizationCommand(
            UserId: userId,
            OrganizationId: request.OrganizationId,
            CurrentRefreshToken: request.CurrentRefreshToken,
            IpAddress: ipAddress,
            IsOrganizationSwitch: isOrganizationSwitch);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<SelectOrganizationResult>.Ok(result, "Organization selected successfully."));
    }

    /// <summary>
    /// Onboard a new organization and assign the authenticated caller as Owner.
    /// Requires authenticated ClaimsPrincipal — UserId is never accepted from client body.
    /// </summary>
    [HttpPost("onboard-organization")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<OnboardOrganizationResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> OnboardOrganization(
        [FromBody] OnboardOrganizationRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var command = new OnboardOrganizationCommand(
            UserId: userId,
            Name: request.Name,
            Slug: request.Slug,
            BusinessType: request.BusinessType,
            Email: request.Email,
            PhoneNumber: request.PhoneNumber,
            TaxNumber: request.TaxNumber,
            Currency: request.Currency,
            TimeZone: request.TimeZone);

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<OnboardOrganizationResult>.Ok(result, "Organization onboarded successfully."));
    }

    /// <summary>
    /// Rotate an active refresh token and issue fresh session credentials.
    /// Optionally preserves organization scope if an active OrganizationId hint is supplied.
    /// </summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<RefreshTokenResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var command = new RefreshTokenCommand(request.RefreshToken, ipAddress, request.OrganizationId);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<RefreshTokenResult>.Ok(result, "Token refreshed successfully."));
    }

    /// <summary>
    /// Log out the current user session and revoke refresh tokens.
    /// </summary>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<RevokeTokenResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var command = new RevokeTokenCommand(
            RawRefreshToken: request.RefreshToken,
            Reason: "User logout",
            IpAddress: ipAddress,
            RevokeAllSessions: request.RevokeAllSessions,
            CurrentUserId: userId);

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<RevokeTokenResult>.Ok(result, result.Message));
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        [FromServices] IIdentityService identityService,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.CurrentPassword) || string.IsNullOrWhiteSpace(request.NewPassword))
            return BadRequest(ApiResponse.Fail("Current password and new password are required."));

        var userId = GetCurrentUserId();
        var (succeeded, errors) = await identityService.ChangePasswordAsync(userId, request.CurrentPassword, request.NewPassword, cancellationToken);
        if (!succeeded)
            return BadRequest(ApiResponse.Fail(string.Join("; ", errors)));

        return Ok(ApiResponse.Ok("Password updated successfully."));
    }

    private string GetCurrentUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new UnauthorizedAccessException("User identity claim not found in authenticated context.");
        }

        return userId;
    }
}

public sealed record LoginRequest(
    string Email,
    string Password
);

public sealed record LogoutRequest(
    string? RefreshToken = null,
    bool RevokeAllSessions = false
);
