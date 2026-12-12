using BizFlow360.Domain.Entities.Tuition;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Common.Interfaces;

public interface ITuitionPhase3Repository
{
    Task<(IReadOnlyList<TuitionFeePlan> Items, int TotalCount)> GetFeePlansAsync(
        Guid organizationId,
        bool includeInactive,
        Guid? courseId,
        Guid? batchId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<TuitionFeePlan?> GetFeePlanByIdAsync(Guid organizationId, Guid feePlanId, CancellationToken cancellationToken = default);
    Task AddFeePlanAsync(TuitionFeePlan feePlan, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<TuitionInvoice> Items, int TotalCount)> GetInvoicesAsync(
        Guid organizationId,
        Guid? studentId,
        TuitionInvoiceStatus? status,
        string? billingMonth,
        bool overdueOnly,
        DateOnly today,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<TuitionInvoice?> GetInvoiceByIdAsync(Guid organizationId, Guid invoiceId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TuitionInvoice>> GetOpenInvoicesByStudentAsync(Guid organizationId, Guid studentId, CancellationToken cancellationToken = default);
    Task<bool> ConsolidatedInvoiceExistsAsync(Guid organizationId, Guid studentId, string billingMonth, CancellationToken cancellationToken = default);
    Task AddInvoiceAsync(TuitionInvoice invoice, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TuitionEnrollment>> GetActiveEnrollmentsWithDetailsForStudentAsync(Guid organizationId, Guid studentId, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<TuitionPayment> Items, int TotalCount)> GetPaymentsAsync(
        Guid organizationId,
        Guid? studentId,
        TuitionPaymentStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<TuitionPayment?> GetPaymentByIdAsync(Guid organizationId, Guid paymentId, CancellationToken cancellationToken = default);
    Task AddPaymentAsync(TuitionPayment payment, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TuitionInvoice>> GetAllOutstandingInvoicesAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TuitionPayment>> GetPostedPaymentsInRangeAsync(Guid organizationId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
}
