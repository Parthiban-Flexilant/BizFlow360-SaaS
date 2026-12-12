namespace BizFlow360.Domain.Enums;

public enum TuitionEnrollmentStatus
{
    Active = 1,
    Completed = 2,
    Dropped = 3,
    Suspended = 4
}

public enum TuitionBillingCycle
{
    Monthly = 1,
    Term = 2,
    OneTime = 3,
    Custom = 4
}

public enum TuitionInvoiceStatus
{
    Draft = 1,
    Issued = 2,
    PartiallyPaid = 3,
    Paid = 4,
    Cancelled = 5,
    Void = 6
}

public enum TuitionPaymentStatus
{
    Posted = 1,
    Reversed = 2,
    Void = 3
}

public enum TuitionSessionStatus
{
    Scheduled = 1,
    Completed = 2,
    Cancelled = 3
}
