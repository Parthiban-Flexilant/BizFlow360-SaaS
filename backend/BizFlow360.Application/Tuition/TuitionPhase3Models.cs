using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Tuition;

public sealed record TuitionFeePlanDto(
    Guid Id,
    string PlanName,
    Guid? CourseId,
    string? CourseName,
    Guid? BatchId,
    string? BatchName,
    Guid FeeTypeId,
    string FeeTypeName,
    decimal Amount,
    TuitionBillingCycle BillingCycle,
    int? DueDayOfMonth,
    bool Status);

public sealed record SaveFeePlanRequest(
    string PlanName,
    Guid? CourseId,
    Guid? BatchId,
    Guid FeeTypeId,
    decimal Amount,
    TuitionBillingCycle BillingCycle,
    int? DueDayOfMonth);

public sealed record TuitionInvoiceItemDto(
    Guid Id,
    Guid? EnrollmentId,
    Guid? FeePlanId,
    Guid? FeeTypeId,
    string Description,
    decimal Quantity,
    decimal UnitAmount,
    decimal DiscountAmount,
    decimal LineTotal);

public sealed record TuitionInvoiceAllocationSummaryDto(
    Guid AllocationId,
    Guid PaymentId,
    string PaymentNumber,
    decimal AllocatedAmount,
    DateTime AllocatedAtUtc,
    bool IsReversed);

public sealed record TuitionInvoiceDto(
    Guid Id,
    string InvoiceNumber,
    Guid StudentId,
    string AdmissionNumber,
    string StudentName,
    string? BillingMonth,
    DateOnly IssueDate,
    DateOnly DueDate,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal GrandTotal,
    decimal PaidAmount,
    decimal BalanceAmount,
    TuitionInvoiceStatus InvoiceStatus,
    string? Notes,
    IReadOnlyList<TuitionInvoiceItemDto> Items,
    IReadOnlyList<TuitionInvoiceAllocationSummaryDto> Allocations);

public sealed record InvoiceItemInput(
    Guid? EnrollmentId,
    Guid? FeePlanId,
    Guid? FeeTypeId,
    string Description,
    decimal Quantity,
    decimal UnitAmount,
    decimal DiscountAmount = 0m);

public sealed record CreateTuitionInvoiceRequest(
    Guid StudentId,
    string? BillingMonth,
    DateOnly? IssueDate,
    DateOnly? DueDate,
    decimal DiscountAmount,
    decimal TaxAmount,
    string? Notes,
    bool IssueImmediately,
    IReadOnlyList<InvoiceItemInput> Items);

public sealed record GenerateConsolidatedMonthlyInvoiceRequest(
    Guid StudentId,
    string BillingMonth,
    DateOnly? IssueDate,
    DateOnly? DueDate,
    decimal DiscountAmount,
    decimal TaxAmount,
    string? Notes,
    bool IssueImmediately,
    IReadOnlyList<Guid>? EnrollmentIds = null,
    IReadOnlyList<InvoiceItemInput>? AdditionalItems = null);

public sealed record CancelOrVoidInvoiceRequest(
    TuitionInvoiceStatus TargetStatus,
    string? Reason);

public sealed record PaymentAllocationInput(
    Guid InvoiceId,
    decimal Amount);

public sealed record TuitionPaymentAllocationDto(
    Guid Id,
    Guid InvoiceId,
    string InvoiceNumber,
    decimal AllocatedAmount,
    DateTime AllocatedAtUtc,
    bool IsReversed);

public sealed record TuitionPaymentDto(
    Guid Id,
    string PaymentNumber,
    Guid StudentId,
    string AdmissionNumber,
    string StudentName,
    Guid PaymentMethodId,
    string PaymentMethodName,
    decimal Amount,
    decimal AllocatedAmount,
    decimal UnallocatedAmount,
    DateTime PaymentDateUtc,
    string? ReferenceNumber,
    string? Notes,
    TuitionPaymentStatus PaymentStatus,
    string RecordedByUserId,
    IReadOnlyList<TuitionPaymentAllocationDto> Allocations);

public sealed record RecordTuitionPaymentRequest(
    Guid StudentId,
    Guid PaymentMethodId,
    decimal Amount,
    string? ReferenceNumber,
    string? Notes,
    IReadOnlyList<PaymentAllocationInput>? Allocations);

public sealed record AllocatePaymentRequest(
    IReadOnlyList<PaymentAllocationInput> Allocations);

public sealed record ReversePaymentRequest(
    TuitionPaymentStatus TargetStatus,
    string? Reason);

public sealed record TuitionOutstandingInvoiceReportDto(
    Guid InvoiceId,
    string InvoiceNumber,
    Guid StudentId,
    string AdmissionNumber,
    string StudentName,
    string? BillingMonth,
    DateOnly DueDate,
    decimal GrandTotal,
    decimal PaidAmount,
    decimal BalanceAmount,
    bool IsOverdue);

public sealed record TuitionCollectionSummaryDto(
    DateOnly FromDate,
    DateOnly ToDate,
    decimal TotalCollected,
    int PaymentCount,
    IReadOnlyDictionary<string, decimal> ByPaymentMethod);
