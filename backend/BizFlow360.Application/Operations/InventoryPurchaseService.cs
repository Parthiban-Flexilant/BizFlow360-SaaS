using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities.Inventory;
using BizFlow360.Domain.Entities.Purchase;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Operations;

public interface IInventoryPurchaseService
{
    Task<IReadOnlyList<InventoryLookupDto>> GetCategoriesAsync(bool includeInactive, CancellationToken ct = default);
    Task<InventoryLookupDto> CreateCategoryAsync(CreateLookupRequest req, CancellationToken ct = default);
    Task<IReadOnlyList<InventoryLookupDto>> GetBrandsAsync(bool includeInactive, CancellationToken ct = default);
    Task<InventoryLookupDto> CreateBrandAsync(CreateLookupRequest req, CancellationToken ct = default);
    Task<IReadOnlyList<InventoryLookupDto>> GetUnitsAsync(bool includeInactive, CancellationToken ct = default);
    Task<InventoryLookupDto> CreateUnitAsync(string name, string symbol, CancellationToken ct = default);

    Task<IReadOnlyList<WarehouseDto>> GetWarehousesAsync(bool includeInactive, CancellationToken ct = default);
    Task<WarehouseDto> CreateWarehouseAsync(CreateWarehouseRequest req, CancellationToken ct = default);
    Task<IReadOnlyList<ProductDto>> GetProductsAsync(string? search, bool includeInactive, CancellationToken ct = default);
    Task<ProductDto> CreateProductAsync(CreateProductRequest req, CancellationToken ct = default);
    Task<ProductDto> SetProductStatusAsync(Guid productId, bool active, CancellationToken ct = default);
    Task<IReadOnlyList<StockBalanceDto>> GetStockBalancesAsync(Guid? warehouseId, CancellationToken ct = default);
    Task<IReadOnlyList<StockLedgerDto>> GetStockLedgerAsync(Guid? productId, Guid? warehouseId, CancellationToken ct = default);
    Task<StockBalanceDto> AdjustStockAsync(StockAdjustmentRequest req, CancellationToken ct = default);
    Task TransferStockAsync(StockTransferRequest req, CancellationToken ct = default);

    Task<IReadOnlyList<SupplierDto>> GetSuppliersAsync(string? search, bool includeInactive, CancellationToken ct = default);
    Task<SupplierDto> CreateSupplierAsync(CreateSupplierRequest req, CancellationToken ct = default);
    Task<IReadOnlyList<PurchaseOrderDto>> GetPurchaseOrdersAsync(CancellationToken ct = default);
    Task<PurchaseOrderDto> CreatePurchaseOrderAsync(CreatePurchaseOrderRequest req, CancellationToken ct = default);
    Task<PurchaseOrderDto> ApprovePurchaseOrderAsync(Guid poId, CancellationToken ct = default);
    Task<GoodsReceiptDto> ReceiveGoodsAsync(Guid poId, ReceiveGoodsRequest req, CancellationToken ct = default);
    Task<IReadOnlyList<PurchaseBillDto>> GetPurchaseBillsAsync(CancellationToken ct = default);
    Task<PurchaseBillDto> PayPurchaseBillAsync(Guid billId, PaySupplierBillRequest req, CancellationToken ct = default);
}

public sealed class InventoryPurchaseService : IInventoryPurchaseService
{
    private readonly IInventoryPurchaseRepository _repo;
    private readonly ICoreSaasRepository _coreRepo;
    private readonly ICurrentOrganizationService _org;
    private readonly IUnitOfWork _uow;

    public InventoryPurchaseService(IInventoryPurchaseRepository repo, ICoreSaasRepository coreRepo, ICurrentOrganizationService org, IUnitOfWork uow)
    {
        _repo = repo;
        _coreRepo = coreRepo;
        _org = org;
        _uow = uow;
    }

    public async Task<IReadOnlyList<InventoryLookupDto>> GetCategoriesAsync(bool includeInactive, CancellationToken ct = default)
        => (await _repo.GetCategoriesAsync(_org.GetCurrentOrganizationId(), includeInactive, ct)).Select(x => new InventoryLookupDto(x.Id, x.Name, x.Code, x.Status)).ToList();

    public async Task<InventoryLookupDto> CreateCategoryAsync(CreateLookupRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var item = InventoryCategory.Create(orgId, req.Name, req.Code);
        await _repo.AddCategoryAsync(item, ct);
        await _uow.SaveChangesAsync(ct);
        return new(item.Id, item.Name, item.Code, item.Status);
    }

    public async Task<IReadOnlyList<InventoryLookupDto>> GetBrandsAsync(bool includeInactive, CancellationToken ct = default)
        => (await _repo.GetBrandsAsync(_org.GetCurrentOrganizationId(), includeInactive, ct)).Select(x => new InventoryLookupDto(x.Id, x.Name, x.Code, x.Status)).ToList();

    public async Task<InventoryLookupDto> CreateBrandAsync(CreateLookupRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var item = InventoryBrand.Create(orgId, req.Name, req.Code);
        await _repo.AddBrandAsync(item, ct);
        await _uow.SaveChangesAsync(ct);
        return new(item.Id, item.Name, item.Code, item.Status);
    }

    public async Task<IReadOnlyList<InventoryLookupDto>> GetUnitsAsync(bool includeInactive, CancellationToken ct = default)
        => (await _repo.GetUnitsAsync(_org.GetCurrentOrganizationId(), includeInactive, ct)).Select(x => new InventoryLookupDto(x.Id, x.Name, x.Symbol, x.Status)).ToList();

    public async Task<InventoryLookupDto> CreateUnitAsync(string name, string symbol, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var item = UnitOfMeasure.Create(orgId, name, symbol);
        await _repo.AddUnitAsync(item, ct);
        await _uow.SaveChangesAsync(ct);
        return new(item.Id, item.Name, item.Symbol, item.Status);
    }

    public async Task<IReadOnlyList<WarehouseDto>> GetWarehousesAsync(bool includeInactive, CancellationToken ct = default)
        => (await _repo.GetWarehousesAsync(_org.GetCurrentOrganizationId(), includeInactive, ct))
            .Select(w => new WarehouseDto(w.Id, w.BranchId, w.Name, w.Code, w.IsDefault, w.AllowNegativeStock, w.Status)).ToList();

    public async Task<WarehouseDto> CreateWarehouseAsync(CreateWarehouseRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        _ = await _coreRepo.GetBranchByIdAsync(orgId, req.BranchId, ct) ?? throw new NotFoundException("Branch", req.BranchId);
        var wh = Warehouse.Create(orgId, req.BranchId, req.Name, req.Code, req.IsDefault, req.AllowNegativeStock);
        await _repo.AddWarehouseAsync(wh, ct);
        await _uow.SaveChangesAsync(ct);
        return new(wh.Id, wh.BranchId, wh.Name, wh.Code, wh.IsDefault, wh.AllowNegativeStock, wh.Status);
    }

    public async Task<IReadOnlyList<ProductDto>> GetProductsAsync(string? search, bool includeInactive, CancellationToken ct = default)
        => (await _repo.GetProductsAsync(_org.GetCurrentOrganizationId(), search, includeInactive, ct))
            .Select(MapProduct).ToList();

    public async Task<ProductDto> CreateProductAsync(CreateProductRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        if (await _repo.SkuExistsAsync(orgId, req.Sku, null, ct))
            throw new BusinessRuleException("DuplicateSku", $"SKU '{req.Sku.Trim().ToUpperInvariant()}' already exists.");

        var prod = InventoryProduct.Create(orgId, req.Sku, req.Name, req.CostPrice, req.SellingPrice, req.TaxRate, req.ReorderLevel, req.CategoryId, req.BrandId, req.UnitId, req.Barcode, req.TrackBatchExpiry);
        await _repo.AddProductAsync(prod, ct);
        await _uow.SaveChangesAsync(ct);
        return MapProduct(prod);
    }

    public async Task<ProductDto> SetProductStatusAsync(Guid productId, bool active, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var prod = await _repo.GetProductByIdAsync(orgId, productId, ct) ?? throw new NotFoundException(nameof(InventoryProduct), productId);
        prod.SetStatus(active);
        await _uow.SaveChangesAsync(ct);
        return MapProduct(prod);
    }

    public async Task<IReadOnlyList<StockBalanceDto>> GetStockBalancesAsync(Guid? warehouseId, CancellationToken ct = default)
        => (await _repo.GetStocksByOrgAsync(_org.GetCurrentOrganizationId(), warehouseId, ct))
            .Select(s => new StockBalanceDto(s.WarehouseId, s.ProductId, s.QuantityOnHand, s.ReservedQuantity)).ToList();

    public async Task<IReadOnlyList<StockLedgerDto>> GetStockLedgerAsync(Guid? productId, Guid? warehouseId, CancellationToken ct = default)
        => (await _repo.GetStockLedgerAsync(_org.GetCurrentOrganizationId(), productId, warehouseId, ct))
            .Select(l => new StockLedgerDto(l.Id, l.WarehouseId, l.ProductId, l.TransactionType.ToString(), l.QuantityDelta, l.BalanceAfter, l.UnitCost, l.ReferenceType, l.ReferenceId, l.Notes, l.TimestampUtc)).ToList();

    public async Task<StockBalanceDto> AdjustStockAsync(StockAdjustmentRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var wh = await _repo.GetWarehouseByIdAsync(orgId, req.WarehouseId, ct) ?? throw new NotFoundException(nameof(Warehouse), req.WarehouseId);
        _ = await _repo.GetProductByIdAsync(orgId, req.ProductId, ct) ?? throw new NotFoundException(nameof(InventoryProduct), req.ProductId);

        var stock = await ApplyStockMovementAsync(orgId, wh, req.ProductId, req.TransactionType, req.QuantityDelta, req.UnitCost, "ManualAdjustment", null, req.BatchNumber, req.ExpiryDate, req.Notes, ct);
        await _uow.SaveChangesAsync(ct);
        return new(stock.WarehouseId, stock.ProductId, stock.QuantityOnHand, stock.ReservedQuantity);
    }

    public async Task TransferStockAsync(StockTransferRequest req, CancellationToken ct = default)
    {
        if (req.FromWarehouseId == req.ToWarehouseId) throw new BusinessRuleException("SameWarehouse", "Source and destination warehouses must differ.");
        if (req.Quantity <= 0) throw new BusinessRuleException("InvalidQty", "Transfer quantity must be positive.");

        var orgId = _org.GetCurrentOrganizationId();
        var fromWh = await _repo.GetWarehouseByIdAsync(orgId, req.FromWarehouseId, ct) ?? throw new NotFoundException(nameof(Warehouse), req.FromWarehouseId);
        var toWh = await _repo.GetWarehouseByIdAsync(orgId, req.ToWarehouseId, ct) ?? throw new NotFoundException(nameof(Warehouse), req.ToWarehouseId);
        var prod = await _repo.GetProductByIdAsync(orgId, req.ProductId, ct) ?? throw new NotFoundException(nameof(InventoryProduct), req.ProductId);

        var refId = $"TRF-{DateTime.UtcNow:yyyyMMddHHmmss}";
        await ApplyStockMovementAsync(orgId, fromWh, prod.Id, StockTransactionType.TransferOut, -req.Quantity, prod.CostPrice, "StockTransfer", refId, null, null, req.Notes, ct);
        await ApplyStockMovementAsync(orgId, toWh, prod.Id, StockTransactionType.TransferIn, req.Quantity, prod.CostPrice, "StockTransfer", refId, null, null, req.Notes, ct);
        await _uow.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<SupplierDto>> GetSuppliersAsync(string? search, bool includeInactive, CancellationToken ct = default)
        => (await _repo.GetSuppliersAsync(_org.GetCurrentOrganizationId(), search, includeInactive, ct))
            .Select(s => new SupplierDto(s.Id, s.Name, s.Code, s.ContactPerson, s.Phone, s.Email, s.Address, s.TaxNumber, s.OutstandingBalance, s.Status)).ToList();

    public async Task<SupplierDto> CreateSupplierAsync(CreateSupplierRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var s = Supplier.Create(orgId, req.Name, req.Code, req.ContactPerson, req.Phone, req.Email, req.Address, req.TaxNumber);
        await _repo.AddSupplierAsync(s, ct);
        await _uow.SaveChangesAsync(ct);
        return new(s.Id, s.Name, s.Code, s.ContactPerson, s.Phone, s.Email, s.Address, s.TaxNumber, s.OutstandingBalance, s.Status);
    }

    public async Task<IReadOnlyList<PurchaseOrderDto>> GetPurchaseOrdersAsync(CancellationToken ct = default)
        => (await _repo.GetPurchaseOrdersAsync(_org.GetCurrentOrganizationId(), ct)).Select(MapPo).ToList();

    public async Task<PurchaseOrderDto> CreatePurchaseOrderAsync(CreatePurchaseOrderRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        _ = await _coreRepo.GetBranchByIdAsync(orgId, req.BranchId, ct) ?? throw new NotFoundException("Branch", req.BranchId);
        _ = await _repo.GetWarehouseByIdAsync(orgId, req.WarehouseId, ct) ?? throw new NotFoundException(nameof(Warehouse), req.WarehouseId);
        _ = await _repo.GetSupplierByIdAsync(orgId, req.SupplierId, ct) ?? throw new NotFoundException(nameof(Supplier), req.SupplierId);
        if (req.Items.Count == 0) throw new BusinessRuleException("EmptyPo", "At least one item is required.");

        var poNo = $"PO-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var po = PurchaseOrder.Create(orgId, req.BranchId, req.WarehouseId, req.SupplierId, poNo, req.OrderDate, req.ExpectedDate, req.Notes);
        foreach (var item in req.Items)
        {
            _ = await _repo.GetProductByIdAsync(orgId, item.ProductId, ct) ?? throw new NotFoundException(nameof(InventoryProduct), item.ProductId);
            po.AddItem(item.ProductId, item.OrderedQty, item.UnitCost, item.TaxRate);
        }
        await _repo.AddPurchaseOrderAsync(po, ct);
        await _uow.SaveChangesAsync(ct);
        return MapPo(po);
    }

    public async Task<PurchaseOrderDto> ApprovePurchaseOrderAsync(Guid poId, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var po = await _repo.GetPurchaseOrderByIdAsync(orgId, poId, ct) ?? throw new NotFoundException(nameof(PurchaseOrder), poId);
        po.Approve();
        await _uow.SaveChangesAsync(ct);
        return MapPo(po);
    }

    public async Task<GoodsReceiptDto> ReceiveGoodsAsync(Guid poId, ReceiveGoodsRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var po = await _repo.GetPurchaseOrderByIdAsync(orgId, poId, ct) ?? throw new NotFoundException(nameof(PurchaseOrder), poId);
        if (po.Status != PurchaseOrderStatus.Approved && po.Status != PurchaseOrderStatus.PartiallyReceived)
            throw new BusinessRuleException("InvalidPoStatus", "PO must be Approved or PartiallyReceived to receive goods.");

        var wh = await _repo.GetWarehouseByIdAsync(orgId, po.WarehouseId, ct) ?? throw new NotFoundException(nameof(Warehouse), po.WarehouseId);
        var supplier = await _repo.GetSupplierByIdAsync(orgId, po.SupplierId, ct) ?? throw new NotFoundException(nameof(Supplier), po.SupplierId);

        var grnNo = $"GRN-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var grn = GoodsReceipt.Create(orgId, po.BranchId, po.WarehouseId, po.SupplierId, po.Id, grnNo, req.ReceivedDate, req.Notes);

        decimal totalValue = 0m;
        foreach (var line in req.Items)
        {
            var poItem = po.Items.FirstOrDefault(i => i.Id == line.PurchaseOrderItemId)
                ?? throw new NotFoundException(nameof(PurchaseOrderItem), line.PurchaseOrderItemId);

            poItem.RecordReceipt(line.ReceivedQty);
            grn.AddItem(poItem.Id, poItem.ProductId, line.ReceivedQty, line.RejectedQty, poItem.UnitCost, line.BatchNumber, line.ExpiryDate);
            var lineTaxMultiplier = 1m + (poItem.TaxRate / 100m);
            totalValue += decimal.Round(line.ReceivedQty * poItem.UnitCost * lineTaxMultiplier, 2);

            await ApplyStockMovementAsync(orgId, wh, poItem.ProductId, StockTransactionType.Receipt, line.ReceivedQty, poItem.UnitCost, "GoodsReceipt", grnNo, line.BatchNumber, line.ExpiryDate, req.Notes, ct);
        }

        po.MarkReceivingProgress();
        await _repo.AddGoodsReceiptAsync(grn, ct);

        if (req.GenerateBill && totalValue > 0)
        {
            var billNo = $"BILL-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
            var bill = PurchaseBill.Create(orgId, supplier.Id, grn.Id, billNo, req.ReceivedDate, req.ReceivedDate.AddDays(30), totalValue);
            await _repo.AddPurchaseBillAsync(bill, ct);
            supplier.AdjustBalance(totalValue);
        }

        await _uow.SaveChangesAsync(ct);
        return new(grn.Id, grn.PurchaseOrderId, grn.WarehouseId, grn.SupplierId, grn.ReceiptNumber, grn.ReceivedDate, totalValue);
    }

    public async Task<IReadOnlyList<PurchaseBillDto>> GetPurchaseBillsAsync(CancellationToken ct = default)
        => (await _repo.GetPurchaseBillsAsync(_org.GetCurrentOrganizationId(), ct))
            .Select(b => new PurchaseBillDto(b.Id, b.SupplierId, b.GoodsReceiptId, b.BillNumber, b.BillDate, b.DueDate, b.TotalAmount, b.PaidAmount, b.Status.ToString())).ToList();

    public async Task<PurchaseBillDto> PayPurchaseBillAsync(Guid billId, PaySupplierBillRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var bill = await _repo.GetPurchaseBillByIdAsync(orgId, billId, ct) ?? throw new NotFoundException(nameof(PurchaseBill), billId);
        var supplier = await _repo.GetSupplierByIdAsync(orgId, bill.SupplierId, ct) ?? throw new NotFoundException(nameof(Supplier), bill.SupplierId);

        bill.ApplyPayment(req.Amount);
        supplier.AdjustBalance(-req.Amount);
        var payNo = $"SPAY-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        await _repo.AddSupplierPaymentAsync(SupplierPayment.Create(orgId, supplier.Id, bill.Id, payNo, req.PaymentDate, req.Amount, req.PaymentMethod, req.ReferenceNo), ct);
        await _uow.SaveChangesAsync(ct);

        return new(bill.Id, bill.SupplierId, bill.GoodsReceiptId, bill.BillNumber, bill.BillDate, bill.DueDate, bill.TotalAmount, bill.PaidAmount, bill.Status.ToString());
    }

    private async Task<WarehouseStock> ApplyStockMovementAsync(
        Guid orgId, Warehouse wh, Guid productId, StockTransactionType type, decimal delta, decimal unitCost,
        string refType, string? refId, string? batchNo, DateOnly? expiryDate, string? notes, CancellationToken ct)
    {
        var stock = await _repo.GetStockAsync(orgId, wh.Id, productId, ct);
        if (stock is null)
        {
            stock = WarehouseStock.Create(orgId, wh.Id, productId);
            await _repo.AddStockAsync(stock, ct);
        }
        var after = stock.ApplyDelta(delta, wh.AllowNegativeStock);
        await _repo.AddStockLedgerAsync(StockLedgerEntry.Create(orgId, wh.Id, productId, type, delta, after, unitCost, refType, refId, batchNo, expiryDate, notes), ct);
        return stock;
    }

    private static ProductDto MapProduct(InventoryProduct p) =>
        new(p.Id, p.Sku, p.Barcode, p.Name, p.CostPrice, p.SellingPrice, p.TaxRate, p.ReorderLevel, p.CategoryId, p.BrandId, p.UnitId, p.TrackBatchExpiry, p.Status);

    private static PurchaseOrderDto MapPo(PurchaseOrder po) =>
        new(po.Id, po.BranchId, po.WarehouseId, po.SupplierId, po.OrderNumber, po.OrderDate, po.ExpectedDate, po.Status.ToString(), po.Subtotal, po.TaxTotal, po.GrandTotal,
            po.Items.Select(i => new PurchaseOrderItemDto(i.Id, i.ProductId, i.OrderedQty, i.ReceivedQty, i.UnitCost, i.TaxRate, i.LineTotal)).ToList());
}
