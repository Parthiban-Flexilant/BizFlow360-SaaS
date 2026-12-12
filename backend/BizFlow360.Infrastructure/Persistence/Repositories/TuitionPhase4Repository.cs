using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities.Tuition;
using BizFlow360.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Infrastructure.Persistence.Repositories;

/// <summary>
/// Organization-isolated Tuition Phase 4 & 5 repository (Exams, Results, Dashboard, Enrollment Reports).
/// </summary>
public sealed class TuitionPhase4Repository : ITuitionPhase4Repository
{
    private readonly ApplicationDbContext _db;

    public TuitionPhase4Repository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<(IReadOnlyList<TuitionExam> Items, int TotalCount)> GetExamsAsync(
        Guid organizationId,
        bool includeInactive,
        Guid? batchId,
        Guid? courseId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.TuitionExams
            .AsNoTracking()
            .Where(e => e.OrganizationId == organizationId);

        if (!includeInactive)
            query = query.Where(e => e.Status);
        if (batchId.HasValue)
            query = query.Where(e => e.BatchId == batchId.Value);
        if (courseId.HasValue)
            query = query.Where(e => e.CourseId == courseId.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(e => e.ExamDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(e => e.ExamType)
            .Include(e => e.Course)
            .Include(e => e.Batch)
            .Include(e => e.Subject)
            .Include(e => e.Results)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<TuitionExam?> GetExamByIdAsync(Guid organizationId, Guid examId, CancellationToken cancellationToken = default) =>
        await _db.TuitionExams
            .Where(e => e.OrganizationId == organizationId && e.Id == examId)
            .Include(e => e.ExamType)
            .Include(e => e.Course)
            .Include(e => e.Batch)
            .Include(e => e.Subject)
            .Include(e => e.Results)
                .ThenInclude(r => r.Student)
            .Include(e => e.Results)
                .ThenInclude(r => r.GradeScale)
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken);

    public async Task AddExamAsync(TuitionExam exam, CancellationToken cancellationToken = default) =>
        await _db.TuitionExams.AddAsync(exam, cancellationToken);

    public async Task<TuitionExamResult?> GetExamResultAsync(Guid organizationId, Guid examId, Guid studentId, CancellationToken cancellationToken = default) =>
        await _db.TuitionExamResults
            .FirstOrDefaultAsync(r => r.OrganizationId == organizationId && r.ExamId == examId && r.StudentId == studentId, cancellationToken);

    public async Task AddExamResultAsync(TuitionExamResult result, CancellationToken cancellationToken = default) =>
        await _db.TuitionExamResults.AddAsync(result, cancellationToken);

    public async Task<IReadOnlyList<TuitionExamResult>> GetStudentExamResultsAsync(Guid organizationId, Guid studentId, CancellationToken cancellationToken = default) =>
        await _db.TuitionExamResults
            .AsNoTracking()
            .Where(r => r.OrganizationId == organizationId && r.StudentId == studentId && r.Exam.Status)
            .Include(r => r.Exam)
                .ThenInclude(e => e.ExamType)
            .Include(r => r.Exam)
                .ThenInclude(e => e.Subject)
            .Include(r => r.GradeScale)
            .OrderByDescending(r => r.Exam.ExamDate)
            .ToListAsync(cancellationToken);

    public async Task<TuitionDashboardRawMetrics> GetDashboardRawMetricsAsync(
        Guid organizationId,
        DateOnly today,
        DateOnly monthStart,
        Guid? branchId,
        Guid? academicYearId,
        CancellationToken cancellationToken = default)
    {
        var totalStudents = await _db.TuitionStudents.AsNoTracking()
            .CountAsync(s => s.OrganizationId == organizationId, cancellationToken);

        var activeStudents = await _db.TuitionStudents.AsNoTracking()
            .CountAsync(s => s.OrganizationId == organizationId && s.Status, cancellationToken);

        var newAdmissions = await _db.TuitionStudents.AsNoTracking()
            .CountAsync(s => s.OrganizationId == organizationId && s.Status && s.AdmissionDate >= monthStart && s.AdmissionDate <= today, cancellationToken);

        var activeCourses = await _db.TuitionCourses.AsNoTracking()
            .CountAsync(c => c.OrganizationId == organizationId && c.Status, cancellationToken);

        var batchesQuery = _db.TuitionBatches.AsNoTracking()
            .Where(b => b.OrganizationId == organizationId && b.Status);
        if (branchId.HasValue)
            batchesQuery = batchesQuery.Where(b => b.BranchId == branchId.Value);
        if (academicYearId.HasValue)
            batchesQuery = batchesQuery.Where(b => b.AcademicYearId == academicYearId.Value);

        var activeBatches = await batchesQuery.CountAsync(cancellationToken);

        var activeTeachers = await _db.TuitionTeachers.AsNoTracking()
            .CountAsync(t => t.OrganizationId == organizationId && t.Status, cancellationToken);

        var todayMarks = await _db.TuitionAttendances.AsNoTracking()
            .Where(a =>
                a.OrganizationId == organizationId &&
                a.BatchSession.SessionDate == today &&
                a.BatchSession.SessionStatus != TuitionSessionStatus.Cancelled)
            .Select(a => a.AttendanceStatus.CountsAsPresent)
            .ToListAsync(cancellationToken);

        var monthStartUtc = monthStart.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var todayEndUtc = today.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        var monthlyCollection = await _db.TuitionPayments.AsNoTracking()
            .Where(p =>
                p.OrganizationId == organizationId &&
                p.PaymentStatus == TuitionPaymentStatus.Posted &&
                p.PaymentDateUtc >= monthStartUtc &&
                p.PaymentDateUtc <= todayEndUtc)
            .SumAsync(p => p.Amount, cancellationToken);

        var openInvoices = await _db.TuitionInvoices.AsNoTracking()
            .Where(i =>
                i.OrganizationId == organizationId &&
                i.BalanceAmount > 0m &&
                (i.InvoiceStatus == TuitionInvoiceStatus.Issued || i.InvoiceStatus == TuitionInvoiceStatus.PartiallyPaid))
            .Select(i => new { i.BalanceAmount, i.DueDate })
            .ToListAsync(cancellationToken);

        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var pendingFees = openInvoices.Sum(i => i.BalanceAmount);
        var currentMonthPendingFees = openInvoices.Where(i => i.DueDate >= monthStart && i.DueDate <= monthEnd).Sum(i => i.BalanceAmount);
        var overdueFees = openInvoices.Where(i => i.DueDate < today).Sum(i => i.BalanceAmount);

        var upcomingExams = await _db.TuitionExams.AsNoTracking()
            .Where(e => e.OrganizationId == organizationId && e.Status && e.ExamDate >= today)
            .OrderBy(e => e.ExamDate)
            .Take(5)
            .Include(e => e.ExamType)
            .Include(e => e.Course)
            .Include(e => e.Batch)
            .Include(e => e.Subject)
            .ToListAsync(cancellationToken);

        return new TuitionDashboardRawMetrics(
            totalStudents,
            activeStudents,
            newAdmissions,
            activeCourses,
            activeBatches,
            activeTeachers,
            todayMarks.Count,
            todayMarks.Count(x => x),
            decimal.Round(monthlyCollection, 2, MidpointRounding.AwayFromZero),
            decimal.Round(pendingFees, 2, MidpointRounding.AwayFromZero),
            decimal.Round(overdueFees, 2, MidpointRounding.AwayFromZero),
            upcomingExams,
            decimal.Round(currentMonthPendingFees, 2, MidpointRounding.AwayFromZero));
    }

    public async Task<IReadOnlyList<TuitionCourseEnrollmentMetric>> GetEnrollmentSummaryAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        var batches = await _db.TuitionBatches.AsNoTracking()
            .Where(b => b.OrganizationId == organizationId && b.Status)
            .Include(b => b.Course)
            .Include(b => b.Enrollments.Where(e => e.EnrollmentStatus == TuitionEnrollmentStatus.Active))
            .OrderBy(b => b.Course.CourseName)
            .ThenBy(b => b.BatchName)
            .ToListAsync(cancellationToken);

        return batches.Select(b => new TuitionCourseEnrollmentMetric(
            b.CourseId,
            b.Course?.CourseName ?? string.Empty,
            b.Id,
            b.BatchName,
            b.Enrollments.Count,
            b.MaxCapacity)).ToList();
    }
}
