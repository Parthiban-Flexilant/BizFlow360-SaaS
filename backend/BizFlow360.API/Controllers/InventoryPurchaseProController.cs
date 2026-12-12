using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Operations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

[ApiController]
[Authorize(Policy = "RequireOrganization")]
public sealed class InventoryPurchaseProController : ControllerBase
{
    private readonly IInventoryPurchaseProService _service;
    public InventoryPurchaseProController(IInventoryPurchaseProService service) => _service = service;

    [HttpGet("api/inventory/reorder-alerts")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ReorderAlertDto>>>> GetReorderAlerts(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<ReorderAlertDto>>.Ok(await _service.GetReorderAlertsAsync(ct)));

    [HttpGet("api/inventory/valuation")]
    public async Task<ActionResult<ApiResponse<StockValuationSummaryDto>>> GetValuation(CancellationToken ct = default)
        => Ok(ApiResponse<StockValuationSummaryDto>.Ok(await _service.GetStockValuationAsync(ct)));

    [HttpGet("api/inventory/stock-counts")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<InventoryStockCountDto>>>> GetStockCounts(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<InventoryStockCountDto>>.Ok(await _service.GetStockCountsAsync(ct)));

    [HttpPost("api/inventory/stock-counts")]
    public async Task<ActionResult<ApiResponse<InventoryStockCountDto>>> RecordStockCount([FromBody] RecordStockCountRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<InventoryStockCountDto>.Ok(await _service.RecordStockCountAsync(req, ct), "Stock count recorded."));

    [HttpGet("api/inventory/batches")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<InventoryBatchLotDto>>>> GetBatches([FromQuery] Guid? productId, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<InventoryBatchLotDto>>.Ok(await _service.GetBatchLotsAsync(productId, ct)));

    [HttpPost("api/inventory/batches")]
    public async Task<ActionResult<ApiResponse<InventoryBatchLotDto>>> CreateBatch([FromBody] CreateBatchLotRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<InventoryBatchLotDto>.Ok(await _service.CreateBatchLotAsync(req, ct), "Batch lot recorded."));

    [HttpGet("api/purchase/requisitions")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PurchaseRequisitionDto>>>> GetRequisitions(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<PurchaseRequisitionDto>>.Ok(await _service.GetRequisitionsAsync(ct)));

    [HttpPost("api/purchase/requisitions")]
    public async Task<ActionResult<ApiResponse<PurchaseRequisitionDto>>> CreateRequisition([FromBody] CreatePurchaseRequisitionRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<PurchaseRequisitionDto>.Ok(await _service.CreateRequisitionAsync(req, ct), "Requisition created."));

    [HttpPost("api/purchase/requisitions/{id:guid}/approve")]
    public async Task<ActionResult<ApiResponse<PurchaseRequisitionDto>>> ApproveRequisition(Guid id, CancellationToken ct = default)
        => Ok(ApiResponse<PurchaseRequisitionDto>.Ok(await _service.ApproveRequisitionAsync(id, ct), "Requisition approved."));

    [HttpGet("api/purchase/returns")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PurchaseReturnDto>>>> GetPurchaseReturns(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<PurchaseReturnDto>>.Ok(await _service.GetPurchaseReturnsAsync(ct)));

    [HttpPost("api/purchase/returns")]
    public async Task<ActionResult<ApiResponse<PurchaseReturnDto>>> CreatePurchaseReturn([FromBody] CreatePurchaseReturnRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<PurchaseReturnDto>.Ok(await _service.CreatePurchaseReturnAsync(req, ct), "Purchase return recorded."));

    [HttpGet("api/purchase/suppliers/{id:guid}/ledger")]
    public async Task<ActionResult<ApiResponse<SupplierLedgerDto>>> GetSupplierLedger(Guid id, CancellationToken ct = default)
        => Ok(ApiResponse<SupplierLedgerDto>.Ok(await _service.GetSupplierLedgerAsync(id, ct)));
}