using System.Security.Claims;
using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Garage;
using BizFlow360.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

[ApiController]
[Route("api/garage")]
[Authorize(Policy = "RequireOrganization")]
[Produces("application/json")]
public sealed class GarageController : ControllerBase
{
    private readonly IGarageService _garageService;

    public GarageController(IGarageService garageService)
    {
        _garageService = garageService;
    }

    // ─── Branches (Organization-Scoped) ──────────────────────────────────────

    [HttpGet("branches")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<GarageBranchDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBranches(CancellationToken cancellationToken)
    {
        var result = await _garageService.GetBranchesAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<GarageBranchDto>>.Ok(result));
    }

    // ─── Customers ───────────────────────────────────────────────────────────

    [HttpGet("customers")]
    [ProducesResponseType(typeof(ApiResponse<GaragePagedResult<GarageCustomerDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCustomers(
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _garageService.GetCustomersAsync(search, page, pageSize, cancellationToken);
        return Ok(ApiResponse<GaragePagedResult<GarageCustomerDto>>.Ok(result));
    }

    [HttpGet("customers/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<GarageCustomerDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCustomerById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _garageService.GetCustomerByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<GarageCustomerDto>.Ok(result));
    }

    [HttpPost("customers")]
    [ProducesResponseType(typeof(ApiResponse<GarageCustomerDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateCustomer(
        [FromBody] CreateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _garageService.CreateCustomerAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetCustomerById), new { id = result.Id }, ApiResponse<GarageCustomerDto>.Ok(result, "Customer created."));
    }

    [HttpPut("customers/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<GarageCustomerDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateCustomer(
        Guid id,
        [FromBody] UpdateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _garageService.UpdateCustomerAsync(id, request, cancellationToken);
        return Ok(ApiResponse<GarageCustomerDto>.Ok(result, "Customer updated."));
    }

    // ─── Vehicles ────────────────────────────────────────────────────────────

    [HttpGet("customers/{customerId:guid}/vehicles")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<GarageVehicleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCustomerVehicles(Guid customerId, CancellationToken cancellationToken)
    {
        var result = await _garageService.GetVehiclesByCustomerAsync(customerId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<GarageVehicleDto>>.Ok(result));
    }

    [HttpPost("vehicles")]
    [ProducesResponseType(typeof(ApiResponse<GarageVehicleDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateVehicle(
        [FromBody] CreateVehicleRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _garageService.CreateVehicleAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<GarageVehicleDto>.Ok(result, "Vehicle registered."));
    }

    [HttpPut("vehicles/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<GarageVehicleDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateVehicle(
        Guid id,
        [FromBody] UpdateVehicleRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _garageService.UpdateVehicleAsync(id, request, cancellationToken);
        return Ok(ApiResponse<GarageVehicleDto>.Ok(result, "Vehicle updated."));
    }

    [HttpGet("vehicles/{id:guid}/history")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<GarageJobCardSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetVehicleHistory(Guid id, CancellationToken cancellationToken)
    {
        var result = await _garageService.GetVehicleHistoryAsync(id, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<GarageJobCardSummaryDto>>.Ok(result));
    }

    // ─── Job Cards, Status, Billing & Payments ───────────────────────────────

    [HttpGet("job-cards")]
    [ProducesResponseType(typeof(ApiResponse<GaragePagedResult<GarageJobCardSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetJobCards(
        [FromQuery] GarageJobCardStatus? status,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _garageService.GetJobCardsAsync(status, search, page, pageSize, cancellationToken);
        return Ok(ApiResponse<GaragePagedResult<GarageJobCardSummaryDto>>.Ok(result));
    }

    [HttpGet("job-cards/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<GarageJobCardDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetJobCardById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _garageService.GetJobCardByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<GarageJobCardDetailDto>.Ok(result));
    }

    [HttpPost("job-cards")]
    [ProducesResponseType(typeof(ApiResponse<GarageJobCardDetailDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateJobCard(
        [FromBody] CreateJobCardRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _garageService.CreateJobCardAsync(request, userId, cancellationToken);
        return CreatedAtAction(nameof(GetJobCardById), new { id = result.Id }, ApiResponse<GarageJobCardDetailDto>.Ok(result, "Job card created."));
    }

    [HttpPut("job-cards/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<GarageJobCardDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateJobCard(
        Guid id,
        [FromBody] UpdateJobCardRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _garageService.UpdateJobCardAsync(id, request, cancellationToken);
        return Ok(ApiResponse<GarageJobCardDetailDto>.Ok(result, "Job card updated."));
    }

    [HttpPatch("job-cards/{id:guid}/status")]
    [ProducesResponseType(typeof(ApiResponse<GarageJobCardDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> TransitionStatus(
        Guid id,
        [FromBody] TransitionJobCardStatusRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _garageService.TransitionStatusAsync(id, request, userId, cancellationToken);
        return Ok(ApiResponse<GarageJobCardDetailDto>.Ok(result, "Job card status updated."));
    }

    [HttpPost("job-cards/{id:guid}/invoice")]
    [ProducesResponseType(typeof(ApiResponse<GarageJobCardDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GenerateInvoice(
        Guid id,
        [FromBody] GenerateInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _garageService.GenerateInvoiceAsync(id, request, cancellationToken);
        return Ok(ApiResponse<GarageJobCardDetailDto>.Ok(result, "Invoice generated."));
    }

    [HttpPost("job-cards/{id:guid}/payments")]
    [ProducesResponseType(typeof(ApiResponse<GarageJobCardDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> RecordPayment(
        Guid id,
        [FromBody] RecordPaymentRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _garageService.RecordPaymentAsync(id, request, userId, cancellationToken);
        return Ok(ApiResponse<GarageJobCardDetailDto>.Ok(result, "Payment recorded."));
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
