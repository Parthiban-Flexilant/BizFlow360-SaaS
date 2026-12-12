using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities.Tuition;
using BizFlow360.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Infrastructure.Persistence.Repositories;

/// <summary>
/// Organization-isolated Tuition Phase 3 repository (Fee Plans, Invoices, Payments, Allocations).
/// </summary>
public sealed class TuitionPhase3Repository : ITuitionPhase3Repository
{
    private readonly ApplicationDbContext _db;

    public TuitionPhase3Repository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<(IReadOnlyList<TuitionFeePlan> Items, int TotalCount)> GetFeePlansAsync(
        Guid organizationId,
        bool includeInactive,
        Guid? courseId,
        Guid? batchId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.TuitionFeePlans
            .AsNoTracking()
            .Where(p => p.OrganizationId == organizationId);

        if (!includeInactive)
            query = query.Where(p => p.Status);
        if (courseId.HasValue)
            query = query.Where(p => p.CourseId == courseId.Value);
        if (batchId.HasValue)
            query = query.Where(p => p.BatchId == batchId.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(p => p.PlanName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(p => p.Course)
            .Include(p => p.Batch)
            .Include(p => p.FeeType)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<TuitionFeePlan?> GetFeePlanByIdAsync(Guid organizationId, Guid feePlanId, CancellationToken cancellationToken = default) =>
        await _db.TuitionFeePlans
            .Where(p => p.OrganizationId == organizationId && p.Id == feePlanId)
            .Include(p => p.Course)
            .Include(p => p.Batch)
            .Include(p => p.FeeType)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task AddFeePlanAsync(TuitionFeePlan feePlan, CancellationToken cancellationToken = default) =>
        await _db.TuitionFeePlans.AddAsync(feePlan, cancellationToken);

    public async Task<(IReadOnlyList<TuitionInvoice> Items, int TotalCount)> GetInvoicesAsync(
        Guid organizationId,
        Guid? studentId,
        TuitionInvoiceStatus? status,
        string? billingMonth,
        bool overdueOnly,
        DateOnly today,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.TuitionInvoices
            .AsNoTracking()
            .Where(i => i.OrganizationId == organizationId);

        if (studentId.HasValue)
            query = query.Where(i => i.StudentId == studentId.Value);
        if (status.HasValue)
            query = query.Where(i => i.InvoiceStatus == status.Value);
        if (!string.IsNullOrWhiteSpace(billingMonth))
            query = query.Where(i => i.BillingMonth == billingMonth.Trim());
        if (overdueOnly)
        {
            query = query.Where(i =>
                i.BalanceAmount > 0m &&
                i.DueDate < today &&
                (i.InvoiceStatus == TuitionInvoiceStatus.Issued || i.InvoiceStatus == TuitionInvoiceStatus.PartiallyPaid));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(i => i.IssueDate)
            .ThenByDescending(i => i.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(i => i.Student)
            .Include(i => i.Items)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<TuitionInvoice?> GetInvoiceByIdAsync(Guid organizationId, Guid invoiceId, CancellationToken cancellationToken = default) =>
        await _db.TuitionInvoices
            .Where(i => i.OrganizationId == organizationId && i.Id == invoiceId)
            .Include(i => i.Student)
            .Include(i => i.Items)
            .Include(i => i.Allocations)
                .ThenInclude(a => a.Payment)
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<TuitionInvoice>> GetOpenInvoicesByStudentAsync(Guid organizationId, Guid studentId, CancellationToken cancellationToken = default) =>
        await _db.TuitionInvoices
            .Where(i =>
                i.OrganizationId == organizationId &&
                i.StudentId == studentId &&
                i.BalanceAmount > 0m &&
                (i.InvoiceStatus == TuitionInvoiceStatus.Issued || i.InvoiceStatus == TuitionInvoiceStatus.PartiallyPaid))
            .OrderBy(i => i.DueDate)
            .ToListAsync(cancellationToken);

    public async Task<bool> ConsolidatedInvoiceExistsAsync(Guid organizationId, Guid studentId, string billingMonth, CancellationToken cancellationToken = default) =>
        await _db.TuitionInvoices
            .AsNoTracking()
            .AnyAsync(i =>
                i.OrganizationId == organizationId &&
                i.StudentId == studentId &&
                i.BillingMonth == billingMonth &&
                i.InvoiceStatus != TuitionInvoiceStatus.Cancelled &&
                i.InvoiceStatus != TuitionInvoiceStatus.Void,
                cancellationToken);

    public async Task AddInvoiceAsync(TuitionInvoice invoice, CancellationToken cancellationToken = default) =>
        await _db.TuitionInvoices.AddAsync(invoice, cancellationToken);

    public async Task<IReadOnlyList<TuitionEnrollment>> GetActiveEnrollmentsWithDetailsForStudentAsync(
        Guid organizationId,
        Guid studentId,
        CancellationToken cancellationToken = default) =>
        await _db.TuitionEnrollments
            .AsNoTracking()
            .Where(e => e.OrganizationId == organizationId && e.StudentId == studentId && e.EnrollmentStatus == TuitionEnrollmentStatus.Active)
            .Include(e => e.Course)
            .Include(e => e.Batch)
            .ToListAsync(cancellationToken);

    public async Task<(IReadOnlyList<TuitionPayment> Items, int TotalCount)> GetPaymentsAsync(
        Guid organizationId,
        Guid? studentId,
        TuitionPaymentStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.TuitionPayments
            .AsNoTracking()
            .Where(p => p.OrganizationId == organizationId);

        if (studentId.HasValue)
            query = query.Where(p => p.StudentId == studentId.Value);
        if (status.HasValue)
            query = query.Where(p => p.PaymentStatus == status.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(p => p.PaymentDateUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(p => p.Student)
            .Include(p => p.PaymentMethod)
            .Include(p => p.Allocations)
                .ThenInclude(a => a.Invoice)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<TuitionPayment?> GetPaymentByIdAsync(Guid organizationId, Guid paymentId, CancellationToken cancellationToken = default) =>
        await _db.TuitionPayments
            .Where(p => p.OrganizationId == organizationId && p.Id == paymentId)
            .Include(p => p.Student)
            .Include(p => p.PaymentMethod)
            .Include(p => p.Allocations)
                .ThenInclude(a => a.Invoice)
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken);

    public async Task AddPaymentAsync(TuitionPayment payment, CancellationToken cancellationToken = default) =>
        await _db.TuitionPayments.AddAsync(payment, cancellationToken);

    public async Task<IReadOnlyList<TuitionInvoice>> GetAllOutstandingInvoicesAsync(Guid organizationId, CancellationToken cancellationToken = default) =>
        await _db.TuitionInvoices
            .AsNoTracking()
            .Where(i =>
                i.OrganizationId == organizationId &&
                i.BalanceAmount > 0m &&
                (i.InvoiceStatus == TuitionInvoiceStatus.Issued || i.InvoiceStatus == TuitionInvoiceStatus.PartiallyPaid))
            .Include(i => i.Student)
            .OrderBy(i => i.DueDate)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TuitionPayment>> GetPostedPaymentsInRangeAsync(Guid organizationId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
        await _db.TuitionPayments
            .AsNoTracking()
            .Where(p =>
                p.OrganizationId == organizationId &&
                p.PaymentStatus == TuitionPaymentStatus.Posted &&
                p.PaymentDateUtc >= fromUtc &&
                p.PaymentDateUtc <= toUtc)
            .Include(p => p.PaymentMethod)
            .ToListAsync(cancellationToken);
}
