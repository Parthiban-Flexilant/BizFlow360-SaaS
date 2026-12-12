using System.Globalization;
using System.Text;
using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities.Tuition;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Tuition;

public sealed record TuitionInstituteProfileDto(
    Guid? Id,
    string InstituteName,
    string? LogoUrl,
    string? Address,
    string? PhoneNumber,
    string? Email,
    string? Website,
    string? ReceiptHeader,
    string? ReceiptFooter,
    string? AuthorizedSignatureText);

public sealed record SaveTuitionInstituteProfileRequest(
    string InstituteName,
    string? LogoUrl,
    string? Address,
    string? PhoneNumber,
    string? Email,
    string? Website,
    string? ReceiptHeader,
    string? ReceiptFooter,
    string? AuthorizedSignatureText);

public sealed record TuitionNoticeDto(
    Guid Id,
    string Title,
    string Message,
    string NoticeType,
    Guid? TargetBatchId,
    Guid? TargetClassId,
    DateOnly StartDate,
    DateOnly? ExpiryDate,
    string? CreatedByUserId,
    bool Status,
    DateTime CreatedAtUtc);

public sealed record SaveTuitionNoticeRequest(
    string Title,
    string Message,
    string NoticeType,
    Guid? TargetBatchId,
    Guid? TargetClassId,
    DateOnly StartDate,
    DateOnly? ExpiryDate);

public sealed record TuitionCommunicationLogDto(
    Guid Id,
    Guid? StudentId,
    Guid? BatchId,
    string RecipientName,
    string RecipientPhone,
    string Channel,
    string Category,
    string MessagePreview,
    string? ReferenceId,
    DateTime SentAtUtc);

public sealed record LogTuitionCommunicationRequest(
    Guid? StudentId,
    Guid? BatchId,
    string RecipientName,
    string RecipientPhone,
    string Channel,
    string Category,
    string MessagePreview,
    string? ReferenceId);

public sealed record TuitionAbsentAlertDto(
    Guid StudentId,
    string StudentName,
    string AdmissionNumber,
    string BatchName,
    DateOnly SessionDate,
    string RecipientName,
    string RecipientPhone,
    string PreparedMessage);

public sealed record TuitionCourseRevenueRowDto(
    string CourseOrDescription,
    int InvoiceItemCount,
    decimal TotalBilled,
    decimal TotalCollected,
    decimal Outstanding);

public sealed record TuitionPartialPaymentInvoiceDto(
    Guid InvoiceId,
    string InvoiceNumber,
    string StudentName,
    string AdmissionNumber,
    DateOnly DueDate,
    decimal NetAmount,
    decimal PaidAmount,
    decimal BalanceAmount,
    string Status);

public interface ITuitionEnhancementService
{
    Task<TuitionInstituteProfileDto> GetInstituteProfileAsync(CancellationToken ct = default);
    Task<TuitionInstituteProfileDto> SaveInstituteProfileAsync(SaveTuitionInstituteProfileRequest req, CancellationToken ct = default);

    Task<IReadOnlyList<TuitionNoticeDto>> GetNoticesAsync(bool includeInactive, CancellationToken ct = default);
    Task<TuitionNoticeDto> CreateNoticeAsync(SaveTuitionNoticeRequest req, string? userId, CancellationToken ct = default);
    Task<TuitionNoticeDto> UpdateNoticeAsync(Guid id, SaveTuitionNoticeRequest req, CancellationToken ct = default);
    Task DeactivateNoticeAsync(Guid id, CancellationToken ct = default);
    Task<TuitionNoticeDto> RestoreNoticeAsync(Guid id, CancellationToken ct = default);

    Task<(byte[] PdfBytes, string FileName)> GeneratePaymentReceiptPdfAsync(Guid paymentId, CancellationToken ct = default);

    Task<IReadOnlyList<TuitionCommunicationLogDto>> GetCommunicationLogsAsync(string? category, CancellationToken ct = default);
    Task<TuitionCommunicationLogDto> LogCommunicationAsync(LogTuitionCommunicationRequest req, CancellationToken ct = default);
    Task<IReadOnlyList<TuitionAbsentAlertDto>> GetAbsentAlertsForSessionAsync(Guid sessionId, CancellationToken ct = default);

    Task<IReadOnlyList<TuitionCourseRevenueRowDto>> GetCourseRevenueReportAsync(CancellationToken ct = default);
    Task<IReadOnlyList<TuitionPartialPaymentInvoiceDto>> GetPartialPaymentsReportAsync(CancellationToken ct = default);

    Task<(byte[] Bytes, string FileName)> ExportReportPdfAsync(string reportType, CancellationToken ct = default);
    Task<(byte[] Bytes, string FileName)> ExportReportExcelCsvAsync(string reportType, CancellationToken ct = default);

    Task<IReadOnlyList<TuitionBatchTransferDto>> GetBatchTransfersAsync(Guid? studentId, CancellationToken ct = default);
    Task<TuitionBatchTransferDto> TransferBatchAsync(TransferBatchRequest req, string? userId, CancellationToken ct = default);
    Task<IReadOnlyList<TuitionScholarshipDto>> GetScholarshipsAsync(bool includeInactive, CancellationToken ct = default);
    Task<TuitionScholarshipDto> CreateScholarshipAsync(CreateTuitionScholarshipRequest req, CancellationToken ct = default);
    Task<TuitionScholarshipDto> SetScholarshipStatusAsync(Guid id, bool active, CancellationToken ct = default);
    Task<IReadOnlyList<TuitionExamTimetableItemDto>> GetExamTimetableAsync(CancellationToken ct = default);
    Task<IReadOnlyList<TuitionStudentProgressPointDto>> GetStudentProgressAsync(Guid studentId, CancellationToken ct = default);
    Task<IReadOnlyList<TuitionTeacherBatchDto>> GetTeacherBatchesAsync(Guid teacherId, CancellationToken ct = default);
}

public sealed record TuitionBatchTransferDto(Guid Id, Guid EnrollmentId, Guid StudentId, Guid FromBatchId, Guid ToBatchId, DateOnly EffectiveDate, string Reason, DateTime TransferredAtUtc);
public sealed record TransferBatchRequest(Guid EnrollmentId, Guid ToBatchId, DateOnly EffectiveDate, string Reason);
public sealed record TuitionScholarshipDto(Guid Id, string Code, string Name, string DiscountType, decimal DiscountValue, string? Criteria, bool Status);
public sealed record CreateTuitionScholarshipRequest(string Code, string Name, string DiscountType, decimal DiscountValue, string? Criteria);
public sealed record TuitionExamTimetableItemDto(Guid ExamId, string ExamName, DateOnly ExamDate, string CourseName, string? BatchName, string? SubjectName, decimal MaxMarks, decimal PassMarks);
public sealed record TuitionStudentProgressPointDto(Guid ExamId, string ExamName, DateOnly ExamDate, decimal MarksObtained, decimal MaxMarks, decimal Percentage, string? GradeName, bool IsPassed);
public sealed record TuitionTeacherBatchDto(Guid BatchId, string BatchCode, string BatchName, string? ScheduleDescription);

public sealed class TuitionEnhancementService : ITuitionEnhancementService
{
    private readonly ITuitionEnhancementRepository _repo;
    private readonly ICoreSaasRepository _coreRepo;
    private readonly ITuitionPhase1Repository _phase1Repo;
    private readonly ICurrentOrganizationService _org;
    private readonly IUnitOfWork _uow;

    public TuitionEnhancementService(
        ITuitionEnhancementRepository repo,
        ICoreSaasRepository coreRepo,
        ITuitionPhase1Repository phase1Repo,
        ICurrentOrganizationService org,
        IUnitOfWork uow)
    {
        _repo = repo;
        _coreRepo = coreRepo;
        _phase1Repo = phase1Repo;
        _org = org;
        _uow = uow;
    }

    public async Task<TuitionInstituteProfileDto> GetInstituteProfileAsync(CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var profile = await _repo.GetInstituteProfileAsync(orgId, ct);
        if (profile is not null)
        {
            return new(profile.Id, profile.InstituteName, profile.LogoUrl, profile.Address, profile.PhoneNumber, profile.Email, profile.Website, profile.ReceiptHeader, profile.ReceiptFooter, profile.AuthorizedSignatureText);
        }

        var org = await _coreRepo.GetOrganizationByIdAsync(orgId, ct);
        return new(null, org?.Name ?? "Tuition Centre", null, null, org?.PhoneNumber, org?.Email, null, "Fee Payment Receipt", "Thank you for your payment.", "Authorized Signatory");
    }

    public async Task<TuitionInstituteProfileDto> SaveInstituteProfileAsync(SaveTuitionInstituteProfileRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var profile = await _repo.GetInstituteProfileAsync(orgId, ct);
        if (profile is null)
        {
            profile = TuitionInstituteProfile.Create(orgId, req.InstituteName, req.LogoUrl, req.Address, req.PhoneNumber, req.Email, req.Website, req.ReceiptHeader, req.ReceiptFooter, req.AuthorizedSignatureText);
            await _repo.AddInstituteProfileAsync(profile, ct);
        }
        else
        {
            profile.Update(req.InstituteName, req.LogoUrl, req.Address, req.PhoneNumber, req.Email, req.Website, req.ReceiptHeader, req.ReceiptFooter, req.AuthorizedSignatureText);
        }

        await _uow.SaveChangesAsync(ct);
        return new(profile.Id, profile.InstituteName, profile.LogoUrl, profile.Address, profile.PhoneNumber, profile.Email, profile.Website, profile.ReceiptHeader, profile.ReceiptFooter, profile.AuthorizedSignatureText);
    }

    public async Task<IReadOnlyList<TuitionNoticeDto>> GetNoticesAsync(bool includeInactive, CancellationToken ct = default)
        => (await _repo.GetNoticesAsync(_org.GetCurrentOrganizationId(), includeInactive, ct)).Select(MapNotice).ToList();

    public async Task<TuitionNoticeDto> CreateNoticeAsync(SaveTuitionNoticeRequest req, string? userId, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var notice = TuitionNotice.Create(orgId, req.Title, req.Message, req.NoticeType, req.TargetBatchId, req.TargetClassId, req.StartDate, req.ExpiryDate, userId);
        await _repo.AddNoticeAsync(notice, ct);
        await _uow.SaveChangesAsync(ct);
        return MapNotice(notice);
    }

    public async Task<TuitionNoticeDto> UpdateNoticeAsync(Guid id, SaveTuitionNoticeRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var notice = await _repo.GetNoticeByIdAsync(orgId, id, ct) ?? throw new NotFoundException(nameof(TuitionNotice), id);
        notice.Update(req.Title, req.Message, req.NoticeType, req.TargetBatchId, req.TargetClassId, req.StartDate, req.ExpiryDate);
        await _uow.SaveChangesAsync(ct);
        return MapNotice(notice);
    }

    public async Task DeactivateNoticeAsync(Guid id, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var notice = await _repo.GetNoticeByIdAsync(orgId, id, ct) ?? throw new NotFoundException(nameof(TuitionNotice), id);
        notice.Deactivate();
        await _uow.SaveChangesAsync(ct);
    }

    public async Task<TuitionNoticeDto> RestoreNoticeAsync(Guid id, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var notice = await _repo.GetNoticeByIdAsync(orgId, id, ct) ?? throw new NotFoundException(nameof(TuitionNotice), id);
        notice.Restore();
        await _uow.SaveChangesAsync(ct);
        return MapNotice(notice);
    }

    public async Task<(byte[] PdfBytes, string FileName)> GeneratePaymentReceiptPdfAsync(Guid paymentId, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var payment = await _repo.GetPaymentWithReceiptContextAsync(orgId, paymentId, ct)
            ?? throw new NotFoundException(nameof(TuitionPayment), paymentId);

        var profile = await GetInstituteProfileAsync(ct);
        var student = payment.Student;
        var activeCourses = string.Join(", ", student.Enrollments
            .Where(e => e.EnrollmentStatus == TuitionEnrollmentStatus.Active && e.Course is not null)
            .Select(e => e.Batch is not null ? $"{e.Course.CourseName} ({e.Batch.BatchName})" : e.Course.CourseName));

        var totalInvoiceNet = payment.Allocations.Sum(a => a.Invoice?.GrandTotal ?? 0m);
        var totalInvoicePaid = payment.Allocations.Sum(a => a.Invoice?.PaidAmount ?? 0m);
        var totalInvoiceBal = payment.Allocations.Sum(a => a.Invoice?.BalanceAmount ?? 0m);
        var previouslyPaid = Math.Max(0m, totalInvoicePaid - payment.Amount);
        var invoiceRefs = payment.Allocations.Count > 0
            ? string.Join(", ", payment.Allocations.Select(a => a.Invoice?.InvoiceNumber ?? a.InvoiceId.ToString()))
            : "Unallocated / Advance";

        var lines = new List<(string Text, bool Bold, int Size)>
        {
            (profile.InstituteName, true, 16),
            (profile.ReceiptHeader ?? "FEE PAYMENT RECEIPT", true, 12),
            (string.Join(" | ", new[] { profile.Address, profile.PhoneNumber, profile.Email, profile.Website }.Where(x => !string.IsNullOrWhiteSpace(x))), false, 9),
            ("--------------------------------------------------------------------------", false, 10),
            ($"Receipt Number : {payment.PaymentNumber}", true, 11),
            ($"Payment Date   : {payment.PaymentDateUtc:yyyy-MM-dd HH:mm} UTC", false, 10),
            ($"Payment Status : {payment.PaymentStatus}", false, 10),
            ("--------------------------------------------------------------------------", false, 10),
            ($"Student Name   : {student.StudentName}", true, 11),
            ($"Admission No   : {student.AdmissionNumber}", false, 10),
            ($"Class / Grade  : {student.ClassGrade?.Name ?? "-"}", false, 10),
            ($"Course / Batch : {(string.IsNullOrWhiteSpace(activeCourses) ? "-" : activeCourses)}", false, 10),
            ("--------------------------------------------------------------------------", false, 10),
            ($"Invoice Ref    : {invoiceRefs}", false, 10),
            ($"Payment Method : {payment.PaymentMethod?.Name ?? "-"}", false, 10),
            ($"Reference No   : {payment.ReferenceNumber ?? "-"}", false, 10),
            ($"Total Invoiced : {totalInvoiceNet.ToString("0.00", CultureInfo.InvariantCulture)}", false, 10),
            ($"Previously Paid: {previouslyPaid.ToString("0.00", CultureInfo.InvariantCulture)}", false, 10),
            ($"Current Payment: {payment.Amount.ToString("0.00", CultureInfo.InvariantCulture)}", true, 12),
            ($"Balance Due    : {totalInvoiceBal.ToString("0.00", CultureInfo.InvariantCulture)}", true, 11),
            ("--------------------------------------------------------------------------", false, 10),
            (string.IsNullOrWhiteSpace(payment.Notes) ? "Notes: -" : $"Notes: {payment.Notes}", false, 9),
            ("", false, 10),
            ($"Authorized Signature: {profile.AuthorizedSignatureText ?? "Authorized Signatory"}", false, 10),
            (profile.ReceiptFooter ?? "Thank you for your payment.", false, 9),
        };

        var pdfBytes = TuitionPdfBuilder.BuildDocument($"Receipt {payment.PaymentNumber}", lines);
        return (pdfBytes, $"Receipt-{payment.PaymentNumber}.pdf");
    }

    public async Task<IReadOnlyList<TuitionCommunicationLogDto>> GetCommunicationLogsAsync(string? category, CancellationToken ct = default)
        => (await _repo.GetCommunicationLogsAsync(_org.GetCurrentOrganizationId(), category, ct))
            .Select(l => new TuitionCommunicationLogDto(l.Id, l.StudentId, l.BatchId, l.RecipientName, l.RecipientPhone, l.Channel, l.Category, l.MessagePreview, l.ReferenceId, l.SentAtUtc)).ToList();

    public async Task<TuitionCommunicationLogDto> LogCommunicationAsync(LogTuitionCommunicationRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var log = TuitionCommunicationLog.Create(orgId, req.StudentId, req.BatchId, req.RecipientName, req.RecipientPhone, req.Channel, req.Category, req.MessagePreview, req.ReferenceId);
        await _repo.AddCommunicationLogAsync(log, ct);
        await _uow.SaveChangesAsync(ct);
        return new(log.Id, log.StudentId, log.BatchId, log.RecipientName, log.RecipientPhone, log.Channel, log.Category, log.MessagePreview, log.ReferenceId, log.SentAtUtc);
    }

    public async Task<IReadOnlyList<TuitionAbsentAlertDto>> GetAbsentAlertsForSessionAsync(Guid sessionId, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var absents = await _repo.GetAbsentAttendancesForSessionAsync(orgId, sessionId, ct);
        return absents.Select(a =>
        {
            var guardian = a.Student.StudentGuardians.FirstOrDefault(sg => sg.IsPrimaryContact)?.Guardian
                ?? a.Student.StudentGuardians.FirstOrDefault()?.Guardian;
            var recipientName = guardian?.FullName ?? a.Student.StudentName;
            var recipientPhone = guardian?.PhoneNumber ?? a.Student.PhoneNumber;
            var batchName = a.BatchSession.Batch?.BatchName ?? "Class";
            var msg = $"Dear {recipientName}, {a.Student.StudentName} ({a.Student.AdmissionNumber}) was marked {a.AttendanceStatus.Name} for {batchName} on {a.BatchSession.SessionDate:yyyy-MM-dd}.";
            return new TuitionAbsentAlertDto(a.StudentId, a.Student.StudentName, a.Student.AdmissionNumber, batchName, a.BatchSession.SessionDate, recipientName, recipientPhone, msg);
        }).ToList();
    }

    public async Task<IReadOnlyList<TuitionCourseRevenueRowDto>> GetCourseRevenueReportAsync(CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var invoices = await _repo.GetInvoicesForReportsAsync(orgId, ct);
        return invoices
            .SelectMany(i => i.Items.Select(item => new { Invoice = i, Item = item }))
            .GroupBy(x => x.Item.Description)
            .Select(g =>
            {
                var billed = g.Sum(x => x.Item.LineTotal);
                var collected = g.Sum(x => x.Invoice.GrandTotal > 0 ? decimal.Round(x.Item.LineTotal * (x.Invoice.PaidAmount / x.Invoice.GrandTotal), 2) : 0m);
                return new TuitionCourseRevenueRowDto(g.Key, g.Count(), decimal.Round(billed, 2), decimal.Round(collected, 2), Math.Max(0m, decimal.Round(billed - collected, 2)));
            })
            .OrderByDescending(r => r.TotalBilled)
            .ToList();
    }

    public async Task<IReadOnlyList<TuitionPartialPaymentInvoiceDto>> GetPartialPaymentsReportAsync(CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var invoices = await _repo.GetInvoicesForReportsAsync(orgId, ct);
        return invoices
            .Where(i => i.InvoiceStatus == TuitionInvoiceStatus.PartiallyPaid)
            .Select(i => new TuitionPartialPaymentInvoiceDto(
                i.Id, i.InvoiceNumber, i.Student?.StudentName ?? string.Empty, i.Student?.AdmissionNumber ?? string.Empty,
                i.DueDate, i.GrandTotal, i.PaidAmount, i.BalanceAmount, i.InvoiceStatus.ToString()))
            .ToList();
    }

    public async Task<(byte[] Bytes, string FileName)> ExportReportPdfAsync(string reportType, CancellationToken ct = default)
    {
        var (title, headers, rows) = await BuildExportTableAsync(reportType, ct);
        var lines = new List<(string Text, bool Bold, int Size)>
        {
            (title, true, 15),
            ($"Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC", false, 9),
            ("--------------------------------------------------------------------------", false, 9),
            (string.Join(" | ", headers), true, 9),
            ("--------------------------------------------------------------------------", false, 9)
        };
        foreach (var row in rows)
        {
            lines.Add((string.Join(" | ", row), false, 9));
        }

        return (TuitionPdfBuilder.BuildDocument(title, lines), $"Tuition-{reportType}-{DateTime.UtcNow:yyyyMMdd}.pdf");
    }

    public async Task<(byte[] Bytes, string FileName)> ExportReportExcelCsvAsync(string reportType, CancellationToken ct = default)
    {
        var (_, headers, rows) = await BuildExportTableAsync(reportType, ct);
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", headers.Select(EscapeCsv)));
        foreach (var row in rows)
        {
            sb.AppendLine(string.Join(",", row.Select(EscapeCsv)));
        }
        var utf8Bom = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return (utf8Bom, $"Tuition-{reportType}-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    private async Task<(string Title, string[] Headers, List<string[]> Rows)> BuildExportTableAsync(string reportType, CancellationToken ct)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var normalized = (reportType ?? "pending-fees").Trim().ToLowerInvariant();
        if (normalized == "student-list")
        {
            var (students, _) = await _phase1Repo.GetStudentsAsync(orgId, false, null, null, null, 1, 1000, cancellationToken: ct);
            return ("Tuition Student List Report", ["AdmissionNo", "StudentName", "Phone", "Type", "Class", "AdmissionDate"],
                students.Select(s => new[] { s.AdmissionNumber, s.StudentName, s.PhoneNumber, s.StudentType?.Name ?? "-", s.ClassGrade?.Name ?? "-", s.AdmissionDate.ToString("yyyy-MM-dd") }).ToList());
        }
        if (normalized == "course-revenue")
        {
            var rev = await GetCourseRevenueReportAsync(ct);
            return ("Tuition Course Revenue Report", ["Item/Course", "Count", "Billed", "Collected", "Outstanding"],
                rev.Select(r => new[] { r.CourseOrDescription, r.InvoiceItemCount.ToString(), r.TotalBilled.ToString("0.00"), r.TotalCollected.ToString("0.00"), r.Outstanding.ToString("0.00") }).ToList());
        }
        if (normalized == "batch-students")
        {
            var enr = await _repo.GetEnrollmentsForReportsAsync(orgId, ct);
            return ("Tuition Batch-wise Students Report", ["Course", "Batch", "AdmissionNo", "StudentName"],
                enr.Select(e => new[] { e.Course?.CourseName ?? "-", e.Batch?.BatchName ?? "-", e.Student?.AdmissionNumber ?? "-", e.Student?.StudentName ?? "-" }).ToList());
        }

        var invoices = await _repo.GetInvoicesForReportsAsync(orgId, ct);
        var pending = invoices.Where(i => i.BalanceAmount > 0).ToList();
        return ("Tuition Pending & Partial Fees Report", ["InvoiceNo", "Student", "AdmissionNo", "DueDate", "Net", "Paid", "Balance", "Status"],
            pending.Select(i => new[] { i.InvoiceNumber, i.Student?.StudentName ?? "-", i.Student?.AdmissionNumber ?? "-", i.DueDate.ToString("yyyy-MM-dd"), i.GrandTotal.ToString("0.00"), i.PaidAmount.ToString("0.00"), i.BalanceAmount.ToString("0.00"), i.InvoiceStatus.ToString() }).ToList());
    }

    private static string EscapeCsv(string val)
    {
        var v = val ?? string.Empty;
        return v.Contains(',') || v.Contains('"') || v.Contains('\n') ? $"\"{v.Replace("\"", "\"\"")}\"" : v;
    }

    private static TuitionNoticeDto MapNotice(TuitionNotice n) =>
        new(n.Id, n.Title, n.Message, n.NoticeType, n.TargetBatchId, n.TargetClassId, n.StartDate, n.ExpiryDate, n.CreatedByUserId, n.Status, n.CreatedAtUtc);

    public async Task<IReadOnlyList<TuitionBatchTransferDto>> GetBatchTransfersAsync(Guid? studentId, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var list = await _repo.GetBatchTransfersAsync(orgId, studentId, ct);
        return list.Select(t => new TuitionBatchTransferDto(t.Id, t.EnrollmentId, t.StudentId, t.FromBatchId, t.ToBatchId, t.EffectiveDate, t.Reason, t.TransferredAtUtc)).ToList();
    }

    public async Task<TuitionBatchTransferDto> TransferBatchAsync(TransferBatchRequest req, string? userId, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var enrollment = await _repo.GetEnrollmentByIdAsync(orgId, req.EnrollmentId, ct)
            ?? throw new NotFoundException(nameof(TuitionEnrollment), req.EnrollmentId);
        var toBatch = await _repo.GetBatchByIdAsync(orgId, req.ToBatchId, ct)
            ?? throw new NotFoundException(nameof(TuitionBatch), req.ToBatchId);
        if (toBatch.CourseId != enrollment.CourseId)
            throw new BusinessRuleException("BatchCourseMismatch", "Target batch must belong to the same course.");

        var fromBatchId = enrollment.BatchId;
        enrollment.TransferBatch(req.ToBatchId);
        var transfer = TuitionBatchTransfer.Create(orgId, enrollment.Id, enrollment.StudentId, fromBatchId, req.ToBatchId, req.EffectiveDate, req.Reason, userId);
        await _repo.AddBatchTransferAsync(transfer, ct);
        await _uow.SaveChangesAsync(ct);

        return new TuitionBatchTransferDto(transfer.Id, transfer.EnrollmentId, transfer.StudentId, transfer.FromBatchId, transfer.ToBatchId, transfer.EffectiveDate, transfer.Reason, transfer.TransferredAtUtc);
    }

    public async Task<IReadOnlyList<TuitionScholarshipDto>> GetScholarshipsAsync(bool includeInactive, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var list = await _repo.GetScholarshipsAsync(orgId, includeInactive, ct);
        return list.Select(s => new TuitionScholarshipDto(s.Id, s.Code, s.Name, s.DiscountType, s.DiscountValue, s.Criteria, s.Status)).ToList();
    }

    public async Task<TuitionScholarshipDto> CreateScholarshipAsync(CreateTuitionScholarshipRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        if (await _repo.ScholarshipCodeExistsAsync(orgId, req.Code, ct))
            throw new BusinessRuleException("DuplicateScholarshipCode", $"Scholarship code '{req.Code.Trim().ToUpperInvariant()}' already exists.");
        var sch = TuitionScholarship.Create(orgId, req.Code, req.Name, req.DiscountType, req.DiscountValue, req.Criteria);
        await _repo.AddScholarshipAsync(sch, ct);
        await _uow.SaveChangesAsync(ct);
        return new TuitionScholarshipDto(sch.Id, sch.Code, sch.Name, sch.DiscountType, sch.DiscountValue, sch.Criteria, sch.Status);
    }

    public async Task<TuitionScholarshipDto> SetScholarshipStatusAsync(Guid id, bool active, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var sch = await _repo.GetScholarshipByIdAsync(orgId, id, ct)
            ?? throw new NotFoundException(nameof(TuitionScholarship), id);
        sch.SetStatus(active);
        await _uow.SaveChangesAsync(ct);
        return new TuitionScholarshipDto(sch.Id, sch.Code, sch.Name, sch.DiscountType, sch.DiscountValue, sch.Criteria, sch.Status);
    }

    public async Task<IReadOnlyList<TuitionExamTimetableItemDto>> GetExamTimetableAsync(CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var exams = await _repo.GetExamTimetableAsync(orgId, ct);
        return exams.Select(e => new TuitionExamTimetableItemDto(
            e.Id, e.ExamName, e.ExamDate, e.Course?.CourseName ?? "-", e.Batch?.BatchName, e.Subject?.Name, e.MaxMarks, e.PassMarks)).ToList();
    }

    public async Task<IReadOnlyList<TuitionStudentProgressPointDto>> GetStudentProgressAsync(Guid studentId, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var results = await _repo.GetStudentExamResultsAsync(orgId, studentId, ct);
        return results.Select(r =>
        {
            var max = r.Exam.MaxMarks > 0 ? r.Exam.MaxMarks : 100m;
            var pct = decimal.Round((r.MarksObtained / max) * 100m, 2);
            return new TuitionStudentProgressPointDto(r.ExamId, r.Exam.ExamName, r.Exam.ExamDate, r.MarksObtained, max, pct, r.GradeScale?.Name, r.IsPassed);
        }).ToList();
    }

    public async Task<IReadOnlyList<TuitionTeacherBatchDto>> GetTeacherBatchesAsync(Guid teacherId, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var batches = await _repo.GetTeacherBatchesAsync(orgId, teacherId, ct);
        return batches.Select(b => new TuitionTeacherBatchDto(b.Id, b.BatchCode, b.BatchName, b.ScheduleSummary)).ToList();
    }
}
