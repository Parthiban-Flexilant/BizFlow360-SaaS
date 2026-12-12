using BizFlow360.Domain.Entities.Tuition;

namespace BizFlow360.Application.Common.Interfaces;

public interface ITuitionEnhancementRepository
{
    Task<TuitionInstituteProfile?> GetInstituteProfileAsync(Guid orgId, CancellationToken ct = default);
    Task AddInstituteProfileAsync(TuitionInstituteProfile profile, CancellationToken ct = default);

    Task<IReadOnlyList<TuitionNotice>> GetNoticesAsync(Guid orgId, bool includeInactive, CancellationToken ct = default);
    Task<TuitionNotice?> GetNoticeByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddNoticeAsync(TuitionNotice notice, CancellationToken ct = default);

    Task<IReadOnlyList<TuitionCommunicationLog>> GetCommunicationLogsAsync(Guid orgId, string? category, CancellationToken ct = default);
    Task AddCommunicationLogAsync(TuitionCommunicationLog log, CancellationToken ct = default);

    Task<TuitionPayment?> GetPaymentWithReceiptContextAsync(Guid orgId, Guid paymentId, CancellationToken ct = default);
    Task<IReadOnlyList<TuitionAttendance>> GetAbsentAttendancesForSessionAsync(Guid orgId, Guid sessionId, CancellationToken ct = default);
    Task<IReadOnlyList<TuitionInvoice>> GetInvoicesForReportsAsync(Guid orgId, CancellationToken ct = default);
    Task<IReadOnlyList<TuitionEnrollment>> GetEnrollmentsForReportsAsync(Guid orgId, CancellationToken ct = default);

    Task<TuitionEnrollment?> GetEnrollmentByIdAsync(Guid orgId, Guid enrollmentId, CancellationToken ct = default);
    Task<TuitionBatch?> GetBatchByIdAsync(Guid orgId, Guid batchId, CancellationToken ct = default);
    Task<IReadOnlyList<TuitionBatchTransfer>> GetBatchTransfersAsync(Guid orgId, Guid? studentId, CancellationToken ct = default);
    Task AddBatchTransferAsync(TuitionBatchTransfer transfer, CancellationToken ct = default);

    Task<IReadOnlyList<TuitionScholarship>> GetScholarshipsAsync(Guid orgId, bool includeInactive, CancellationToken ct = default);
    Task<TuitionScholarship?> GetScholarshipByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task<bool> ScholarshipCodeExistsAsync(Guid orgId, string code, CancellationToken ct = default);
    Task AddScholarshipAsync(TuitionScholarship scholarship, CancellationToken ct = default);

    Task<IReadOnlyList<TuitionExam>> GetExamTimetableAsync(Guid orgId, CancellationToken ct = default);
    Task<IReadOnlyList<TuitionExamResult>> GetStudentExamResultsAsync(Guid orgId, Guid studentId, CancellationToken ct = default);
    Task<IReadOnlyList<TuitionBatch>> GetTeacherBatchesAsync(Guid orgId, Guid teacherId, CancellationToken ct = default);
}
