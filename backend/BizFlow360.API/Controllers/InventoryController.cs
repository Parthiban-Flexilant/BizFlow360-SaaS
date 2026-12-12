using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Operations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

[ApiController]
[Route("api/inventory")]
[Authorize(Policy = "RequireOrganization")]
public sealed class InventoryController : ControllerBase
{
    private readonly IInventoryPurchaseService _service;
    public InventoryController(IInventoryPurchaseService service) => _service = service;

    [HttpGet("categories")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<InventoryLookupDto>>>> GetCategories([FromQuery] bool includeInactive = false, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<InventoryLookupDto>>.Ok(await _service.GetCategoriesAsync(includeInactive, ct)));

    [HttpPost("categories")]
    public async Task<ActionResult<ApiResponse<InventoryLookupDto>>> CreateCategory([FromBody] CreateLookupRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<InventoryLookupDto>.Ok(await _service.CreateCategoryAsync(req, ct)));

    [HttpGet("brands")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<InventoryLookupDto>>>> GetBrands([FromQuery] bool includeInactive = false, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<InventoryLookupDto>>.Ok(await _service.GetBrandsAsync(includeInactive, ct)));

    [HttpPost("brands")]
    public async Task<ActionResult<ApiResponse<InventoryLookupDto>>> CreateBrand([FromBody] CreateLookupRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<InventoryLookupDto>.Ok(await _service.CreateBrandAsync(req, ct)));

    [HttpGet("units")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<InventoryLookupDto>>>> GetUnits([FromQuery] bool includeInactive = false, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<InventoryLookupDto>>.Ok(await _service.GetUnitsAsync(includeInactive, ct)));

    [HttpPost("units")]
    public async Task<ActionResult<ApiResponse<InventoryLookupDto>>> CreateUnit([FromBody] CreateLookupRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<InventoryLookupDto>.Ok(await _service.CreateUnitAsync(req.Name, req.Code ?? req.Name, ct)));

    [HttpGet("warehouses")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<WarehouseDto>>>> GetWarehouses([FromQuery] bool includeInactive = false, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<WarehouseDto>>.Ok(await _service.GetWarehousesAsync(includeInactive, ct)));

    [HttpPost("warehouses")]
    public async Task<ActionResult<ApiResponse<WarehouseDto>>> CreateWarehouse([FromBody] CreateWarehouseRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<WarehouseDto>.Ok(await _service.CreateWarehouseAsync(req, ct)));

    [HttpGet("products")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ProductDto>>>> GetProducts([FromQuery] string? search, [FromQuery] bool includeInactive = false, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<ProductDto>>.Ok(await _service.GetProductsAsync(search, includeInactive, ct)));

    [HttpPost("products")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> CreateProduct([FromBody] CreateProductRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<ProductDto>.Ok(await _service.CreateProductAsync(req, ct)));

    [HttpPatch("products/{id:guid}/status")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> SetProductStatus(Guid id, [FromQuery] bool active, CancellationToken ct = default)
        => Ok(ApiResponse<ProductDto>.Ok(await _service.SetProductStatusAsync(id, active, ct)));

    [HttpGet("stock")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<StockBalanceDto>>>> GetStock([FromQuery] Guid? warehouseId, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<StockBalanceDto>>.Ok(await _service.GetStockBalancesAsync(warehouseId, ct)));

    [HttpGet("ledger")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<StockLedgerDto>>>> GetLedger([FromQuery] Guid? productId, [FromQuery] Guid? warehouseId, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<StockLedgerDto>>.Ok(await _service.GetStockLedgerAsync(productId, warehouseId, ct)));

    [HttpPost("adjustments")]
    public async Task<ActionResult<ApiResponse<StockBalanceDto>>> AdjustStock([FromBody] StockAdjustmentRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<StockBalanceDto>.Ok(await _service.AdjustStockAsync(req, ct), "Stock adjusted."));

    [HttpPost("transfers")]
    public async Task<ActionResult<ApiResponse>> TransferStock([FromBody] StockTransferRequest req, CancellationToken ct = default)
    {
        await _service.TransferStockAsync(req, ct);
        return Ok(ApiResponse.Ok("Stock transferred."));
    }
}
