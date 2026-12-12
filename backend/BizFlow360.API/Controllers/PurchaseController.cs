using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Operations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

[ApiController]
[Route("api/purchase")]
[Authorize(Policy = "RequireOrganization")]
public sealed class PurchaseController : ControllerBase
{
    private readonly IInventoryPurchaseService _service;
    public PurchaseController(IInventoryPurchaseService service) => _service = service;

    [HttpGet("suppliers")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SupplierDto>>>> GetSuppliers([FromQuery] string? search, [FromQuery] bool includeInactive = false, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<SupplierDto>>.Ok(await _service.GetSuppliersAsync(search, includeInactive, ct)));

    [HttpPost("suppliers")]
    public async Task<ActionResult<ApiResponse<SupplierDto>>> CreateSupplier([FromBody] CreateSupplierRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<SupplierDto>.Ok(await _service.CreateSupplierAsync(req, ct)));

    [HttpGet("orders")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PurchaseOrderDto>>>> GetOrders(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<PurchaseOrderDto>>.Ok(await _service.GetPurchaseOrdersAsync(ct)));

    [HttpPost("orders")]
    public async Task<ActionResult<ApiResponse<PurchaseOrderDto>>> CreateOrder([FromBody] CreatePurchaseOrderRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<PurchaseOrderDto>.Ok(await _service.CreatePurchaseOrderAsync(req, ct)));

    [HttpPost("orders/{id:guid}/approve")]
    public async Task<ActionResult<ApiResponse<PurchaseOrderDto>>> ApproveOrder(Guid id, CancellationToken ct = default)
        => Ok(ApiResponse<PurchaseOrderDto>.Ok(await _service.ApprovePurchaseOrderAsync(id, ct)));

    [HttpPost("orders/{id:guid}/receive")]
    public async Task<ActionResult<ApiResponse<GoodsReceiptDto>>> ReceiveGoods(Guid id, [FromBody] ReceiveGoodsRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<GoodsReceiptDto>.Ok(await _service.ReceiveGoodsAsync(id, req, ct), "Goods received and stock updated."));

    [HttpGet("bills")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PurchaseBillDto>>>> GetBills(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<PurchaseBillDto>>.Ok(await _service.GetPurchaseBillsAsync(ct)));

    [HttpPost("bills/{id:guid}/pay")]
    public async Task<ActionResult<ApiResponse<PurchaseBillDto>>> PayBill(Guid id, [FromBody] PaySupplierBillRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<PurchaseBillDto>.Ok(await _service.PayPurchaseBillAsync(id, req, ct), "Supplier payment recorded."));
}
