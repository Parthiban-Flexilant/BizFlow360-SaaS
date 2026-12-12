using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities.Inventory;
using BizFlow360.Domain.Entities.Purchase;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Operations;

public sealed record ReorderAlertDto(Guid ProductId, string Sku, string Name, decimal TotalOnHand, decimal ReorderLevel, decimal Deficit);
public sealed record StockValuationRowDto(Guid ProductId, string Sku, string Name, Guid WarehouseId, decimal QuantityOnHand, decimal UnitCost, decimal TotalValue);
public sealed record StockValuationSummaryDto(decimal GrandTotalValue, IReadOnlyList<StockValuationRowDto> Rows);

public sealed record RecordStockCountRequest(Guid WarehouseId, Guid ProductId, decimal CountedQuantity, string? Notes);
public sealed record InventoryStockCountDto(Guid Id, Guid WarehouseId, Guid ProductId, decimal SystemQuantity, decimal CountedQuantity, decimal Variance, string? Notes, DateTime CountedAtUtc);

public sealed record CreateBatchLotRequest(Guid WarehouseId, Guid ProductId, string BatchNumber, DateOnly? ExpiryDate, decimal QuantityRemaining, decimal UnitCost);
public sealed record InventoryBatchLotDto(Guid Id, Guid WarehouseId, Guid ProductId, string BatchNumber, DateOnly? ExpiryDate, decimal QuantityRemaining, decimal UnitCost, bool IsExpiringSoon);

public sealed record CreatePurchaseRequisitionRequest(Guid BranchId, Guid ProductId, decimal RequestedQuantity, DateOnly RequiredByDate, string? Notes);
public sealed record PurchaseRequisitionDto(Guid Id, string RequisitionNumber, Guid BranchId, Guid ProductId, decimal RequestedQuantity, DateOnly RequiredByDate, string Status, string? Notes);

public sealed record CreatePurchaseReturnRequest(Guid SupplierId, Guid WarehouseId, Guid ProductId, decimal Quantity, decimal UnitCost, string Reason, DateOnly ReturnDate);
public sealed record PurchaseReturnDto(Guid Id, string ReturnNumber, Guid SupplierId, Guid WarehouseId, Guid ProductId, decimal Quantity, decimal UnitCost, decimal TotalCreditAmount, string Reason, DateOnly ReturnDate);

public sealed record SupplierLedgerDto(Guid SupplierId, string SupplierName, decimal TotalBilled, decimal TotalPaid, decimal TotalReturns, decimal NetPayable);

public interface IInventoryPurchaseProService
{
    Task<IReadOnlyList<ReorderAlertDto>> GetReorderAlertsAsync(CancellationToken ct = default);
    Task<StockValuationSummaryDto> GetStockValuationAsync(CancellationToken ct = default);
    Task<IReadOnlyList<InventoryStockCountDto>> GetStockCountsAsync(CancellationToken ct = default);
    Task<InventoryStockCountDto> RecordStockCountAsync(RecordStockCountRequest req, CancellationToken ct = default);
    Task<IReadOnlyList<InventoryBatchLotDto>> GetBatchLotsAsync(Guid? productId, CancellationToken ct = default);
    Task<InventoryBatchLotDto> CreateBatchLotAsync(CreateBatchLotRequest req, CancellationToken ct = default);

    Task<IReadOnlyList<PurchaseRequisitionDto>> GetRequisitionsAsync(CancellationToken ct = default);
    Task<PurchaseRequisitionDto> CreateRequisitionAsync(CreatePurchaseRequisitionRequest req, CancellationToken ct = default);
    Task<PurchaseRequisitionDto> ApproveRequisitionAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<PurchaseReturnDto>> GetPurchaseReturnsAsync(CancellationToken ct = default);
    Task<PurchaseReturnDto> CreatePurchaseReturnAsync(CreatePurchaseReturnRequest req, CancellationToken ct = default);
    Task<SupplierLedgerDto> GetSupplierLedgerAsync(Guid supplierId, CancellationToken ct = default);
}

public sealed class InventoryPurchaseProService : IInventoryPurchaseProService
{
    private readonly IInventoryPurchaseRepository _baseRepo;
    private readonly IInventoryPurchaseProRepository _proRepo;
    private readonly ICurrentOrganizationService _org;
    private readonly IUnitOfWork _uow;

    public InventoryPurchaseProService(
        IInventoryPurchaseRepository baseRepo,
        IInventoryPurchaseProRepository proRepo,
        ICurrentOrganizationService org,
        IUnitOfWork uow)
    {
        _baseRepo = baseRepo;
        _proRepo = proRepo;
        _org = org;
        _uow = uow;
    }

    public async Task<IReadOnlyList<ReorderAlertDto>> GetReorderAlertsAsync(CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var products = await _baseRepo.GetProductsAsync(orgId, null, false, ct);
        var stocks = await _baseRepo.GetStocksByOrgAsync(orgId, null, ct);

        return products
            .Where(p => p.ReorderLevel > 0)
            .Select(p =>
            {
                var onHand = stocks.Where(s => s.ProductId == p.Id).Sum(s => s.QuantityOnHand);
                return new ReorderAlertDto(p.Id, p.Sku, p.Name, onHand, p.ReorderLevel, Math.Max(0, p.ReorderLevel - onHand));
            })
            .Where(a => a.TotalOnHand <= a.ReorderLevel)
            .OrderByDescending(a => a.Deficit)
            .ToList();
    }

    public async Task<StockValuationSummaryDto> GetStockValuationAsync(CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var products = (await _baseRepo.GetProductsAsync(orgId, null, true, ct)).ToDictionary(p => p.Id);
        var stocks = await _baseRepo.GetStocksByOrgAsync(orgId, null, ct);

        var rows = stocks
            .Where(s => s.QuantityOnHand != 0 && products.ContainsKey(s.ProductId))
            .Select(s =>
            {
                var p = products[s.ProductId];
                var val = decimal.Round(s.QuantityOnHand * p.CostPrice, 2);
                return new StockValuationRowDto(p.Id, p.Sku, p.Name, s.WarehouseId, s.QuantityOnHand, p.CostPrice, val);
            })
            .OrderByDescending(r => r.TotalValue)
            .ToList();

        return new StockValuationSummaryDto(decimal.Round(rows.Sum(r => r.TotalValue), 2), rows);
    }

    public async Task<IReadOnlyList<InventoryStockCountDto>> GetStockCountsAsync(CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var list = await _proRepo.GetStockCountsAsync(orgId, ct);
        return list.Select(c => new InventoryStockCountDto(c.Id, c.WarehouseId, c.ProductId, c.SystemQuantity, c.CountedQuantity, c.Variance, c.Notes, c.CountedAtUtc)).ToList();
    }

    public async Task<InventoryStockCountDto> RecordStockCountAsync(RecordStockCountRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var wh = await _baseRepo.GetWarehouseByIdAsync(orgId, req.WarehouseId, ct) ?? throw new NotFoundException(nameof(Warehouse), req.WarehouseId);
        var prod = await _baseRepo.GetProductByIdAsync(orgId, req.ProductId, ct) ?? throw new NotFoundException(nameof(InventoryProduct), req.ProductId);

        var stock = await _baseRepo.GetStockAsync(orgId, wh.Id, prod.Id, ct);
        if (stock is null)
        {
            stock = WarehouseStock.Create(orgId, wh.Id, prod.Id);
            await _baseRepo.AddStockAsync(stock, ct);
        }

        var systemQty = stock.QuantityOnHand;
        var count = InventoryStockCount.Create(orgId, wh.Id, prod.Id, systemQty, req.CountedQuantity, req.Notes);
        if (count.Variance != 0)
        {
            var bal = stock.ApplyDelta(count.Variance, wh.AllowNegativeStock);
            await _baseRepo.AddStockLedgerAsync(StockLedgerEntry.Create(
                orgId, wh.Id, prod.Id, StockTransactionType.Adjustment, count.Variance, bal, prod.CostPrice,
                "StockCount", count.Id.ToString(), null, null, req.Notes ?? "Cycle count adjustment"), ct);
        }

        await _proRepo.AddStockCountAsync(count, ct);
        await _uow.SaveChangesAsync(ct);
        return new InventoryStockCountDto(count.Id, count.WarehouseId, count.ProductId, count.SystemQuantity, count.CountedQuantity, count.Variance, count.Notes, count.CountedAtUtc);
    }

    public async Task<IReadOnlyList<InventoryBatchLotDto>> GetBatchLotsAsync(Guid? productId, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var list = await _proRepo.GetBatchLotsAsync(orgId, productId, ct);
        var threshold = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30));
        return list.Select(b => new InventoryBatchLotDto(
            b.Id, b.WarehouseId, b.ProductId, b.BatchNumber, b.ExpiryDate, b.QuantityRemaining, b.UnitCost,
            b.ExpiryDate.HasValue && b.ExpiryDate.Value <= threshold)).ToList();
    }

    public async Task<InventoryBatchLotDto> CreateBatchLotAsync(CreateBatchLotRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        _ = await _baseRepo.GetWarehouseByIdAsync(orgId, req.WarehouseId, ct) ?? throw new NotFoundException(nameof(Warehouse), req.WarehouseId);
        _ = await _baseRepo.GetProductByIdAsync(orgId, req.ProductId, ct) ?? throw new NotFoundException(nameof(InventoryProduct), req.ProductId);

        var lot = InventoryBatchLot.Create(orgId, req.WarehouseId, req.ProductId, req.BatchNumber, req.ExpiryDate, req.QuantityRemaining, req.UnitCost);
        await _proRepo.AddBatchLotAsync(lot, ct);
        await _uow.SaveChangesAsync(ct);
        var threshold = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30));
        return new InventoryBatchLotDto(lot.Id, lot.WarehouseId, lot.ProductId, lot.BatchNumber, lot.ExpiryDate, lot.QuantityRemaining, lot.UnitCost, lot.ExpiryDate.HasValue && lot.ExpiryDate.Value <= threshold);
    }

    public async Task<IReadOnlyList<PurchaseRequisitionDto>> GetRequisitionsAsync(CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var list = await _proRepo.GetRequisitionsAsync(orgId, ct);
        return list.Select(r => new PurchaseRequisitionDto(r.Id, r.RequisitionNumber, r.BranchId, r.ProductId, r.RequestedQuantity, r.RequiredByDate, r.Status, r.Notes)).ToList();
    }

    public async Task<PurchaseRequisitionDto> CreateRequisitionAsync(CreatePurchaseRequisitionRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        _ = await _baseRepo.GetProductByIdAsync(orgId, req.ProductId, ct) ?? throw new NotFoundException(nameof(InventoryProduct), req.ProductId);
        var num = $"PRQ-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
        var entity = PurchaseRequisition.Create(orgId, num, req.BranchId, req.ProductId, req.RequestedQuantity, req.RequiredByDate, req.Notes);
        await _proRepo.AddRequisitionAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        return new PurchaseRequisitionDto(entity.Id, entity.RequisitionNumber, entity.BranchId, entity.ProductId, entity.RequestedQuantity, entity.RequiredByDate, entity.Status, entity.Notes);
    }

    public async Task<PurchaseRequisitionDto> ApproveRequisitionAsync(Guid id, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var entity = await _proRepo.GetRequisitionByIdAsync(orgId, id, ct) ?? throw new NotFoundException(nameof(PurchaseRequisition), id);
        entity.SetStatus("Approved");
        await _uow.SaveChangesAsync(ct);
        return new PurchaseRequisitionDto(entity.Id, entity.RequisitionNumber, entity.BranchId, entity.ProductId, entity.RequestedQuantity, entity.RequiredByDate, entity.Status, entity.Notes);
    }

    public async Task<IReadOnlyList<PurchaseReturnDto>> GetPurchaseReturnsAsync(CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var list = await _proRepo.GetPurchaseReturnsAsync(orgId, ct);
        return list.Select(r => new PurchaseReturnDto(r.Id, r.ReturnNumber, r.SupplierId, r.WarehouseId, r.ProductId, r.Quantity, r.UnitCost, r.TotalCreditAmount, r.Reason, r.ReturnDate)).ToList();
    }

    public async Task<PurchaseReturnDto> CreatePurchaseReturnAsync(CreatePurchaseReturnRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var supplier = await _baseRepo.GetSupplierByIdAsync(orgId, req.SupplierId, ct) ?? throw new NotFoundException(nameof(Supplier), req.SupplierId);
        var wh = await _baseRepo.GetWarehouseByIdAsync(orgId, req.WarehouseId, ct) ?? throw new NotFoundException(nameof(Warehouse), req.WarehouseId);
        var prod = await _baseRepo.GetProductByIdAsync(orgId, req.ProductId, ct) ?? throw new NotFoundException(nameof(InventoryProduct), req.ProductId);

        var stock = await _baseRepo.GetStockAsync(orgId, wh.Id, prod.Id, ct)
            ?? throw new BusinessRuleException("NoStockForReturn", "No stock balance exists in the selected warehouse.");
        var bal = stock.ApplyDelta(-req.Quantity, wh.AllowNegativeStock);

        var num = $"PRET-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
        var ret = PurchaseReturn.Create(orgId, num, supplier.Id, wh.Id, prod.Id, req.Quantity, req.UnitCost, req.Reason, req.ReturnDate);

        await _baseRepo.AddStockLedgerAsync(StockLedgerEntry.Create(
            orgId, wh.Id, prod.Id, StockTransactionType.Adjustment, -req.Quantity, bal, req.UnitCost,
            "PurchaseReturn", ret.Id.ToString(), null, null, $"Returned to {supplier.Name}: {req.Reason}"), ct);

        await _proRepo.AddPurchaseReturnAsync(ret, ct);
        await _uow.SaveChangesAsync(ct);
        return new PurchaseReturnDto(ret.Id, ret.ReturnNumber, ret.SupplierId, ret.WarehouseId, ret.ProductId, ret.Quantity, ret.UnitCost, ret.TotalCreditAmount, ret.Reason, ret.ReturnDate);
    }

    public async Task<SupplierLedgerDto> GetSupplierLedgerAsync(Guid supplierId, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var supplier = await _baseRepo.GetSupplierByIdAsync(orgId, supplierId, ct) ?? throw new NotFoundException(nameof(Supplier), supplierId);
        var bills = (await _baseRepo.GetPurchaseBillsAsync(orgId, ct)).Where(b => b.SupplierId == supplierId).ToList();
        var returns = (await _proRepo.GetPurchaseReturnsAsync(orgId, ct)).Where(r => r.SupplierId == supplierId).ToList();

        var totalBilled = bills.Sum(b => b.TotalAmount);
        var totalPaid = bills.Sum(b => b.PaidAmount);
        var totalReturns = returns.Sum(r => r.TotalCreditAmount);
        var netPayable = Math.Max(0, decimal.Round(totalBilled - totalPaid - totalReturns, 2));

        return new SupplierLedgerDto(supplier.Id, supplier.Name, totalBilled, totalPaid, totalReturns, netPayable);
    }
}