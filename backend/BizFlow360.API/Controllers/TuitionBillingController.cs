using System.Security.Claims;
using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Tuition;
using BizFlow360.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

[ApiController]
[Route("api/tuition")]
[Authorize(Policy = "RequireOrganization")]
[Produces("application/json")]
public sealed class TuitionBillingController : ControllerBase
{
    private readonly ITuitionPhase3Service _service;

    public TuitionBillingController(ITuitionPhase3Service service)
    {
        _service = service;
    }

    // ─── Fee Plans ───────────────────────────────────────────────────────────

    [HttpGet("fee-plans")]
    public async Task<IActionResult> GetFeePlans(
        [FromQuery] bool includeInactive = false,
        [FromQuery] Guid? courseId = null,
        [FromQuery] Guid? batchId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(ApiResponse<TuitionPagedResult<TuitionFeePlanDto>>.Ok(
            await _service.GetFeePlansAsync(includeInactive, courseId, batchId, page, pageSize, cancellationToken)));

    [HttpPost("fee-plans")]
    public async Task<IActionResult> CreateFeePlan([FromBody] SaveFeePlanRequest request, CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created, ApiResponse<TuitionFeePlanDto>.Ok(await _service.CreateFeePlanAsync(request, cancellationToken), "Fee plan created."));

    [HttpPut("fee-plans/{id:guid}")]
    public async Task<IActionResult> UpdateFeePlan(Guid id, [FromBody] SaveFeePlanRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionFeePlanDto>.Ok(await _service.UpdateFeePlanAsync(id, request, cancellationToken), "Fee plan updated."));

    [HttpDelete("fee-plans/{id:guid}")]
    public async Task<IActionResult> SoftDeleteFeePlan(Guid id, CancellationToken cancellationToken)
    {
        await _service.SoftDeleteFeePlanAsync(id, cancellationToken);
        return Ok(ApiResponse.Ok("Fee plan deactivated."));
    }

    [HttpPost("fee-plans/{id:guid}/restore")]
    public async Task<IActionResult> RestoreFeePlan(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionFeePlanDto>.Ok(await _service.RestoreFeePlanAsync(id, cancellationToken), "Fee plan restored."));

    // ─── Invoices ────────────────────────────────────────────────────────────

    [HttpGet("invoices")]
    public async Task<IActionResult> GetInvoices(
        [FromQuery] Guid? studentId = null,
        [FromQuery] TuitionInvoiceStatus? status = null,
        [FromQuery] string? billingMonth = null,
        [FromQuery] bool overdueOnly = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(ApiResponse<TuitionPagedResult<TuitionInvoiceDto>>.Ok(
            await _service.GetInvoicesAsync(studentId, status, billingMonth, overdueOnly, page, pageSize, cancellationToken)));

    [HttpGet("invoices/{id:guid}")]
    public async Task<IActionResult> GetInvoiceById(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionInvoiceDto>.Ok(await _service.GetInvoiceByIdAsync(id, cancellationToken)));

    [HttpPost("invoices")]
    public async Task<IActionResult> CreateInvoice([FromBody] CreateTuitionInvoiceRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.CreateInvoiceAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetInvoiceById), new { id = result.Id }, ApiResponse<TuitionInvoiceDto>.Ok(result, "Invoice created."));
    }

    [HttpPost("invoices/consolidated-monthly")]
    public async Task<IActionResult> GenerateConsolidatedMonthlyInvoice([FromBody] GenerateConsolidatedMonthlyInvoiceRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.GenerateConsolidatedMonthlyInvoiceAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetInvoiceById), new { id = result.Id }, ApiResponse<TuitionInvoiceDto>.Ok(result, "Consolidated monthly invoice generated."));
    }

    [HttpPost("invoices/{id:guid}/issue")]
    public async Task<IActionResult> IssueInvoice(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionInvoiceDto>.Ok(await _service.IssueInvoiceAsync(id, cancellationToken), "Invoice issued."));

    [HttpPost("invoices/{id:guid}/cancel")]
    public async Task<IActionResult> CancelOrVoidInvoice(Guid id, [FromBody] CancelOrVoidInvoiceRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionInvoiceDto>.Ok(await _service.CancelOrVoidInvoiceAsync(id, request, cancellationToken), "Invoice updated."));

    // ─── Payments & Allocations ──────────────────────────────────────────────

    [HttpGet("payments")]
    public async Task<IActionResult> GetPayments(
        [FromQuery] Guid? studentId = null,
        [FromQuery] TuitionPaymentStatus? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(ApiResponse<TuitionPagedResult<TuitionPaymentDto>>.Ok(
            await _service.GetPaymentsAsync(studentId, status, page, pageSize, cancellationToken)));

    [HttpPost("payments")]
    public async Task<IActionResult> RecordPayment([FromBody] RecordTuitionPaymentRequest request, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _service.RecordPaymentAsync(request, userId, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<TuitionPaymentDto>.Ok(result, "Payment recorded."));
    }

    [HttpPost("payments/{id:guid}/allocate")]
    public async Task<IActionResult> AllocatePayment(Guid id, [FromBody] AllocatePaymentRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionPaymentDto>.Ok(await _service.AllocatePaymentAsync(id, request, cancellationToken), "Payment allocated."));

    [HttpPost("payments/{id:guid}/reverse")]
    public async Task<IActionResult> ReversePayment(Guid id, [FromBody] ReversePaymentRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionPaymentDto>.Ok(await _service.ReversePaymentAsync(id, request, cancellationToken), "Payment reversed."));

    // ─── Financial Reports ───────────────────────────────────────────────────

    [HttpGet("reports/fees/outstanding")]
    public async Task<IActionResult> GetOutstandingReport([FromQuery] bool overdueOnly = false, CancellationToken cancellationToken = default) =>
        Ok(ApiResponse<IReadOnlyList<TuitionOutstandingInvoiceReportDto>>.Ok(
            await _service.GetOutstandingReportAsync(overdueOnly, cancellationToken)));

    [HttpGet("reports/fees/collections")]
    public async Task<IActionResult> GetCollectionSummary([FromQuery] DateOnly fromDate, [FromQuery] DateOnly toDate, CancellationToken cancellationToken = default) =>
        Ok(ApiResponse<TuitionCollectionSummaryDto>.Ok(
            await _service.GetCollectionSummaryAsync(fromDate, toDate, cancellationToken)));

    private string GetCurrentUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException("User identity claim not found.");
        return userId;
    }
}
