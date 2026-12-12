namespace BizFlow360.Domain.Enums;

public enum SubscriptionStatus
{
    Trial = 1,
    Active = 2,
    PastDue = 3,
    Cancelled = 4,
    Expired = 5
}

public enum NotificationCategory
{
    Info = 1,
    Warning = 2,
    Success = 3,
    Alert = 4
}
