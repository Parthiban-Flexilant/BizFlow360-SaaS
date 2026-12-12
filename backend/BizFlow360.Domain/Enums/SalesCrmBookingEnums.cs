namespace BizFlow360.Domain.Enums;

public enum SalesOrderStatus
{
    Draft = 1,
    Confirmed = 2,
    Invoiced = 3,
    Cancelled = 4
}

public enum SalesInvoiceStatus
{
    Draft = 1,
    Issued = 2,
    PartiallyPaid = 3,
    Paid = 4,
    Void = 5
}

public enum CrmLeadStage
{
    New = 1,
    Contacted = 2,
    Qualified = 3,
    Proposal = 4,
    Won = 5,
    Lost = 6
}

public enum AppointmentStatus
{
    Scheduled = 1,
    Confirmed = 2,
    Completed = 3,
    Cancelled = 4,
    NoShow = 5
}
