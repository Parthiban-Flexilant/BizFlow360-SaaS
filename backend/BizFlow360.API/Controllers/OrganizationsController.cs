using System.Security.Claims;
using BizFlow360.Application.Auth.Commands.Login;
using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Organizations.Queries.GetUserOrganizations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

/// <summary>
/// Organization management and membership endpoints.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class OrganizationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public OrganizationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Retrieve all active organizations accessible to the currently authenticated user.
    /// Never exposes organizations belonging to other users.
    /// </summary>
    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<OrganizationMembershipDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMyOrganizations(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _mediator.Send(new GetUserOrganizationsQuery(userId), cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<OrganizationMembershipDto>>.Ok(result));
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
