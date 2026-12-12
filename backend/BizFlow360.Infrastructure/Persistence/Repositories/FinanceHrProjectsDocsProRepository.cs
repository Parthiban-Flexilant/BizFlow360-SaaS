using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities.Accounting;
using BizFlow360.Domain.Entities.Hr;
using BizFlow360.Domain.Entities.Projects;
using BizFlow360.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Infrastructure.Persistence.Repositories;

public sealed class FinanceHrProjectsDocsProRepository : IFinanceHrProjectsDocsProRepository
{
    private readonly ApplicationDbContext _db;
    public FinanceHrProjectsDocsProRepository(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<ExpenseClaim>> GetExpenseClaimsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.ExpenseClaims.AsNoTracking().Where(e => e.OrganizationId == orgId).OrderByDescending(e => e.ExpenseDate).ToListAsync(ct);

    public Task<ExpenseClaim?> GetExpenseClaimByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.ExpenseClaims.FirstOrDefaultAsync(e => e.OrganizationId == orgId && e.Id == id, ct);

    public async Task AddExpenseClaimAsync(ExpenseClaim claim, CancellationToken ct = default) =>
        await _db.ExpenseClaims.AddAsync(claim, ct);

    public async Task<IReadOnlyList<LedgerAccount>> GetLedgerAccountsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.LedgerAccounts.AsNoTracking().Where(a => a.OrganizationId == orgId).ToListAsync(ct);

    public async Task<IReadOnlyList<JournalEntry>> GetPostedJournalsWithLinesAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.JournalEntries.AsNoTracking().Include(j => j.Lines).AsSplitQuery()
            .Where(j => j.OrganizationId == orgId && j.Status == JournalEntryStatus.Posted)
            .ToListAsync(ct);

    public async Task<(decimal ArTotal, decimal ApTotal)> GetArApTotalsAsync(Guid orgId, CancellationToken ct = default)
    {
        var salesAr = await _db.SalesInvoices.AsNoTracking().Where(i => i.OrganizationId == orgId).SumAsync(i => i.GrandTotal - i.PaidAmount, ct);
        var tuitionAr = await _db.TuitionInvoices.AsNoTracking().Where(i => i.OrganizationId == orgId && i.InvoiceStatus != TuitionInvoiceStatus.Cancelled && i.InvoiceStatus != TuitionInvoiceStatus.Void).SumAsync(i => i.BalanceAmount, ct);
        var ap = await _db.PurchaseBills.AsNoTracking().Where(b => b.OrganizationId == orgId).SumAsync(b => b.TotalAmount - b.PaidAmount, ct);
        return (Math.Max(0, salesAr + tuitionAr), Math.Max(0, ap));
    }

    public async Task<IReadOnlyList<HrAttendanceLog>> GetAttendanceLogsAsync(Guid orgId, DateOnly? date, CancellationToken ct = default)
    {
        var q = _db.HrAttendanceLogs.AsNoTracking().Where(a => a.OrganizationId == orgId);
        if (date.HasValue) q = q.Where(a => a.WorkDate == date.Value);
        return await q.OrderByDescending(a => a.WorkDate).ToListAsync(ct);
    }

    public async Task AddAttendanceLogAsync(HrAttendanceLog log, CancellationToken ct = default) =>
        await _db.HrAttendanceLogs.AddAsync(log, ct);

    public async Task<IReadOnlyList<HrEmployeeLoan>> GetLoansAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.HrEmployeeLoans.AsNoTracking().Where(l => l.OrganizationId == orgId).OrderByDescending(l => l.CreatedAtUtc).ToListAsync(ct);

    public Task<HrEmployeeLoan?> GetLoanByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.HrEmployeeLoans.FirstOrDefaultAsync(l => l.OrganizationId == orgId && l.Id == id, ct);

    public async Task AddLoanAsync(HrEmployeeLoan loan, CancellationToken ct = default) =>
        await _db.HrEmployeeLoans.AddAsync(loan, ct);

    public async Task<IReadOnlyList<Payslip>> GetPayslipsByRunAsync(Guid orgId, Guid payrollRunId, CancellationToken ct = default) =>
        await _db.HrPayslips.AsNoTracking().Where(p => p.OrganizationId == orgId && p.PayrollRunId == payrollRunId).ToListAsync(ct);

    public async Task<IReadOnlyList<ProjectMilestone>> GetMilestonesAsync(Guid orgId, Guid projectId, CancellationToken ct = default) =>
        await _db.ProjectMilestones.AsNoTracking().Where(m => m.OrganizationId == orgId && m.ProjectId == projectId).OrderBy(m => m.DueDate).ToListAsync(ct);

    public Task<ProjectMilestone?> GetMilestoneByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.ProjectMilestones.FirstOrDefaultAsync(m => m.OrganizationId == orgId && m.Id == id, ct);

    public async Task AddMilestoneAsync(ProjectMilestone milestone, CancellationToken ct = default) =>
        await _db.ProjectMilestones.AddAsync(milestone, ct);

    public async Task<IReadOnlyList<ProjectTimesheet>> GetTimesheetsAsync(Guid orgId, Guid projectId, CancellationToken ct = default) =>
        await _db.ProjectTimesheets.AsNoTracking().Where(t => t.OrganizationId == orgId && t.ProjectId == projectId).OrderByDescending(t => t.WorkDate).ToListAsync(ct);

    public async Task AddTimesheetAsync(ProjectTimesheet ts, CancellationToken ct = default) =>
        await _db.ProjectTimesheets.AddAsync(ts, ct);

    public Task<ProjectItem?> GetProjectByIdAsync(Guid orgId, Guid projectId, CancellationToken ct = default) =>
        _db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.OrganizationId == orgId && p.Id == projectId, ct);

    public async Task<IReadOnlyList<DocumentFolder>> GetFoldersAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.DocumentFolders.AsNoTracking().Where(f => f.OrganizationId == orgId).OrderBy(f => f.Name).ToListAsync(ct);

    public async Task AddFolderAsync(DocumentFolder folder, CancellationToken ct = default) =>
        await _db.DocumentFolders.AddAsync(folder, ct);

    public async Task<IReadOnlyList<DocumentMetadata>> GetDocumentMetadatasAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.DocumentMetadatas.AsNoTracking().Where(m => m.OrganizationId == orgId).ToListAsync(ct);

    public Task<DocumentMetadata?> GetDocumentMetadataByDocIdAsync(Guid orgId, Guid documentId, CancellationToken ct = default) =>
        _db.DocumentMetadatas.FirstOrDefaultAsync(m => m.OrganizationId == orgId && m.DocumentId == documentId, ct);

    public async Task AddDocumentMetadataAsync(DocumentMetadata meta, CancellationToken ct = default) =>
        await _db.DocumentMetadatas.AddAsync(meta, ct);

    public async Task<IReadOnlyList<DocumentRecord>> GetDocumentsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.DocumentRecords.AsNoTracking().Where(d => d.OrganizationId == orgId && d.Status).ToListAsync(ct);

    public async Task<IReadOnlyList<(string Module, string Title, string Subtitle, string LinkPath)>> GlobalSearchAsync(Guid orgId, string term, CancellationToken ct = default)
    {
        var results = new List<(string, string, string, string)>();
        if (string.IsNullOrWhiteSpace(term)) return results;
        var t = term.Trim();

        var garageCust = await _db.GarageCustomers.AsNoTracking().Where(c => c.OrganizationId == orgId && (c.Name.Contains(t) || c.Phone.Contains(t))).Take(5).ToListAsync(ct);
        results.AddRange(garageCust.Select(c => ("Garage", c.Name, c.Phone, "/customers")));

        var students = await _db.TuitionStudents.AsNoTracking().Where(s => s.OrganizationId == orgId && s.Status && (s.StudentName.Contains(t) || s.AdmissionNumber.Contains(t))).Take(5).ToListAsync(ct);
        results.AddRange(students.Select(s => ("Tuition", s.StudentName, s.AdmissionNumber, $"/tuition/students/{s.Id}")));

        var products = await _db.InventoryProducts.AsNoTracking().Where(p => p.OrganizationId == orgId && p.Status && (p.Name.Contains(t) || p.Sku.Contains(t))).Take(5).ToListAsync(ct);
        results.AddRange(products.Select(p => ("Inventory", p.Name, p.Sku, "/inventory")));

        var leads = await _db.CrmLeads.AsNoTracking().Where(l => l.OrganizationId == orgId && l.Name.Contains(t)).Take(5).ToListAsync(ct);
        results.AddRange(leads.Select(l => ("CRM", l.Name, l.Stage.ToString(), "/crm")));

        var projects = await _db.Projects.AsNoTracking().Where(p => p.OrganizationId == orgId && p.Name.Contains(t)).Take(5).ToListAsync(ct);
        results.AddRange(projects.Select(p => ("Projects", p.Name, p.Code, "/projects")));

        var docs = await _db.DocumentRecords.AsNoTracking().Where(d => d.OrganizationId == orgId && d.Status && d.Title.Contains(t)).Take(5).ToListAsync(ct);
        results.AddRange(docs.Select(d => ("Documents", d.Title, d.FileName, "/documents")));

        return results;
    }
}