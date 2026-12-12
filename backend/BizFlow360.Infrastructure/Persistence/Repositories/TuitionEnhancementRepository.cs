using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities.Tuition;
using BizFlow360.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Infrastructure.Persistence.Repositories;

public sealed class TuitionEnhancementRepository : ITuitionEnhancementRepository
{
    private readonly ApplicationDbContext _db;
    public TuitionEnhancementRepository(ApplicationDbContext db) => _db = db;

    public Task<TuitionInstituteProfile?> GetInstituteProfileAsync(Guid orgId, CancellationToken ct = default) =>
        _db.TuitionInstituteProfiles.FirstOrDefaultAsync(p => p.OrganizationId == orgId, ct);

    public async Task AddInstituteProfileAsync(TuitionInstituteProfile profile, CancellationToken ct = default) =>
        await _db.TuitionInstituteProfiles.AddAsync(profile, ct);

    public async Task<IReadOnlyList<TuitionNotice>> GetNoticesAsync(Guid orgId, bool includeInactive, CancellationToken ct = default) =>
        await _db.TuitionNotices.AsNoTracking()
            .Where(n => n.OrganizationId == orgId && (includeInactive || n.Status))
            .OrderByDescending(n => n.StartDate)
            .ThenByDescending(n => n.CreatedAtUtc)
            .ToListAsync(ct);

    public Task<TuitionNotice?> GetNoticeByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.TuitionNotices.FirstOrDefaultAsync(n => n.OrganizationId == orgId && n.Id == id, ct);

    public async Task AddNoticeAsync(TuitionNotice notice, CancellationToken ct = default) =>
        await _db.TuitionNotices.AddAsync(notice, ct);

    public async Task<IReadOnlyList<TuitionCommunicationLog>> GetCommunicationLogsAsync(Guid orgId, string? category, CancellationToken ct = default)
    {
        var q = _db.TuitionCommunicationLogs.AsNoTracking().Where(l => l.OrganizationId == orgId);
        if (!string.IsNullOrWhiteSpace(category)) q = q.Where(l => l.Category == category.Trim());
        return await q.OrderByDescending(l => l.SentAtUtc).Take(200).ToListAsync(ct);
    }

    public async Task AddCommunicationLogAsync(TuitionCommunicationLog log, CancellationToken ct = default) =>
        await _db.TuitionCommunicationLogs.AddAsync(log, ct);

    public Task<TuitionPayment?> GetPaymentWithReceiptContextAsync(Guid orgId, Guid paymentId, CancellationToken ct = default) =>
        _db.TuitionPayments
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.Student).ThenInclude(s => s.ClassGrade)
            .Include(p => p.Student).ThenInclude(s => s.Enrollments).ThenInclude(e => e.Course)
            .Include(p => p.Student).ThenInclude(s => s.Enrollments).ThenInclude(e => e.Batch)
            .Include(p => p.PaymentMethod)
            .Include(p => p.Allocations).ThenInclude(a => a.Invoice)
            .FirstOrDefaultAsync(p => p.OrganizationId == orgId && p.Id == paymentId, ct);

    public async Task<IReadOnlyList<TuitionAttendance>> GetAbsentAttendancesForSessionAsync(Guid orgId, Guid sessionId, CancellationToken ct = default) =>
        await _db.TuitionAttendances
            .AsNoTracking()
            .AsSplitQuery()
            .Include(a => a.AttendanceStatus)
            .Include(a => a.BatchSession).ThenInclude(bs => bs.Batch)
            .Include(a => a.Student).ThenInclude(s => s.StudentGuardians.Where(sg => sg.Status)).ThenInclude(sg => sg.Guardian)
            .Where(a => a.OrganizationId == orgId && a.BatchSessionId == sessionId && !a.AttendanceStatus.CountsAsPresent)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<TuitionInvoice>> GetInvoicesForReportsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.TuitionInvoices
            .AsNoTracking()
            .Include(i => i.Student)
            .Include(i => i.Items)
            .AsSplitQuery()
            .Where(i => i.OrganizationId == orgId && i.InvoiceStatus != TuitionInvoiceStatus.Cancelled && i.InvoiceStatus != TuitionInvoiceStatus.Void)
            .OrderByDescending(i => i.IssueDate)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<TuitionEnrollment>> GetEnrollmentsForReportsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.TuitionEnrollments
            .AsNoTracking()
            .Include(e => e.Course)
            .Include(e => e.Batch)
            .Include(e => e.Student)
            .AsSplitQuery()
            .Where(e => e.OrganizationId == orgId && e.EnrollmentStatus == TuitionEnrollmentStatus.Active)
            .ToListAsync(ct);

    public Task<TuitionEnrollment?> GetEnrollmentByIdAsync(Guid orgId, Guid enrollmentId, CancellationToken ct = default) =>
        _db.TuitionEnrollments.FirstOrDefaultAsync(e => e.OrganizationId == orgId && e.Id == enrollmentId, ct);

    public Task<TuitionBatch?> GetBatchByIdAsync(Guid orgId, Guid batchId, CancellationToken ct = default) =>
        _db.TuitionBatches.AsNoTracking().FirstOrDefaultAsync(b => b.OrganizationId == orgId && b.Id == batchId && b.Status, ct);

    public async Task<IReadOnlyList<TuitionBatchTransfer>> GetBatchTransfersAsync(Guid orgId, Guid? studentId, CancellationToken ct = default)
    {
        var q = _db.TuitionBatchTransfers.AsNoTracking().Where(t => t.OrganizationId == orgId);
        if (studentId.HasValue) q = q.Where(t => t.StudentId == studentId.Value);
        return await q.OrderByDescending(t => t.TransferredAtUtc).ToListAsync(ct);
    }

    public async Task AddBatchTransferAsync(TuitionBatchTransfer transfer, CancellationToken ct = default) =>
        await _db.TuitionBatchTransfers.AddAsync(transfer, ct);

    public async Task<IReadOnlyList<TuitionScholarship>> GetScholarshipsAsync(Guid orgId, bool includeInactive, CancellationToken ct = default)
    {
        var q = _db.TuitionScholarships.AsNoTracking().Where(s => s.OrganizationId == orgId);
        if (!includeInactive) q = q.Where(s => s.Status);
        return await q.OrderBy(s => s.Name).ToListAsync(ct);
    }

    public Task<TuitionScholarship?> GetScholarshipByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.TuitionScholarships.FirstOrDefaultAsync(s => s.OrganizationId == orgId && s.Id == id, ct);

    public Task<bool> ScholarshipCodeExistsAsync(Guid orgId, string code, CancellationToken ct = default)
    {
        var norm = code.Trim().ToUpperInvariant();
        return _db.TuitionScholarships.AnyAsync(s => s.OrganizationId == orgId && s.Code == norm, ct);
    }

    public async Task AddScholarshipAsync(TuitionScholarship scholarship, CancellationToken ct = default) =>
        await _db.TuitionScholarships.AddAsync(scholarship, ct);

    public async Task<IReadOnlyList<TuitionExam>> GetExamTimetableAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.TuitionExams.AsNoTracking()
            .Include(e => e.Course)
            .Include(e => e.Batch)
            .Include(e => e.Subject)
            .AsSplitQuery()
            .Where(e => e.OrganizationId == orgId && e.Status)
            .OrderBy(e => e.ExamDate)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<TuitionExamResult>> GetStudentExamResultsAsync(Guid orgId, Guid studentId, CancellationToken ct = default) =>
        await _db.TuitionExamResults.AsNoTracking()
            .Include(r => r.Exam)
            .Include(r => r.GradeScale)
            .Where(r => r.OrganizationId == orgId && r.StudentId == studentId)
            .OrderBy(r => r.Exam.ExamDate)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<TuitionBatch>> GetTeacherBatchesAsync(Guid orgId, Guid teacherId, CancellationToken ct = default) =>
        await _db.TuitionBatches.AsNoTracking()
            .Where(b => b.OrganizationId == orgId && b.Status && b.PrimaryTeacherId == teacherId)
            .OrderBy(b => b.BatchName)
            .ToListAsync(ct);
}
