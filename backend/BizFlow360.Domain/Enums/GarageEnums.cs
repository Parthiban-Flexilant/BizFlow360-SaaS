namespace BizFlow360.Domain.Enums;

public enum GarageJobCardStatus
{
    Open = 1,
    InProgress = 2,
    WaitingForParts = 3,
    Completed = 4,
    Delivered = 5,
    Cancelled = 6
}

public enum GarageJobCardItemType
{
    Labour = 1,
    Part = 2
}

public enum GaragePaymentMethod
{
    Cash = 1,
    UPI = 2,
    Card = 3,
    BankTransfer = 4
}
