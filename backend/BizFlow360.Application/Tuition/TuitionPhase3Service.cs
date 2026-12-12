using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities.Tuition;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Tuition;

public sealed class TuitionPhase3Service : ITuitionPhase3Service
{
    private readonly ITuitionPhase3Repository _repository;
    private readonly ITuitionPhase1Repository _phase1Repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentOrganizationService _currentOrgService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public TuitionPhase3Service(
        ITuitionPhase3Repository repository,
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

    public async Task<TuitionPagedResult<TuitionFeePlanDto>> GetFeePlansAsync(
        bool includeInactive,
        Guid? courseId,
        Guid? batchId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var (items, total) = await _repository.GetFeePlansAsync(orgId, includeInactive, courseId, batchId, page, pageSize, cancellationToken);
        return new TuitionPagedResult<TuitionFeePlanDto>(items.Select(MapFeePlan).ToList(), total, page, pageSize);
    }

    public async Task<TuitionFeePlanDto> CreateFeePlanAsync(SaveFeePlanRequest request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        await ValidateFeePlanReferencesAsync(orgId, request, cancellationToken);

        var plan = TuitionFeePlan.Create(
            orgId,
            request.PlanName,
            request.CourseId,
            request.BatchId,
            request.FeeTypeId,
            request.Amount,
            request.BillingCycle,
            request.DueDayOfMonth);

        await _repository.AddFeePlanAsync(plan, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _repository.GetFeePlanByIdAsync(orgId, plan.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionFeePlan), plan.Id);
        return MapFeePlan(saved);
    }

    public async Task<TuitionFeePlanDto> UpdateFeePlanAsync(Guid id, SaveFeePlanRequest request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var plan = await _repository.GetFeePlanByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionFeePlan), id);

        await ValidateFeePlanReferencesAsync(orgId, request, cancellationToken);
        plan.Update(request.PlanName, request.CourseId, request.BatchId, request.FeeTypeId, request.Amount, request.BillingCycle, request.DueDayOfMonth);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var updated = await _repository.GetFeePlanByIdAsync(orgId, plan.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionFeePlan), plan.Id);
        return MapFeePlan(updated);
    }

    public async Task SoftDeleteFeePlanAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var plan = await _repository.GetFeePlanByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionFeePlan), id);

        plan.Deactivate();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<TuitionFeePlanDto> RestoreFeePlanAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var plan = await _repository.GetFeePlanByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionFeePlan), id);

        plan.Restore();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapFeePlan(plan);
    }

    public async Task<TuitionPagedResult<TuitionInvoiceDto>> GetInvoicesAsync(
        Guid? studentId,
        TuitionInvoiceStatus? status,
        string? billingMonth,
        bool overdueOnly,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var today = DateOnly.FromDateTime(_dateTimeProvider.UtcNow);

        var (items, total) = await _repository.GetInvoicesAsync(orgId, studentId, status, billingMonth, overdueOnly, today, page, pageSize, cancellationToken);
        return new TuitionPagedResult<TuitionInvoiceDto>(items.Select(MapInvoice).ToList(), total, page, pageSize);
    }

    public async Task<TuitionInvoiceDto> GetInvoiceByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var invoice = await _repository.GetInvoiceByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionInvoice), id);
        return MapInvoice(invoice);
    }

    public async Task<TuitionInvoiceDto> CreateInvoiceAsync(CreateTuitionInvoiceRequest request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var student = await _phase1Repository.GetStudentByIdAsync(orgId, request.StudentId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionStudent), request.StudentId);
        if (!student.Status)
            throw new BusinessRuleException("InactiveStudent", "Cannot create an invoice for an inactive student.");

        var utcNow = _dateTimeProvider.UtcNow;
        var issueDate = request.IssueDate ?? DateOnly.FromDateTime(utcNow);
        var dueDate = request.DueDate ?? issueDate.AddDays(10);
        var invoiceNo = GenerateNumber("TINV", utcNow);

        var items = (request.Items ?? []).Select(i =>
            (i.EnrollmentId, i.FeePlanId, i.FeeTypeId, i.Description, i.Quantity, i.UnitAmount, i.DiscountAmount));

        var invoice = TuitionInvoice.Create(
            orgId,
            invoiceNo,
            student.Id,
            request.BillingMonth,
            issueDate,
            dueDate,
            request.DiscountAmount,
            request.TaxAmount,
            request.Notes,
            request.IssueImmediately,
            items);

        await _repository.AddInvoiceAsync(invoice, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetInvoiceByIdAsync(invoice.Id, cancellationToken);
    }

    public async Task<TuitionInvoiceDto> GenerateConsolidatedMonthlyInvoiceAsync(
        GenerateConsolidatedMonthlyInvoiceRequest request,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        if (string.IsNullOrWhiteSpace(request.BillingMonth) || request.BillingMonth.Trim().Length != 7)
            throw new ValidationException(new Dictionary<string, string[]> { [nameof(request.BillingMonth)] = ["BillingMonth must be in YYYY-MM format."] });

        var billingMonth = request.BillingMonth.Trim();
        var student = await _phase1Repository.GetStudentByIdAsync(orgId, request.StudentId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionStudent), request.StudentId);
        if (!student.Status)
            throw new BusinessRuleException("InactiveStudent", "Cannot bill an inactive student.");

        if (await _repository.ConsolidatedInvoiceExistsAsync(orgId, student.Id, billingMonth, cancellationToken))
            throw new BusinessRuleException("DuplicateMonthlyInvoice", $"An active invoice already exists for {student.StudentName} for {billingMonth}.");

        var activeEnrollments = await _repository.GetActiveEnrollmentsWithDetailsForStudentAsync(orgId, student.Id, cancellationToken);
        if (request.EnrollmentIds is { Count: > 0 })
        {
            var filter = request.EnrollmentIds.ToHashSet();
            activeEnrollments = activeEnrollments.Where(e => filter.Contains(e.Id)).ToList();
        }

        var lineItems = new List<(Guid? EnrollmentId, Guid? FeePlanId, Guid? FeeTypeId, string Description, decimal Quantity, decimal UnitAmount, decimal DiscountAmount)>();

        foreach (var en in activeEnrollments)
        {
            decimal amount = en.Course?.DefaultMonthlyFee ?? 0m;
            Guid? feeTypeId = null;

            if (en.FeePlanId.HasValue)
            {
                var plan = await _repository.GetFeePlanByIdAsync(orgId, en.FeePlanId.Value, cancellationToken);
                if (plan is not null && plan.Status)
                {
                    amount = plan.Amount;
                    feeTypeId = plan.FeeTypeId;
                }
            }

            lineItems.Add((
                en.Id,
                en.FeePlanId,
                feeTypeId,
                $"{en.Course?.CourseName ?? "Course"} ({en.Batch?.BatchName ?? "Batch"}) — {billingMonth}",
                1m,
                amount,
                0m));
        }

        foreach (var extra in request.AdditionalItems ?? [])
        {
            lineItems.Add((extra.EnrollmentId, extra.FeePlanId, extra.FeeTypeId, extra.Description, extra.Quantity, extra.UnitAmount, extra.DiscountAmount));
        }

        if (lineItems.Count == 0)
            throw new BusinessRuleException("NoBillableEnrollments", "No active enrollments or additional fee items found for consolidated billing.");

        var utcNow = _dateTimeProvider.UtcNow;
        var issueDate = request.IssueDate ?? DateOnly.FromDateTime(utcNow);
        var dueDate = request.DueDate ?? issueDate.AddDays(10);
        var invoiceNo = GenerateNumber("TINV", utcNow);

        var invoice = TuitionInvoice.Create(
            orgId,
            invoiceNo,
            student.Id,
            billingMonth,
            issueDate,
            dueDate,
            request.DiscountAmount,
            request.TaxAmount,
            request.Notes,
            request.IssueImmediately,
            lineItems);

        await _repository.AddInvoiceAsync(invoice, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetInvoiceByIdAsync(invoice.Id, cancellationToken);
    }

    public async Task<TuitionInvoiceDto> IssueInvoiceAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var invoice = await _repository.GetInvoiceByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionInvoice), id);

        invoice.Issue();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetInvoiceByIdAsync(invoice.Id, cancellationToken);
    }

    public async Task<TuitionInvoiceDto> CancelOrVoidInvoiceAsync(Guid id, CancelOrVoidInvoiceRequest request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var invoice = await _repository.GetInvoiceByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionInvoice), id);

        invoice.CancelOrVoid(request.TargetStatus, request.Reason);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetInvoiceByIdAsync(invoice.Id, cancellationToken);
    }

    public async Task<TuitionPagedResult<TuitionPaymentDto>> GetPaymentsAsync(
        Guid? studentId,
        TuitionPaymentStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var (items, total) = await _repository.GetPaymentsAsync(orgId, studentId, status, page, pageSize, cancellationToken);
        return new TuitionPagedResult<TuitionPaymentDto>(items.Select(MapPayment).ToList(), total, page, pageSize);
    }

    public async Task<TuitionPaymentDto> RecordPaymentAsync(RecordTuitionPaymentRequest request, string currentUserId, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();

        var student = await _phase1Repository.GetStudentByIdAsync(orgId, request.StudentId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionStudent), request.StudentId);
        if (!student.Status)
            throw new BusinessRuleException("InactiveStudent", "Cannot record payment for an inactive student.");

        var method = await _phase1Repository.GetMasterByIdAsync<TuitionPaymentMethod>(orgId, request.PaymentMethodId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionPaymentMethod), request.PaymentMethodId);
        if (!method.Status)
            throw new BusinessRuleException("InactiveMasterSelected", $"Payment method '{method.Name}' is inactive.");

        var utcNow = _dateTimeProvider.UtcNow;
        var paymentNo = GenerateNumber("TPAY", utcNow);
        var payment = TuitionPayment.Create(
            orgId,
            paymentNo,
            student.Id,
            method.Id,
            request.Amount,
            utcNow,
            request.ReferenceNumber,
            request.Notes,
            currentUserId);

        await _repository.AddPaymentAsync(payment, cancellationToken);

        foreach (var alloc in request.Allocations ?? [])
        {
            var invoice = await _repository.GetInvoiceByIdAsync(orgId, alloc.InvoiceId, cancellationToken)
                ?? throw new NotFoundException(nameof(TuitionInvoice), alloc.InvoiceId);
            payment.AddAllocation(invoice, alloc.Amount, utcNow);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _repository.GetPaymentByIdAsync(orgId, payment.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionPayment), payment.Id);
        return MapPayment(saved);
    }

    public async Task<TuitionPaymentDto> AllocatePaymentAsync(Guid paymentId, AllocatePaymentRequest request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var payment = await _repository.GetPaymentByIdAsync(orgId, paymentId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionPayment), paymentId);

        var utcNow = _dateTimeProvider.UtcNow;
        foreach (var alloc in request.Allocations ?? [])
        {
            var invoice = await _repository.GetInvoiceByIdAsync(orgId, alloc.InvoiceId, cancellationToken)
                ?? throw new NotFoundException(nameof(TuitionInvoice), alloc.InvoiceId);
            payment.AddAllocation(invoice, alloc.Amount, utcNow);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var updated = await _repository.GetPaymentByIdAsync(orgId, payment.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionPayment), payment.Id);
        return MapPayment(updated);
    }

    public async Task<TuitionPaymentDto> ReversePaymentAsync(Guid paymentId, ReversePaymentRequest request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var payment = await _repository.GetPaymentByIdAsync(orgId, paymentId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionPayment), paymentId);

        payment.Reverse(request.TargetStatus, request.Reason);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var updated = await _repository.GetPaymentByIdAsync(orgId, payment.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionPayment), payment.Id);
        return MapPayment(updated);
    }

    public async Task<IReadOnlyList<TuitionOutstandingInvoiceReportDto>> GetOutstandingReportAsync(bool overdueOnly = false, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var today = DateOnly.FromDateTime(_dateTimeProvider.UtcNow);
        var invoices = await _repository.GetAllOutstandingInvoicesAsync(orgId, cancellationToken);

        var rows = invoices.Select(i => new TuitionOutstandingInvoiceReportDto(
            i.Id,
            i.InvoiceNumber,
            i.StudentId,
            i.Student?.AdmissionNumber ?? string.Empty,
            i.Student?.StudentName ?? string.Empty,
            i.BillingMonth,
            i.DueDate,
            i.GrandTotal,
            i.PaidAmount,
            i.BalanceAmount,
            i.DueDate < today));

        if (overdueOnly)
            rows = rows.Where(r => r.IsOverdue);

        return rows.ToList();
    }

    public async Task<TuitionCollectionSummaryDto> GetCollectionSummaryAsync(DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var fromUtc = fromDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toUtc = toDate.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        var payments = await _repository.GetPostedPaymentsInRangeAsync(orgId, fromUtc, toUtc, cancellationToken);
        var total = decimal.Round(payments.Sum(p => p.Amount), 2, MidpointRounding.AwayFromZero);
        var byMethod = payments
            .GroupBy(p => p.PaymentMethod?.Name ?? "Other")
            .ToDictionary(g => g.Key, g => decimal.Round(g.Sum(x => x.Amount), 2, MidpointRounding.AwayFromZero));

        return new TuitionCollectionSummaryDto(fromDate, toDate, total, payments.Count, byMethod);
    }

    private async Task ValidateFeePlanReferencesAsync(Guid orgId, SaveFeePlanRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.PlanName))
            throw new ValidationException(new Dictionary<string, string[]> { [nameof(request.PlanName)] = ["Plan name is required."] });

        var feeType = await _phase1Repository.GetMasterByIdAsync<TuitionFeeType>(orgId, request.FeeTypeId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionFeeType), request.FeeTypeId);
        if (!feeType.Status)
            throw new BusinessRuleException("InactiveMasterSelected", $"Fee type '{feeType.Name}' is inactive.");

        if (request.CourseId.HasValue)
        {
            var course = await _phase1Repository.GetCourseByIdAsync(orgId, request.CourseId.Value, cancellationToken)
                ?? throw new NotFoundException(nameof(TuitionCourse), request.CourseId.Value);
            if (!course.Status)
                throw new BusinessRuleException("InactiveCourse", $"Course '{course.CourseName}' is inactive.");
        }

        if (request.BatchId.HasValue)
        {
            var batch = await _phase1Repository.GetBatchByIdAsync(orgId, request.BatchId.Value, cancellationToken)
                ?? throw new NotFoundException(nameof(TuitionBatch), request.BatchId.Value);
            if (!batch.Status)
                throw new BusinessRuleException("InactiveBatch", $"Batch '{batch.BatchName}' is inactive.");
        }
    }

    private static string GenerateNumber(string prefix, DateTime utcNow) =>
        $"{prefix}-{utcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

    private static TuitionFeePlanDto MapFeePlan(TuitionFeePlan p) =>
        new(p.Id, p.PlanName, p.CourseId, p.Course?.CourseName, p.BatchId, p.Batch?.BatchName, p.FeeTypeId, p.FeeType?.Name ?? string.Empty, p.Amount, p.BillingCycle, p.DueDayOfMonth, p.Status);

    private static TuitionInvoiceDto MapInvoice(TuitionInvoice i) =>
        new(
            i.Id,
            i.InvoiceNumber,
            i.StudentId,
            i.Student?.AdmissionNumber ?? string.Empty,
            i.Student?.StudentName ?? string.Empty,
            i.BillingMonth,
            i.IssueDate,
            i.DueDate,
            i.Subtotal,
            i.DiscountAmount,
            i.TaxAmount,
            i.GrandTotal,
            i.PaidAmount,
            i.BalanceAmount,
            i.InvoiceStatus,
            i.Notes,
            i.Items.Select(x => new TuitionInvoiceItemDto(x.Id, x.EnrollmentId, x.FeePlanId, x.FeeTypeId, x.Description, x.Quantity, x.UnitAmount, x.DiscountAmount, x.LineTotal)).ToList(),
            i.Allocations.Select(a => new TuitionInvoiceAllocationSummaryDto(a.Id, a.PaymentId, a.Payment?.PaymentNumber ?? string.Empty, a.AllocatedAmount, a.AllocatedAtUtc, a.IsReversed)).ToList());

    private static TuitionPaymentDto MapPayment(TuitionPayment p) =>
        new(
            p.Id,
            p.PaymentNumber,
            p.StudentId,
            p.Student?.AdmissionNumber ?? string.Empty,
            p.Student?.StudentName ?? string.Empty,
            p.PaymentMethodId,
            p.PaymentMethod?.Name ?? string.Empty,
            p.Amount,
            p.AllocatedAmount,
            p.UnallocatedAmount,
            p.PaymentDateUtc,
            p.ReferenceNumber,
            p.Notes,
            p.PaymentStatus,
            p.RecordedByUserId,
            p.Allocations.Select(a => new TuitionPaymentAllocationDto(a.Id, a.InvoiceId, a.Invoice?.InvoiceNumber ?? string.Empty, a.AllocatedAmount, a.AllocatedAtUtc, a.IsReversed)).ToList());
}
