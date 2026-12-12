using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities.Tuition;
using BizFlow360.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Infrastructure.Persistence.Repositories;

/// <summary>
/// Organization-isolated Tuition Phase 2 repository (Batch Sessions & Attendance).
/// Every query explicitly filters by OrganizationId.
/// </summary>
public sealed class TuitionPhase2Repository : ITuitionPhase2Repository
{
    private readonly ApplicationDbContext _db;

    public TuitionPhase2Repository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<(IReadOnlyList<TuitionBatchSession> Items, int TotalCount)> GetSessionsAsync(
        Guid organizationId,
        Guid? batchId,
        DateOnly? fromDate,
        DateOnly? toDate,
        TuitionSessionStatus? sessionStatus,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.TuitionBatchSessions
            .AsNoTracking()
            .Where(s => s.OrganizationId == organizationId);

        if (batchId.HasValue)
            query = query.Where(s => s.BatchId == batchId.Value);
        if (fromDate.HasValue)
            query = query.Where(s => s.SessionDate >= fromDate.Value);
        if (toDate.HasValue)
            query = query.Where(s => s.SessionDate <= toDate.Value);
        if (sessionStatus.HasValue)
            query = query.Where(s => s.SessionStatus == sessionStatus.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(s => s.SessionDate)
            .ThenByDescending(s => s.StartTime)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(s => s.Batch)
            .Include(s => s.Subject)
            .Include(s => s.Teacher)
            .Include(s => s.Attendances)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<TuitionBatchSession?> GetSessionByIdAsync(Guid organizationId, Guid sessionId, CancellationToken cancellationToken = default) =>
        await _db.TuitionBatchSessions
            .Where(s => s.OrganizationId == organizationId && s.Id == sessionId)
            .Include(s => s.Batch)
            .Include(s => s.Subject)
            .Include(s => s.Teacher)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task AddSessionAsync(TuitionBatchSession session, CancellationToken cancellationToken = default) =>
        await _db.TuitionBatchSessions.AddAsync(session, cancellationToken);

    public async Task<IReadOnlyList<TuitionEnrollment>> GetActiveEnrollmentsForBatchAsync(
        Guid organizationId,
        Guid batchId,
        CancellationToken cancellationToken = default) =>
        await _db.TuitionEnrollments
            .AsNoTracking()
            .Where(e => e.OrganizationId == organizationId && e.BatchId == batchId && e.EnrollmentStatus == TuitionEnrollmentStatus.Active)
            .Include(e => e.Student)
            .OrderBy(e => e.Student.StudentName)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TuitionAttendance>> GetSessionAttendancesAsync(
        Guid organizationId,
        Guid sessionId,
        CancellationToken cancellationToken = default) =>
        await _db.TuitionAttendances
            .AsNoTracking()
            .Where(a => a.OrganizationId == organizationId && a.BatchSessionId == sessionId)
            .Include(a => a.Student)
            .Include(a => a.AttendanceStatus)
            .Include(a => a.AuditHistory.OrderByDescending(h => h.ChangedAtUtc))
                .ThenInclude(h => h.PreviousStatus)
            .Include(a => a.AuditHistory)
                .ThenInclude(h => h.NewStatus)
            .AsSplitQuery()
            .OrderBy(a => a.Student.StudentName)
            .ToListAsync(cancellationToken);

    public async Task<TuitionAttendance?> GetAttendanceBySessionAndEnrollmentAsync(
        Guid organizationId,
        Guid sessionId,
        Guid enrollmentId,
        CancellationToken cancellationToken = default) =>
        await _db.TuitionAttendances
            .Include(a => a.AuditHistory)
            .FirstOrDefaultAsync(a =>
                a.OrganizationId == organizationId &&
                a.BatchSessionId == sessionId &&
                a.EnrollmentId == enrollmentId,
                cancellationToken);

    public async Task AddAttendanceAsync(TuitionAttendance attendance, CancellationToken cancellationToken = default) =>
        await _db.TuitionAttendances.AddAsync(attendance, cancellationToken);

    public async Task<IReadOnlyList<TuitionAttendance>> GetAttendancesByStudentAsync(
        Guid organizationId,
        Guid studentId,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default)
    {
        var query = _db.TuitionAttendances
            .AsNoTracking()
            .Where(a => a.OrganizationId == organizationId && a.StudentId == studentId);

        if (fromDate.HasValue)
            query = query.Where(a => a.BatchSession.SessionDate >= fromDate.Value);
        if (toDate.HasValue)
            query = query.Where(a => a.BatchSession.SessionDate <= toDate.Value);

        return await query
            .Include(a => a.BatchSession)
                .ThenInclude(s => s.Batch)
            .Include(a => a.BatchSession)
                .ThenInclude(s => s.Subject)
            .Include(a => a.AttendanceStatus)
            .OrderByDescending(a => a.BatchSession.SessionDate)
            .ThenByDescending(a => a.BatchSession.StartTime)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TuitionAttendance>> GetAttendancesInRangeAsync(
        Guid organizationId,
        DateOnly fromDate,
        DateOnly toDate,
        Guid? batchId,
        CancellationToken cancellationToken = default)
    {
        var query = _db.TuitionAttendances
            .AsNoTracking()
            .Where(a =>
                a.OrganizationId == organizationId &&
                a.BatchSession.SessionDate >= fromDate &&
                a.BatchSession.SessionDate <= toDate &&
                a.BatchSession.SessionStatus != TuitionSessionStatus.Cancelled);

        if (batchId.HasValue)
            query = query.Where(a => a.BatchSession.BatchId == batchId.Value);

        return await query
            .Include(a => a.BatchSession)
                .ThenInclude(s => s.Batch)
            .Include(a => a.Student)
            .Include(a => a.AttendanceStatus)
            .ToListAsync(cancellationToken);
    }
}
