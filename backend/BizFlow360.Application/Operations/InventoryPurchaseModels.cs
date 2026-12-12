using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Operations;

public sealed record InventoryLookupDto(Guid Id, string Name, string? Code, bool Status);
public sealed record CreateLookupRequest(string Name, string? Code);

public sealed record WarehouseDto(Guid Id, Guid BranchId, string Name, string Code, bool IsDefault, bool AllowNegativeStock, bool Status);
public sealed record CreateWarehouseRequest(Guid BranchId, string Name, string Code, bool IsDefault, bool AllowNegativeStock);

public sealed record ProductDto(Guid Id, string Sku, string? Barcode, string Name, decimal CostPrice, decimal SellingPrice, decimal TaxRate, decimal ReorderLevel, Guid? CategoryId, Guid? BrandId, Guid? UnitId, bool TrackBatchExpiry, bool Status);
public sealed record CreateProductRequest(string Sku, string Name, decimal CostPrice, decimal SellingPrice, decimal TaxRate, decimal ReorderLevel, Guid? CategoryId, Guid? BrandId, Guid? UnitId, string? Barcode, bool TrackBatchExpiry);

public sealed record StockBalanceDto(Guid WarehouseId, Guid ProductId, decimal QuantityOnHand, decimal ReservedQuantity);
public sealed record StockAdjustmentRequest(Guid WarehouseId, Guid ProductId, StockTransactionType TransactionType, decimal QuantityDelta, decimal UnitCost, string? BatchNumber, DateOnly? ExpiryDate, string? Notes);
public sealed record StockTransferRequest(Guid FromWarehouseId, Guid ToWarehouseId, Guid ProductId, decimal Quantity, string? Notes);
public sealed record StockLedgerDto(Guid Id, Guid WarehouseId, Guid ProductId, string TransactionType, decimal QuantityDelta, decimal BalanceAfter, decimal UnitCost, string? ReferenceType, string? ReferenceId, string? Notes, DateTime TimestampUtc);

public sealed record SupplierDto(Guid Id, string Name, string Code, string? ContactPerson, string? Phone, string? Email, string? Address, string? TaxNumber, decimal OutstandingBalance, bool Status);
public sealed record CreateSupplierRequest(string Name, string Code, string? ContactPerson, string? Phone, string? Email, string? Address, string? TaxNumber);

public sealed record PurchaseOrderItemInput(Guid ProductId, decimal OrderedQty, decimal UnitCost, decimal TaxRate);
public sealed record CreatePurchaseOrderRequest(Guid BranchId, Guid WarehouseId, Guid SupplierId, DateOnly OrderDate, DateOnly? ExpectedDate, string? Notes, IReadOnlyList<PurchaseOrderItemInput> Items);
public sealed record PurchaseOrderItemDto(Guid Id, Guid ProductId, decimal OrderedQty, decimal ReceivedQty, decimal UnitCost, decimal TaxRate, decimal LineTotal);
public sealed record PurchaseOrderDto(Guid Id, Guid BranchId, Guid WarehouseId, Guid SupplierId, string OrderNumber, DateOnly OrderDate, DateOnly? ExpectedDate, string Status, decimal Subtotal, decimal TaxTotal, decimal GrandTotal, IReadOnlyList<PurchaseOrderItemDto> Items);

public sealed record ReceiveGoodsItemInput(Guid PurchaseOrderItemId, decimal ReceivedQty, decimal RejectedQty, string? BatchNumber, DateOnly? ExpiryDate);
public sealed record ReceiveGoodsRequest(DateOnly ReceivedDate, string? Notes, bool GenerateBill, IReadOnlyList<ReceiveGoodsItemInput> Items);
public sealed record GoodsReceiptDto(Guid Id, Guid PurchaseOrderId, Guid WarehouseId, Guid SupplierId, string ReceiptNumber, DateOnly ReceivedDate, decimal TotalValue);

public sealed record PurchaseBillDto(Guid Id, Guid SupplierId, Guid? GoodsReceiptId, string BillNumber, DateOnly BillDate, DateOnly DueDate, decimal TotalAmount, decimal PaidAmount, string Status);
public sealed record PaySupplierBillRequest(DateOnly PaymentDate, decimal Amount, string PaymentMethod, string? ReferenceNo);
