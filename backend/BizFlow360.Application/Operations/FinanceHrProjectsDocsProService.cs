using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities.Accounting;
using BizFlow360.Domain.Entities.Hr;
using BizFlow360.Domain.Entities.Projects;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Operations;

public sealed record CreateExpenseClaimRequest(string EmployeeName, string Category, decimal Amount, DateOnly ExpenseDate, string? Notes);
public sealed record ExpenseClaimDto(Guid Id, string ClaimNumber, string EmployeeName, string Category, decimal Amount, DateOnly ExpenseDate, string Status, string? Notes);
public sealed record StatementLineDto(string AccountCode, string AccountName, string AccountType, decimal Balance);
public sealed record ProfitAndLossDto(decimal TotalIncome, decimal TotalExpense, decimal NetProfit, IReadOnlyList<StatementLineDto> Lines);
public sealed record BalanceSheetDto(decimal TotalAssets, decimal TotalLiabilities, decimal TotalEquity, IReadOnlyList<StatementLineDto> Lines);
public sealed record ArApAgingDto(decimal AccountsReceivable, decimal AccountsPayable, decimal NetPosition);

public sealed record RecordHrAttendanceRequest(Guid EmployeeId, DateOnly WorkDate, string ShiftName, string Status, decimal OvertimeHours);
public sealed record HrAttendanceLogDto(Guid Id, Guid EmployeeId, DateOnly WorkDate, string ShiftName, string Status, decimal OvertimeHours);
public sealed record CreateHrLoanRequest(Guid EmployeeId, decimal PrincipalAmount, decimal MonthlyDeduction);
public sealed record HrEmployeeLoanDto(Guid Id, Guid EmployeeId, string LoanNumber, decimal PrincipalAmount, decimal BalanceRemaining, decimal MonthlyDeduction, string Status);
public sealed record PayslipDetailDto(Guid Id, Guid EmployeeId, decimal BasicPay, decimal Allowances, decimal Deductions, decimal NetPay);

public sealed record CreateMilestoneRequest(Guid ProjectId, string Title, DateOnly DueDate);
public sealed record ProjectMilestoneDto(Guid Id, Guid ProjectId, string Title, DateOnly DueDate, string Status);
public sealed record LogTimesheetRequest(Guid ProjectId, Guid? TaskId, string EmployeeName, DateOnly WorkDate, decimal Hours, bool Billable, string? Notes);
public sealed record ProjectTimesheetDto(Guid Id, Guid ProjectId, Guid? TaskId, string EmployeeName, DateOnly WorkDate, decimal Hours, bool Billable, string? Notes);
public sealed record ProjectBudgetSummaryDto(Guid ProjectId, string ProjectName, decimal Budget, decimal TotalHours, decimal BillableHours, int MilestoneCount, int AchievedMilestones);

public sealed record CreateDocumentFolderRequest(string Name, Guid? ParentFolderId);
public sealed record DocumentFolderDto(Guid Id, string Name, Guid? ParentFolderId);
public sealed record UpsertDocumentMetadataRequest(Guid DocumentId, Guid? FolderId, string? TagsCsv, DateOnly? ExpiryDate, string? AccessScope);
public sealed record DocumentMetadataDto(Guid Id, Guid DocumentId, Guid? FolderId, string TagsCsv, int VersionNumber, DateOnly? ExpiryDate, string AccessScope);
public sealed record ExpiringDocumentDto(Guid DocumentId, string Title, string FileName, DateOnly ExpiryDate, string AccessScope);
public sealed record GlobalSearchHitDto(string Module, string Title, string Subtitle, string LinkPath);

public interface IFinanceHrProjectsDocsProService
{
    Task<IReadOnlyList<ExpenseClaimDto>> GetExpenseClaimsAsync(CancellationToken ct = default);
    Task<ExpenseClaimDto> CreateExpenseClaimAsync(CreateExpenseClaimRequest req, CancellationToken ct = default);
    Task<ExpenseClaimDto> UpdateExpenseClaimStatusAsync(Guid id, string status, CancellationToken ct = default);
    Task<ProfitAndLossDto> GetProfitAndLossAsync(CancellationToken ct = default);
    Task<BalanceSheetDto> GetBalanceSheetAsync(CancellationToken ct = default);
    Task<ArApAgingDto> GetArApAgingAsync(CancellationToken ct = default);

    Task<IReadOnlyList<HrAttendanceLogDto>> GetAttendanceLogsAsync(DateOnly? date, CancellationToken ct = default);
    Task<HrAttendanceLogDto> RecordAttendanceAsync(RecordHrAttendanceRequest req, CancellationToken ct = default);
    Task<IReadOnlyList<HrEmployeeLoanDto>> GetLoansAsync(CancellationToken ct = default);
    Task<HrEmployeeLoanDto> CreateLoanAsync(CreateHrLoanRequest req, CancellationToken ct = default);
    Task<HrEmployeeLoanDto> RecordLoanRepaymentAsync(Guid id, decimal amount, CancellationToken ct = default);
    Task<IReadOnlyList<PayslipDetailDto>> GetPayslipsByRunAsync(Guid payrollRunId, CancellationToken ct = default);

    Task<IReadOnlyList<ProjectMilestoneDto>> GetMilestonesAsync(Guid projectId, CancellationToken ct = default);
    Task<ProjectMilestoneDto> CreateMilestoneAsync(CreateMilestoneRequest req, CancellationToken ct = default);
    Task<ProjectMilestoneDto> AchieveMilestoneAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<ProjectTimesheetDto>> GetTimesheetsAsync(Guid projectId, CancellationToken ct = default);
    Task<ProjectTimesheetDto> LogTimesheetAsync(LogTimesheetRequest req, CancellationToken ct = default);
    Task<ProjectBudgetSummaryDto> GetProjectBudgetSummaryAsync(Guid projectId, CancellationToken ct = default);

    Task<IReadOnlyList<DocumentFolderDto>> GetFoldersAsync(CancellationToken ct = default);
    Task<DocumentFolderDto> CreateFolderAsync(CreateDocumentFolderRequest req, CancellationToken ct = default);
    Task<DocumentMetadataDto> UpsertDocumentMetadataAsync(UpsertDocumentMetadataRequest req, CancellationToken ct = default);
    Task<IReadOnlyList<ExpiringDocumentDto>> GetExpiringDocumentsAsync(int withinDays = 30, CancellationToken ct = default);

    Task<IReadOnlyList<GlobalSearchHitDto>> GlobalSearchAsync(string term, CancellationToken ct = default);
}

public sealed class FinanceHrProjectsDocsProService : IFinanceHrProjectsDocsProService
{
    private readonly IFinanceHrProjectsDocsProRepository _repo;
    private readonly ICurrentOrganizationService _org;
    private readonly IUnitOfWork _uow;

    public FinanceHrProjectsDocsProService(IFinanceHrProjectsDocsProRepository repo, ICurrentOrganizationService org, IUnitOfWork uow)
    {
        _repo = repo;
        _org = org;
        _uow = uow;
    }

    public async Task<IReadOnlyList<ExpenseClaimDto>> GetExpenseClaimsAsync(CancellationToken ct = default) =>
        (await _repo.GetExpenseClaimsAsync(_org.GetCurrentOrganizationId(), ct))
            .Select(e => new ExpenseClaimDto(e.Id, e.ClaimNumber, e.EmployeeName, e.Category, e.Amount, e.ExpenseDate, e.Status, e.Notes)).ToList();

    public async Task<ExpenseClaimDto> CreateExpenseClaimAsync(CreateExpenseClaimRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var num = $"EXP-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
        var c = ExpenseClaim.Create(orgId, num, req.EmployeeName, req.Category, req.Amount, req.ExpenseDate, req.Notes);
        await _repo.AddExpenseClaimAsync(c, ct);
        await _uow.SaveChangesAsync(ct);
        return new ExpenseClaimDto(c.Id, c.ClaimNumber, c.EmployeeName, c.Category, c.Amount, c.ExpenseDate, c.Status, c.Notes);
    }

    public async Task<ExpenseClaimDto> UpdateExpenseClaimStatusAsync(Guid id, string status, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var c = await _repo.GetExpenseClaimByIdAsync(orgId, id, ct) ?? throw new NotFoundException(nameof(ExpenseClaim), id);
        c.SetStatus(status);
        await _uow.SaveChangesAsync(ct);
        return new ExpenseClaimDto(c.Id, c.ClaimNumber, c.EmployeeName, c.Category, c.Amount, c.ExpenseDate, c.Status, c.Notes);
    }

    public async Task<ProfitAndLossDto> GetProfitAndLossAsync(CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var accounts = await _repo.GetLedgerAccountsAsync(orgId, ct);
        var journals = await _repo.GetPostedJournalsWithLinesAsync(orgId, ct);
        var lines = journals.SelectMany(j => j.Lines).ToList();

        var stmt = new List<StatementLineDto>();
        foreach (var acc in accounts.Where(a => a.AccountType is AccountType.Income or AccountType.Expense))
        {
            var dr = lines.Where(l => l.AccountId == acc.Id).Sum(l => l.DebitAmount);
            var cr = lines.Where(l => l.AccountId == acc.Id).Sum(l => l.CreditAmount);
            var bal = acc.AccountType == AccountType.Income ? cr - dr : dr - cr;
            stmt.Add(new StatementLineDto(acc.Code, acc.Name, acc.AccountType.ToString(), decimal.Round(bal, 2)));
        }

        var income = stmt.Where(s => s.AccountType == nameof(AccountType.Income)).Sum(s => s.Balance);
        var expense = stmt.Where(s => s.AccountType == nameof(AccountType.Expense)).Sum(s => s.Balance);
        return new ProfitAndLossDto(decimal.Round(income, 2), decimal.Round(expense, 2), decimal.Round(income - expense, 2), stmt);
    }

    public async Task<BalanceSheetDto> GetBalanceSheetAsync(CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var accounts = await _repo.GetLedgerAccountsAsync(orgId, ct);
        var journals = await _repo.GetPostedJournalsWithLinesAsync(orgId, ct);
        var lines = journals.SelectMany(j => j.Lines).ToList();

        var stmt = new List<StatementLineDto>();
        foreach (var acc in accounts.Where(a => a.AccountType is AccountType.Asset or AccountType.Liability or AccountType.Equity))
        {
            var dr = lines.Where(l => l.AccountId == acc.Id).Sum(l => l.DebitAmount);
            var cr = lines.Where(l => l.AccountId == acc.Id).Sum(l => l.CreditAmount);
            var bal = acc.AccountType == AccountType.Asset ? dr - cr : cr - dr;
            stmt.Add(new StatementLineDto(acc.Code, acc.Name, acc.AccountType.ToString(), decimal.Round(bal, 2)));
        }

        var assets = stmt.Where(s => s.AccountType == nameof(AccountType.Asset)).Sum(s => s.Balance);
        var liab = stmt.Where(s => s.AccountType == nameof(AccountType.Liability)).Sum(s => s.Balance);
        var eq = stmt.Where(s => s.AccountType == nameof(AccountType.Equity)).Sum(s => s.Balance);
        return new BalanceSheetDto(decimal.Round(assets, 2), decimal.Round(liab, 2), decimal.Round(eq, 2), stmt);
    }

    public async Task<ArApAgingDto> GetArApAgingAsync(CancellationToken ct = default)
    {
        var (ar, ap) = await _repo.GetArApTotalsAsync(_org.GetCurrentOrganizationId(), ct);
        return new ArApAgingDto(decimal.Round(ar, 2), decimal.Round(ap, 2), decimal.Round(ar - ap, 2));
    }

    public async Task<IReadOnlyList<HrAttendanceLogDto>> GetAttendanceLogsAsync(DateOnly? date, CancellationToken ct = default) =>
        (await _repo.GetAttendanceLogsAsync(_org.GetCurrentOrganizationId(), date, ct))
            .Select(a => new HrAttendanceLogDto(a.Id, a.EmployeeId, a.WorkDate, a.ShiftName, a.Status, a.OvertimeHours)).ToList();

    public async Task<HrAttendanceLogDto> RecordAttendanceAsync(RecordHrAttendanceRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var log = HrAttendanceLog.Create(orgId, req.EmployeeId, req.WorkDate, req.ShiftName, req.Status, req.OvertimeHours);
        await _repo.AddAttendanceLogAsync(log, ct);
        await _uow.SaveChangesAsync(ct);
        return new HrAttendanceLogDto(log.Id, log.EmployeeId, log.WorkDate, log.ShiftName, log.Status, log.OvertimeHours);
    }

    public async Task<IReadOnlyList<HrEmployeeLoanDto>> GetLoansAsync(CancellationToken ct = default) =>
        (await _repo.GetLoansAsync(_org.GetCurrentOrganizationId(), ct))
            .Select(l => new HrEmployeeLoanDto(l.Id, l.EmployeeId, l.LoanNumber, l.PrincipalAmount, l.BalanceRemaining, l.MonthlyDeduction, l.Status)).ToList();

    public async Task<HrEmployeeLoanDto> CreateLoanAsync(CreateHrLoanRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var num = $"LN-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
        var loan = HrEmployeeLoan.Create(orgId, req.EmployeeId, num, req.PrincipalAmount, req.MonthlyDeduction);
        await _repo.AddLoanAsync(loan, ct);
        await _uow.SaveChangesAsync(ct);
        return new HrEmployeeLoanDto(loan.Id, loan.EmployeeId, loan.LoanNumber, loan.PrincipalAmount, loan.BalanceRemaining, loan.MonthlyDeduction, loan.Status);
    }

    public async Task<HrEmployeeLoanDto> RecordLoanRepaymentAsync(Guid id, decimal amount, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var loan = await _repo.GetLoanByIdAsync(orgId, id, ct) ?? throw new NotFoundException(nameof(HrEmployeeLoan), id);
        loan.RecordRepayment(amount);
        await _uow.SaveChangesAsync(ct);
        return new HrEmployeeLoanDto(loan.Id, loan.EmployeeId, loan.LoanNumber, loan.PrincipalAmount, loan.BalanceRemaining, loan.MonthlyDeduction, loan.Status);
    }

    public async Task<IReadOnlyList<PayslipDetailDto>> GetPayslipsByRunAsync(Guid payrollRunId, CancellationToken ct = default)
    {
        var list = await _repo.GetPayslipsByRunAsync(_org.GetCurrentOrganizationId(), payrollRunId, ct);
        return list.Select(p => new PayslipDetailDto(p.Id, p.EmployeeId, p.BasicSalary, p.Allowances, p.Deductions, p.NetPay)).ToList();
    }

    public async Task<IReadOnlyList<ProjectMilestoneDto>> GetMilestonesAsync(Guid projectId, CancellationToken ct = default) =>
        (await _repo.GetMilestonesAsync(_org.GetCurrentOrganizationId(), projectId, ct))
            .Select(m => new ProjectMilestoneDto(m.Id, m.ProjectId, m.Title, m.DueDate, m.Status)).ToList();

    public async Task<ProjectMilestoneDto> CreateMilestoneAsync(CreateMilestoneRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        _ = await _repo.GetProjectByIdAsync(orgId, req.ProjectId, ct) ?? throw new NotFoundException(nameof(ProjectItem), req.ProjectId);
        var m = ProjectMilestone.Create(orgId, req.ProjectId, req.Title, req.DueDate);
        await _repo.AddMilestoneAsync(m, ct);
        await _uow.SaveChangesAsync(ct);
        return new ProjectMilestoneDto(m.Id, m.ProjectId, m.Title, m.DueDate, m.Status);
    }

    public async Task<ProjectMilestoneDto> AchieveMilestoneAsync(Guid id, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var m = await _repo.GetMilestoneByIdAsync(orgId, id, ct) ?? throw new NotFoundException(nameof(ProjectMilestone), id);
        m.MarkAchieved();
        await _uow.SaveChangesAsync(ct);
        return new ProjectMilestoneDto(m.Id, m.ProjectId, m.Title, m.DueDate, m.Status);
    }

    public async Task<IReadOnlyList<ProjectTimesheetDto>> GetTimesheetsAsync(Guid projectId, CancellationToken ct = default) =>
        (await _repo.GetTimesheetsAsync(_org.GetCurrentOrganizationId(), projectId, ct))
            .Select(t => new ProjectTimesheetDto(t.Id, t.ProjectId, t.TaskId, t.EmployeeName, t.WorkDate, t.Hours, t.Billable, t.Notes)).ToList();

    public async Task<ProjectTimesheetDto> LogTimesheetAsync(LogTimesheetRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        _ = await _repo.GetProjectByIdAsync(orgId, req.ProjectId, ct) ?? throw new NotFoundException(nameof(ProjectItem), req.ProjectId);
        var ts = ProjectTimesheet.Create(orgId, req.ProjectId, req.TaskId, req.EmployeeName, req.WorkDate, req.Hours, req.Billable, req.Notes);
        await _repo.AddTimesheetAsync(ts, ct);
        await _uow.SaveChangesAsync(ct);
        return new ProjectTimesheetDto(ts.Id, ts.ProjectId, ts.TaskId, ts.EmployeeName, ts.WorkDate, ts.Hours, ts.Billable, ts.Notes);
    }

    public async Task<ProjectBudgetSummaryDto> GetProjectBudgetSummaryAsync(Guid projectId, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var p = await _repo.GetProjectByIdAsync(orgId, projectId, ct) ?? throw new NotFoundException(nameof(ProjectItem), projectId);
        var ts = await _repo.GetTimesheetsAsync(orgId, projectId, ct);
        var ms = await _repo.GetMilestonesAsync(orgId, projectId, ct);
        return new ProjectBudgetSummaryDto(
            p.Id, p.Name, 0m,
            ts.Sum(x => x.Hours), ts.Where(x => x.Billable).Sum(x => x.Hours),
            ms.Count, ms.Count(m => m.Status == "Achieved"));
    }

    public async Task<IReadOnlyList<DocumentFolderDto>> GetFoldersAsync(CancellationToken ct = default) =>
        (await _repo.GetFoldersAsync(_org.GetCurrentOrganizationId(), ct))
            .Select(f => new DocumentFolderDto(f.Id, f.Name, f.ParentFolderId)).ToList();

    public async Task<DocumentFolderDto> CreateFolderAsync(CreateDocumentFolderRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var f = DocumentFolder.Create(orgId, req.Name, req.ParentFolderId);
        await _repo.AddFolderAsync(f, ct);
        await _uow.SaveChangesAsync(ct);
        return new DocumentFolderDto(f.Id, f.Name, f.ParentFolderId);
    }

    public async Task<DocumentMetadataDto> UpsertDocumentMetadataAsync(UpsertDocumentMetadataRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var existing = await _repo.GetDocumentMetadataByDocIdAsync(orgId, req.DocumentId, ct);
        if (existing is null)
        {
            existing = DocumentMetadata.Create(orgId, req.DocumentId, req.FolderId, req.TagsCsv, req.ExpiryDate, req.AccessScope);
            await _repo.AddDocumentMetadataAsync(existing, ct);
        }
        else
        {
            existing.BumpVersion(req.TagsCsv, req.ExpiryDate);
        }
        await _uow.SaveChangesAsync(ct);
        return new DocumentMetadataDto(existing.Id, existing.DocumentId, existing.FolderId, existing.TagsCsv, existing.VersionNumber, existing.ExpiryDate, existing.AccessScope);
    }

    public async Task<IReadOnlyList<ExpiringDocumentDto>> GetExpiringDocumentsAsync(int withinDays = 30, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var metas = await _repo.GetDocumentMetadatasAsync(orgId, ct);
        var docs = (await _repo.GetDocumentsAsync(orgId, ct)).ToDictionary(d => d.Id);
        var cutoff = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(Math.Max(1, withinDays)));

        return metas
            .Where(m => m.ExpiryDate.HasValue && m.ExpiryDate.Value <= cutoff && docs.ContainsKey(m.DocumentId))
            .Select(m =>
            {
                var d = docs[m.DocumentId];
                return new ExpiringDocumentDto(d.Id, d.Title, d.FileName, m.ExpiryDate!.Value, m.AccessScope);
            })
            .OrderBy(x => x.ExpiryDate)
            .ToList();
    }

    public async Task<IReadOnlyList<GlobalSearchHitDto>> GlobalSearchAsync(string term, CancellationToken ct = default)
    {
        var hits = await _repo.GlobalSearchAsync(_org.GetCurrentOrganizationId(), term, ct);
        return hits.Select(h => new GlobalSearchHitDto(h.Module, h.Title, h.Subtitle, h.LinkPath)).ToList();
    }
}