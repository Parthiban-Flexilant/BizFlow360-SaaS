using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities.Tuition;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Tuition;

public sealed class TuitionPhase2Service : ITuitionPhase2Service
{
    private readonly ITuitionPhase2Repository _repository;
    private readonly ITuitionPhase1Repository _phase1Repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentOrganizationService _currentOrgService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public TuitionPhase2Service(
        ITuitionPhase2Repository repository,
        ITuitionPhase1Repository phase1Repository,
        IUnitOfWork unitOfWork,
        ICurrentOrganizationService currentOrgService,
        IDateTimeProvider dateTimeProvider)
    {
        _repository = repository;
        _phase1Repository = phase1Repository;
        _unitOfWork = unitOfWork;
        _currentOrgService = currentOrgService;
        _dateTimeProvider = dateTimeProvider;
    }

    private Guid RequireOrganizationId() => _currentOrgService.GetCurrentOrganizationId();

    public async Task<TuitionPagedResult<TuitionBatchSessionDto>> GetSessionsAsync(
        Guid? batchId,
        DateOnly? fromDate,
        DateOnly? toDate,
        TuitionSessionStatus? sessionStatus,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var (items, total) = await _repository.GetSessionsAsync(orgId, batchId, fromDate, toDate, sessionStatus, page, pageSize, cancellationToken);
        return new TuitionPagedResult<TuitionBatchSessionDto>(items.Select(MapSession).ToList(), total, page, pageSize);
    }

    public async Task<TuitionBatchSessionDto> CreateSessionAsync(CreateBatchSessionRequest request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();

        var batch = await _phase1Repository.GetBatchByIdAsync(orgId, request.BatchId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionBatch), request.BatchId);
        if (!batch.Status)
            throw new BusinessRuleException("InactiveBatch", $"Batch '{batch.BatchName}' is inactive.");

        if (request.SubjectId.HasValue)
        {
            var subj = await _phase1Repository.GetMasterByIdAsync<TuitionSubject>(orgId, request.SubjectId.Value, cancellationToken)
                ?? throw new NotFoundException(nameof(TuitionSubject), request.SubjectId.Value);
            if (!subj.Status)
                throw new BusinessRuleException("InactiveMasterSelected", $"Subject '{subj.Name}' is inactive.");
        }

        if (request.TeacherId.HasValue)
        {
            var teacher = await _phase1Repository.GetTeacherByIdAsync(orgId, request.TeacherId.Value, cancellationToken)
                ?? throw new NotFoundException(nameof(TuitionTeacher), request.TeacherId.Value);
            if (!teacher.Status)
                throw new BusinessRuleException("InactiveTeacher", $"Teacher '{teacher.FullName}' is inactive.");
        }

        var session = TuitionBatchSession.Create(
            orgId,
            batch.Id,
            request.SubjectId,
            request.TeacherId,
            request.SessionDate,
            request.StartTime,
            request.EndTime,
            request.Topic,
            request.Notes);

        await _repository.AddSessionAsync(session, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _repository.GetSessionByIdAsync(orgId, session.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionBatchSession), session.Id);
        return MapSession(saved);
    }

    public async Task<TuitionBatchSessionDto> ChangeSessionStatusAsync(Guid sessionId, ChangeSessionStatusRequest request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        if (!Enum.IsDefined(request.Status))
            throw new ValidationException(new Dictionary<string, string[]> { [nameof(request.Status)] = ["Invalid session status."] });

        var session = await _repository.GetSessionByIdAsync(orgId, sessionId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionBatchSession), sessionId);

        session.ChangeStatus(request.Status, request.Notes);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var updated = await _repository.GetSessionByIdAsync(orgId, session.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionBatchSession), session.Id);
        return MapSession(updated);
    }

    public async Task<IReadOnlyList<TuitionAttendanceRecordDto>> GetSessionAttendanceAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var session = await _repository.GetSessionByIdAsync(orgId, sessionId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionBatchSession), sessionId);

        var existingAttendances = await _repository.GetSessionAttendancesAsync(orgId, sessionId, cancellationToken);
        var activeEnrollments = await _repository.GetActiveEnrollmentsForBatchAsync(orgId, session.BatchId, cancellationToken);

        var attendanceByEnrollment = existingAttendances.ToDictionary(a => a.EnrollmentId);
        var result = new List<TuitionAttendanceRecordDto>();

        // Include existing recorded attendances (even if enrollment later dropped) + unmarked active enrollments
        foreach (var att in existingAttendances)
        {
            result.Add(MapAttendanceRecord(att));
        }

        foreach (var en in activeEnrollments)
        {
            if (!attendanceByEnrollment.ContainsKey(en.Id))
            {
                result.Add(new TuitionAttendanceRecordDto(
                    AttendanceId: null,
                    EnrollmentId: en.Id,
                    StudentId: en.StudentId,
                    AdmissionNumber: en.Student?.AdmissionNumber ?? string.Empty,
                    StudentName: en.Student?.StudentName ?? string.Empty,
                    AttendanceStatusId: null,
                    AttendanceStatusName: null,
                    CountsAsPresent: null,
                    Remarks: null,
                    RecordedAtUtc: null,
                    AuditHistory: []));
            }
        }

        return result.OrderBy(r => r.StudentName).ToList();
    }

    public async Task<IReadOnlyList<TuitionAttendanceRecordDto>> RecordSessionAttendanceAsync(
        Guid sessionId,
        RecordSessionAttendanceRequest request,
        string currentUserId,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var session = await _repository.GetSessionByIdAsync(orgId, sessionId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionBatchSession), sessionId);

        if (session.SessionStatus == TuitionSessionStatus.Cancelled)
            throw new BusinessRuleException("SessionCancelled", "Cannot record attendance for a cancelled session.");

        var entries = request.Entries ?? [];
        if (entries.Count == 0)
            throw new ValidationException(new Dictionary<string, string[]> { ["Entries"] = ["At least one attendance entry is required."] });

        var duplicateEnrollment = entries.GroupBy(e => e.EnrollmentId).FirstOrDefault(g => g.Count() > 1);
        if (duplicateEnrollment is not null)
            throw new BusinessRuleException("DuplicateAttendanceEntry", "Duplicate enrollment entry in attendance submission.");

        var utcNow = _dateTimeProvider.UtcNow;

        foreach (var entry in entries)
        {
            var statusMaster = await _phase1Repository.GetMasterByIdAsync<TuitionAttendanceStatus>(orgId, entry.AttendanceStatusId, cancellationToken)
                ?? throw new NotFoundException(nameof(TuitionAttendanceStatus), entry.AttendanceStatusId);
            if (!statusMaster.Status)
                throw new BusinessRuleException("InactiveMasterSelected", $"Attendance status '{statusMaster.Name}' is inactive.");

            var existing = await _repository.GetAttendanceBySessionAndEnrollmentAsync(orgId, sessionId, entry.EnrollmentId, cancellationToken);
            if (existing is not null)
            {
                existing.UpdateStatus(statusMaster.Id, entry.Remarks, currentUserId, utcNow);
            }
            else
            {
                var enrollment = await _phase1Repository.GetEnrollmentByIdAsync(orgId, entry.EnrollmentId, cancellationToken)
                    ?? throw new NotFoundException(nameof(TuitionEnrollment), entry.EnrollmentId);

                if (enrollment.BatchId != session.BatchId)
                    throw new BusinessRuleException("EnrollmentBatchMismatch", "Enrollment does not belong to this session's batch.");

                if (enrollment.EnrollmentStatus != TuitionEnrollmentStatus.Active)
                    throw new BusinessRuleException("InactiveEnrollment", "Only active enrollments can receive new attendance records.");

                var attendance = TuitionAttendance.Create(
                    orgId,
                    session.Id,
                    enrollment.Id,
                    enrollment.StudentId,
                    statusMaster.Id,
                    entry.Remarks,
                    currentUserId,
                    utcNow);

                await _repository.AddAttendanceAsync(attendance, cancellationToken);
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetSessionAttendanceAsync(sessionId, cancellationToken);
    }

    public async Task<TuitionStudentAttendanceSummaryDto> GetStudentAttendanceAsync(
        Guid studentId,
        DateOnly? fromDate,
        DateOnly? toDate,
        decimal lowThresholdPercentage = 75m,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var student = await _phase1Repository.GetStudentByIdAsync(orgId, studentId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionStudent), studentId);

        var rows = await _repository.GetAttendancesByStudentAsync(orgId, student.Id, fromDate, toDate, cancellationToken);
        var validRows = rows.Where(r => r.BatchSession.SessionStatus != TuitionSessionStatus.Cancelled).ToList();

        var total = validRows.Count;
        var present = validRows.Count(r => r.AttendanceStatus.CountsAsPresent);
        var absent = total - present;
        var pct = total == 0 ? 100m : decimal.Round((decimal)present / total * 100m, 2, MidpointRounding.AwayFromZero);

        var items = validRows.Select(r => new TuitionStudentAttendanceItemDto(
            r.Id,
            r.BatchSessionId,
            r.BatchSession.SessionDate,
            r.BatchSession.StartTime,
            r.BatchSession.EndTime,
            r.BatchSession.Batch?.BatchName ?? string.Empty,
            r.BatchSession.Subject?.Name,
            r.BatchSession.Topic,
            r.AttendanceStatusId,
            r.AttendanceStatus.Name,
            r.AttendanceStatus.CountsAsPresent,
            r.Remarks,
            r.RecordedAtUtc)).ToList();

        return new TuitionStudentAttendanceSummaryDto(
            student.Id,
            total,
            present,
            absent,
            pct,
            total > 0 && pct < lowThresholdPercentage,
            items);
    }

    public async Task<IReadOnlyList<TuitionBatchAttendanceReportDto>> GetDailyAttendanceReportAsync(
        DateOnly date,
        Guid? batchId,
        CancellationToken cancellationToken = default) =>
        await BuildBatchReportAsync(date, date, batchId, cancellationToken);

    public async Task<IReadOnlyList<TuitionBatchAttendanceReportDto>> GetMonthlyAttendanceReportAsync(
        int year,
        int month,
        Guid? batchId,
        CancellationToken cancellationToken = default)
    {
        var from = new DateOnly(year, month, 1);
        var to = from.AddMonths(1).AddDays(-1);
        return await BuildBatchReportAsync(from, to, batchId, cancellationToken);
    }

    public async Task<IReadOnlyList<TuitionLowAttendanceStudentDto>> GetLowAttendanceReportAsync(
        DateOnly fromDate,
        DateOnly toDate,
        Guid? batchId,
        decimal thresholdPercentage = 75m,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var rows = await _repository.GetAttendancesInRangeAsync(orgId, fromDate, toDate, batchId, cancellationToken);

        return rows
            .GroupBy(r => new { r.StudentId, AdmissionNumber = r.Student?.AdmissionNumber ?? string.Empty, StudentName = r.Student?.StudentName ?? string.Empty })
            .Select(g =>
            {
                var total = g.Count();
                var present = g.Count(x => x.AttendanceStatus.CountsAsPresent);
                var pct = total == 0 ? 100m : decimal.Round((decimal)present / total * 100m, 2, MidpointRounding.AwayFromZero);
                return new TuitionLowAttendanceStudentDto(g.Key.StudentId, g.Key.AdmissionNumber, g.Key.StudentName, total, present, pct);
            })
            .Where(s => s.TotalSessions > 0 && s.AttendancePercentage < thresholdPercentage)
            .OrderBy(s => s.AttendancePercentage)
            .ToList();
    }

    private async Task<IReadOnlyList<TuitionBatchAttendanceReportDto>> BuildBatchReportAsync(
        DateOnly fromDate,
        DateOnly toDate,
        Guid? batchId,
        CancellationToken cancellationToken)
    {
        var orgId = RequireOrganizationId();
        var rows = await _repository.GetAttendancesInRangeAsync(orgId, fromDate, toDate, batchId, cancellationToken);

        return rows
            .GroupBy(r => new { r.BatchSession.BatchId, BatchName = r.BatchSession.Batch?.BatchName ?? string.Empty })
            .Select(g =>
            {
                var total = g.Count();
                var present = g.Count(x => x.AttendanceStatus.CountsAsPresent);
                var pct = total == 0 ? 0m : decimal.Round((decimal)present / total * 100m, 2, MidpointRounding.AwayFromZero);
                return new TuitionBatchAttendanceReportDto(g.Key.BatchId, g.Key.BatchName, total, present, total - present, pct);
            })
            .OrderBy(b => b.BatchName)
            .ToList();
    }

    private static TuitionBatchSessionDto MapSession(TuitionBatchSession s) =>
        new(
            s.Id,
            s.BatchId,
            s.Batch?.BatchName ?? string.Empty,
            s.SubjectId,
            s.Subject?.Name,
            s.TeacherId,
            s.Teacher?.FullName,
            s.SessionDate,
            s.StartTime,
            s.EndTime,
            s.Topic,
            s.Notes,
            s.SessionStatus,
            s.Attendances.Count);

    private static TuitionAttendanceRecordDto MapAttendanceRecord(TuitionAttendance a) =>
        new(
            a.Id,
            a.EnrollmentId,
            a.StudentId,
            a.Student?.AdmissionNumber ?? string.Empty,
            a.Student?.StudentName ?? string.Empty,
            a.AttendanceStatusId,
            a.AttendanceStatus?.Name,
            a.AttendanceStatus?.CountsAsPresent,
            a.Remarks,
            a.RecordedAtUtc,
            a.AuditHistory
                .OrderByDescending(h => h.ChangedAtUtc)
                .Select(h => new TuitionAttendanceAuditDto(
                    h.Id,
                    h.PreviousStatus?.Name,
                    h.NewStatus?.Name ?? string.Empty,
                    h.Remarks,
                    h.ChangedByUserId,
                    h.ChangedAtUtc))
                .ToList());
}
