namespace BizFlow360.Domain.Enums;

public enum StockTransactionType
{
    Opening = 1,
    Receipt = 2,
    Issue = 3,
    TransferIn = 4,
    TransferOut = 5,
    Adjustment = 6,
    Sale = 7,
    SaleReturn = 8
}

public enum PurchaseOrderStatus
{
    Draft = 1,
    Approved = 2,
    PartiallyReceived = 3,
    Received = 4,
    Cancelled = 5
}

public enum PurchaseBillStatus
{
    Open = 1,
    PartiallyPaid = 2,
    Paid = 3,
    Void = 4
}
