using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Tenants.Commands;
using BizFlow360.Application.Tenants.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

/// <summary>
/// Tenant management endpoints.
/// All routes are prefixed with /api/tenants.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class TenantsController : ControllerBase
{
    private readonly IMediator _mediator;

    public TenantsController(IMediator mediator) => _mediator = mediator;

    /// <summary>Retrieve a tenant by its unique identifier.</summary>
    [HttpGet("{id:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<TenantDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetTenantByIdQuery(id), cancellationToken);

        return result is null
            ? NotFound(ApiResponse.Fail($"Tenant '{id}' was not found."))
            : Ok(ApiResponse<TenantDto>.Ok(result));
    }

    /// <summary>Provision a new tenant (super-admin only).</summary>
    [HttpPost]
    [Authorize(Roles = "SuperAdmin")]
    [ProducesResponseType(typeof(ApiResponse<CreateTenantResult>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(
        [FromBody] CreateTenantCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.TenantId },
            ApiResponse<CreateTenantResult>.Ok(result, "Tenant provisioned successfully."));
    }
}
