using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities.Accounting;
using BizFlow360.Domain.Entities.Hr;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Operations;

public sealed record LedgerAccountDto(Guid Id, string Code, string Name, string AccountType, decimal CurrentBalance, bool IsSystemAccount);
public sealed record CreateLedgerAccountRequest(string Code, string Name, AccountType AccountType);
public sealed record JournalLineInput(Guid AccountId, decimal DebitAmount, decimal CreditAmount, string? Memo);
public sealed record CreateJournalEntryRequest(DateOnly EntryDate, string Description, string? SourceModule, string? SourceReferenceId, IReadOnlyList<JournalLineInput> Lines);
public sealed record JournalEntryDto(Guid Id, string EntryNumber, DateOnly EntryDate, string Description, string Status, decimal TotalDebit, decimal TotalCredit);
public sealed record TrialBalanceRowDto(Guid AccountId, string Code, string Name, string AccountType, decimal DebitBalance, decimal CreditBalance);
public sealed record FinancialSummaryDto(decimal TotalAssets, decimal TotalLiabilities, decimal TotalEquity, decimal TotalIncome, decimal TotalExpense, decimal NetProfit);

public sealed record EmployeeDto(Guid Id, Guid BranchId, string EmployeeCode, string FullName, string? Email, string? Phone, DateOnly JoinDate, decimal BaseSalary, decimal Allowances, decimal Deductions, bool Status);
public sealed record CreateEmployeeRequest(Guid BranchId, Guid? DepartmentId, Guid? DesignationId, string EmployeeCode, string FullName, string? Email, string? Phone, DateOnly JoinDate, decimal BaseSalary, decimal Allowances, decimal Deductions);
public sealed record LeaveRequestDto(Guid Id, Guid EmployeeId, string LeaveType, DateOnly StartDate, DateOnly EndDate, int Days, string Status);
public sealed record CreateLeaveRequest(Guid EmployeeId, string LeaveType, DateOnly StartDate, DateOnly EndDate, string? Reason);
public sealed record PayrollRunDto(Guid Id, int Year, int Month, string RunNumber, string Status, decimal TotalGross, decimal TotalDeductions, decimal TotalNet, int PayslipCount);

public interface IAccountingHrService
{
    Task<IReadOnlyList<LedgerAccountDto>> GetAccountsAsync(CancellationToken ct = default);
    Task<LedgerAccountDto> CreateAccountAsync(CreateLedgerAccountRequest req, CancellationToken ct = default);
    Task<IReadOnlyList<JournalEntryDto>> GetJournalEntriesAsync(CancellationToken ct = default);
    Task<JournalEntryDto> PostJournalEntryAsync(CreateJournalEntryRequest req, CancellationToken ct = default);
    Task<JournalEntryDto> ReverseJournalEntryAsync(Guid entryId, CancellationToken ct = default);
    Task<IReadOnlyList<TrialBalanceRowDto>> GetTrialBalanceAsync(CancellationToken ct = default);
    Task<FinancialSummaryDto> GetFinancialSummaryAsync(CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeDto>> GetEmployeesAsync(CancellationToken ct = default);
    Task<EmployeeDto> CreateEmployeeAsync(CreateEmployeeRequest req, CancellationToken ct = default);
    Task<IReadOnlyList<LeaveRequestDto>> GetLeavesAsync(CancellationToken ct = default);
    Task<LeaveRequestDto> CreateLeaveAsync(CreateLeaveRequest req, CancellationToken ct = default);
    Task<LeaveRequestDto> DecideLeaveAsync(Guid leaveId, bool approve, CancellationToken ct = default);
    Task<IReadOnlyList<PayrollRunDto>> GetPayrollRunsAsync(CancellationToken ct = default);
    Task<PayrollRunDto> GeneratePayrollRunAsync(int year, int month, CancellationToken ct = default);
    Task<PayrollRunDto> ApprovePayrollRunAsync(Guid runId, CancellationToken ct = default);
}

public sealed class AccountingHrService : IAccountingHrService
{
    private readonly IAccountingHrRepository _repo;
    private readonly ICoreSaasRepository _coreRepo;
    private readonly ICurrentOrganizationService _org;
    private readonly IUnitOfWork _uow;

    public AccountingHrService(IAccountingHrRepository repo, ICoreSaasRepository coreRepo, ICurrentOrganizationService org, IUnitOfWork uow)
    {
        _repo = repo;
        _coreRepo = coreRepo;
        _org = org;
        _uow = uow;
    }

    private async Task<IReadOnlyList<LedgerAccount>> EnsureDefaultChartAsync(Guid orgId, CancellationToken ct)
    {
        var accounts = await _repo.GetAccountsAsync(orgId, ct);
        if (accounts.Count > 0) return accounts;

        var defaults = new[]
        {
            LedgerAccount.Create(orgId, "1000", "Cash on Hand", AccountType.Asset, true),
            LedgerAccount.Create(orgId, "1100", "Bank Account", AccountType.Asset, true),
            LedgerAccount.Create(orgId, "1200", "Accounts Receivable", AccountType.Asset, true),
            LedgerAccount.Create(orgId, "1300", "Inventory Asset", AccountType.Asset, true),
            LedgerAccount.Create(orgId, "2000", "Accounts Payable", AccountType.Liability, true),
            LedgerAccount.Create(orgId, "3000", "Owner Equity", AccountType.Equity, true),
            LedgerAccount.Create(orgId, "4000", "Sales Revenue", AccountType.Income, true),
            LedgerAccount.Create(orgId, "5000", "Cost of Goods Sold", AccountType.Expense, true),
            LedgerAccount.Create(orgId, "5100", "Payroll Expense", AccountType.Expense, true),
        };
        await _repo.AddAccountsAsync(defaults, ct);
        await _uow.SaveChangesAsync(ct);
        return defaults;
    }

    public async Task<IReadOnlyList<LedgerAccountDto>> GetAccountsAsync(CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var list = await EnsureDefaultChartAsync(orgId, ct);
        return list.Select(a => new LedgerAccountDto(a.Id, a.Code, a.Name, a.AccountType.ToString(), a.CurrentBalance, a.IsSystemAccount)).ToList();
    }

    public async Task<LedgerAccountDto> CreateAccountAsync(CreateLedgerAccountRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        if (await _repo.GetAccountByCodeAsync(orgId, req.Code, ct) is not null)
            throw new BusinessRuleException("DuplicateAccountCode", $"Account code '{req.Code}' already exists.");
        var acc = LedgerAccount.Create(orgId, req.Code, req.Name, req.AccountType);
        await _repo.AddAccountsAsync([acc], ct);
        await _uow.SaveChangesAsync(ct);
        return new(acc.Id, acc.Code, acc.Name, acc.AccountType.ToString(), acc.CurrentBalance, acc.IsSystemAccount);
    }

    public async Task<IReadOnlyList<JournalEntryDto>> GetJournalEntriesAsync(CancellationToken ct = default)
        => (await _repo.GetJournalEntriesAsync(_org.GetCurrentOrganizationId(), ct)).Select(MapJe).ToList();

    public async Task<JournalEntryDto> PostJournalEntryAsync(CreateJournalEntryRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        await EnsureDefaultChartAsync(orgId, ct);
        if (await _repo.IsDateInClosedPeriodAsync(orgId, req.EntryDate, ct))
            throw new BusinessRuleException("ClosedPeriod", "Cannot post journal entries into a closed financial period.");

        var entryNo = $"JE-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var je = JournalEntry.Create(orgId, entryNo, req.EntryDate, req.Description, req.SourceModule, req.SourceReferenceId);
        foreach (var line in req.Lines)
        {
            var acc = await _repo.GetAccountByIdAsync(orgId, line.AccountId, ct) ?? throw new NotFoundException(nameof(LedgerAccount), line.AccountId);
            je.AddLine(acc.Id, line.DebitAmount, line.CreditAmount, line.Memo);
        }

        je.Post();
        foreach (var line in je.Lines)
        {
            var acc = await _repo.GetAccountByIdAsync(orgId, line.AccountId, ct);
            acc?.ApplyPosting(line.DebitAmount, line.CreditAmount);
        }

        await _repo.AddJournalEntryAsync(je, ct);
        await _uow.SaveChangesAsync(ct);
        return MapJe(je);
    }

    public async Task<JournalEntryDto> ReverseJournalEntryAsync(Guid entryId, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var orig = await _repo.GetJournalEntryByIdAsync(orgId, entryId, ct) ?? throw new NotFoundException(nameof(JournalEntry), entryId);
        var revNo = $"REV-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var rev = JournalEntry.Create(orgId, revNo, DateOnly.FromDateTime(DateTime.UtcNow), $"Reversal of {orig.EntryNumber}", "Accounting", orig.Id.ToString());
        foreach (var line in orig.Lines)
        {
            rev.AddLine(line.AccountId, line.CreditAmount, line.DebitAmount, "Reversal");
        }
        rev.Post();
        orig.MarkReversed(rev.Id);

        foreach (var line in rev.Lines)
        {
            var acc = await _repo.GetAccountByIdAsync(orgId, line.AccountId, ct);
            acc?.ApplyPosting(line.DebitAmount, line.CreditAmount);
        }

        await _repo.AddJournalEntryAsync(rev, ct);
        await _uow.SaveChangesAsync(ct);
        return MapJe(rev);
    }

    public async Task<IReadOnlyList<TrialBalanceRowDto>> GetTrialBalanceAsync(CancellationToken ct = default)
    {
        var accounts = await EnsureDefaultChartAsync(_org.GetCurrentOrganizationId(), ct);
        return accounts.Select(a =>
        {
            var isDebitNormal = a.AccountType == AccountType.Asset || a.AccountType == AccountType.Expense;
            var debit = isDebitNormal && a.CurrentBalance >= 0 ? a.CurrentBalance : (!isDebitNormal && a.CurrentBalance < 0 ? Math.Abs(a.CurrentBalance) : 0m);
            var credit = !isDebitNormal && a.CurrentBalance >= 0 ? a.CurrentBalance : (isDebitNormal && a.CurrentBalance < 0 ? Math.Abs(a.CurrentBalance) : 0m);
            return new TrialBalanceRowDto(a.Id, a.Code, a.Name, a.AccountType.ToString(), debit, credit);
        }).ToList();
    }

    public async Task<FinancialSummaryDto> GetFinancialSummaryAsync(CancellationToken ct = default)
    {
        var accounts = await EnsureDefaultChartAsync(_org.GetCurrentOrganizationId(), ct);
        decimal assets = accounts.Where(a => a.AccountType == AccountType.Asset).Sum(a => a.CurrentBalance);
        decimal liabilities = accounts.Where(a => a.AccountType == AccountType.Liability).Sum(a => a.CurrentBalance);
        decimal equity = accounts.Where(a => a.AccountType == AccountType.Equity).Sum(a => a.CurrentBalance);
        decimal income = accounts.Where(a => a.AccountType == AccountType.Income).Sum(a => a.CurrentBalance);
        decimal expense = accounts.Where(a => a.AccountType == AccountType.Expense).Sum(a => a.CurrentBalance);
        return new(assets, liabilities, equity, income, expense, decimal.Round(income - expense, 2));
    }

    public async Task<IReadOnlyList<EmployeeDto>> GetEmployeesAsync(CancellationToken ct = default)
        => (await _repo.GetEmployeesAsync(_org.GetCurrentOrganizationId(), ct))
            .Select(e => new EmployeeDto(e.Id, e.BranchId, e.EmployeeCode, e.FullName, e.Email, e.Phone, e.JoinDate, e.BaseSalary, e.Allowances, e.Deductions, e.Status)).ToList();

    public async Task<EmployeeDto> CreateEmployeeAsync(CreateEmployeeRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        _ = await _coreRepo.GetBranchByIdAsync(orgId, req.BranchId, ct) ?? throw new NotFoundException("Branch", req.BranchId);
        var emp = Employee.Create(orgId, req.BranchId, req.DepartmentId, req.DesignationId, req.EmployeeCode, req.FullName, req.Email, req.Phone, req.JoinDate, req.BaseSalary, req.Allowances, req.Deductions);
        await _repo.AddEmployeeAsync(emp, ct);
        await _uow.SaveChangesAsync(ct);
        return new(emp.Id, emp.BranchId, emp.EmployeeCode, emp.FullName, emp.Email, emp.Phone, emp.JoinDate, emp.BaseSalary, emp.Allowances, emp.Deductions, emp.Status);
    }

    public async Task<IReadOnlyList<LeaveRequestDto>> GetLeavesAsync(CancellationToken ct = default)
        => (await _repo.GetLeavesAsync(_org.GetCurrentOrganizationId(), ct))
            .Select(l => new LeaveRequestDto(l.Id, l.EmployeeId, l.LeaveType, l.StartDate, l.EndDate, l.Days, l.Status.ToString())).ToList();

    public async Task<LeaveRequestDto> CreateLeaveAsync(CreateLeaveRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        _ = await _repo.GetEmployeeByIdAsync(orgId, req.EmployeeId, ct) ?? throw new NotFoundException(nameof(Employee), req.EmployeeId);
        var leave = LeaveRequest.Create(orgId, req.EmployeeId, req.LeaveType, req.StartDate, req.EndDate, req.Reason);
        await _repo.AddLeaveAsync(leave, ct);
        await _uow.SaveChangesAsync(ct);
        return new(leave.Id, leave.EmployeeId, leave.LeaveType, leave.StartDate, leave.EndDate, leave.Days, leave.Status.ToString());
    }

    public async Task<LeaveRequestDto> DecideLeaveAsync(Guid leaveId, bool approve, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var leave = await _repo.GetLeaveByIdAsync(orgId, leaveId, ct) ?? throw new NotFoundException(nameof(LeaveRequest), leaveId);
        if (approve) leave.Approve(); else leave.Reject();
        await _uow.SaveChangesAsync(ct);
        return new(leave.Id, leave.EmployeeId, leave.LeaveType, leave.StartDate, leave.EndDate, leave.Days, leave.Status.ToString());
    }

    public async Task<IReadOnlyList<PayrollRunDto>> GetPayrollRunsAsync(CancellationToken ct = default)
        => (await _repo.GetPayrollRunsAsync(_org.GetCurrentOrganizationId(), ct)).Select(MapPayroll).ToList();

    public async Task<PayrollRunDto> GeneratePayrollRunAsync(int year, int month, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var employees = await _repo.GetEmployeesAsync(orgId, ct);
        if (employees.Count == 0) throw new BusinessRuleException("NoActiveEmployees", "No active employees found for payroll generation.");

        var runNo = $"PAY-{year:D4}{month:D2}";
        var run = PayrollRun.Create(orgId, year, month, runNo);
        foreach (var emp in employees)
        {
            run.AddPayslip(emp.Id, emp.BaseSalary, emp.Allowances, emp.Deductions);
        }
        await _repo.AddPayrollRunAsync(run, ct);
        await _uow.SaveChangesAsync(ct);
        return MapPayroll(run);
    }

    public async Task<PayrollRunDto> ApprovePayrollRunAsync(Guid runId, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var run = await _repo.GetPayrollRunByIdAsync(orgId, runId, ct) ?? throw new NotFoundException(nameof(PayrollRun), runId);
        run.Approve();

        // Post balanced double-entry Payroll journal entry
        var accounts = await EnsureDefaultChartAsync(orgId, ct);
        var payrollExp = accounts.FirstOrDefault(a => a.Code == "5100");
        var bank = accounts.FirstOrDefault(a => a.Code == "1100");
        if (payrollExp is not null && bank is not null && run.TotalNet > 0)
        {
            var je = JournalEntry.Create(orgId, $"JE-{run.RunNumber}", DateOnly.FromDateTime(DateTime.UtcNow), $"Payroll {run.RunNumber}", "HR", run.Id.ToString());
            je.AddLine(payrollExp.Id, run.TotalNet, 0m, "Payroll expense");
            je.AddLine(bank.Id, 0m, run.TotalNet, "Payroll payout");
            je.Post();
            payrollExp.ApplyPosting(run.TotalNet, 0m);
            bank.ApplyPosting(0m, run.TotalNet);
            await _repo.AddJournalEntryAsync(je, ct);
        }

        await _uow.SaveChangesAsync(ct);
        return MapPayroll(run);
    }

    private static JournalEntryDto MapJe(JournalEntry j) =>
        new(j.Id, j.EntryNumber, j.EntryDate, j.Description, j.Status.ToString(), j.Lines.Sum(l => l.DebitAmount), j.Lines.Sum(l => l.CreditAmount));

    private static PayrollRunDto MapPayroll(PayrollRun r) =>
        new(r.Id, r.Year, r.Month, r.RunNumber, r.Status.ToString(), r.TotalGross, r.TotalDeductions, r.TotalNet, r.Payslips.Count);
}
