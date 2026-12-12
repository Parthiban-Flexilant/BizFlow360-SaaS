using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Operations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

[ApiController]
[Route("api/sales")]
[Authorize(Policy = "RequireOrganization")]
public sealed class SalesController : ControllerBase
{
    private readonly ISalesCrmBookingService _service;
    public SalesController(ISalesCrmBookingService service) => _service = service;

    [HttpGet("customers")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SalesCustomerDto>>>> GetCustomers([FromQuery] string? search, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<SalesCustomerDto>>.Ok(await _service.GetCustomersAsync(search, ct)));

    [HttpPost("customers")]
    public async Task<ActionResult<ApiResponse<SalesCustomerDto>>> CreateCustomer([FromBody] CreateSalesCustomerRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<SalesCustomerDto>.Ok(await _service.CreateCustomerAsync(req, ct)));

    [HttpGet("invoices")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SalesInvoiceDto>>>> GetInvoices(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<SalesInvoiceDto>>.Ok(await _service.GetInvoicesAsync(ct)));

    [HttpPost("invoices")]
    public async Task<ActionResult<ApiResponse<SalesInvoiceDto>>> CreateInvoice([FromBody] CreateSaleInvoiceRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<SalesInvoiceDto>.Ok(await _service.CreateInvoiceAsync(req, ct), "Sales invoice created."));

    [HttpPost("invoices/{id:guid}/payments")]
    public async Task<ActionResult<ApiResponse<SalesInvoiceDto>>> RecordPayment(Guid id, [FromBody] RecordSalesPaymentRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<SalesInvoiceDto>.Ok(await _service.RecordPaymentAsync(id, req, ct), "Payment recorded."));
}
