using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Tuition;

public interface ITuitionPhase3Service
{
    Task<TuitionPagedResult<TuitionFeePlanDto>> GetFeePlansAsync(bool includeInactive, Guid? courseId, Guid? batchId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<TuitionFeePlanDto> CreateFeePlanAsync(SaveFeePlanRequest request, CancellationToken cancellationToken = default);
    Task<TuitionFeePlanDto> UpdateFeePlanAsync(Guid id, SaveFeePlanRequest request, CancellationToken cancellationToken = default);
    Task SoftDeleteFeePlanAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TuitionFeePlanDto> RestoreFeePlanAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TuitionPagedResult<TuitionInvoiceDto>> GetInvoicesAsync(Guid? studentId, TuitionInvoiceStatus? status, string? billingMonth, bool overdueOnly, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<TuitionInvoiceDto> GetInvoiceByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TuitionInvoiceDto> CreateInvoiceAsync(CreateTuitionInvoiceRequest request, CancellationToken cancellationToken = default);
    Task<TuitionInvoiceDto> GenerateConsolidatedMonthlyInvoiceAsync(GenerateConsolidatedMonthlyInvoiceRequest request, CancellationToken cancellationToken = default);
    Task<TuitionInvoiceDto> IssueInvoiceAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TuitionInvoiceDto> CancelOrVoidInvoiceAsync(Guid id, CancelOrVoidInvoiceRequest request, CancellationToken cancellationToken = default);

    Task<TuitionPagedResult<TuitionPaymentDto>> GetPaymentsAsync(Guid? studentId, TuitionPaymentStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<TuitionPaymentDto> RecordPaymentAsync(RecordTuitionPaymentRequest request, string currentUserId, CancellationToken cancellationToken = default);
    Task<TuitionPaymentDto> AllocatePaymentAsync(Guid paymentId, AllocatePaymentRequest request, CancellationToken cancellationToken = default);
    Task<TuitionPaymentDto> ReversePaymentAsync(Guid paymentId, ReversePaymentRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TuitionOutstandingInvoiceReportDto>> GetOutstandingReportAsync(bool overdueOnly = false, CancellationToken cancellationToken = default);
    Task<TuitionCollectionSummaryDto> GetCollectionSummaryAsync(DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken = default);
}
