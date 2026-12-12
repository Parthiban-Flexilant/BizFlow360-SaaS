using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities.Accounting;
using BizFlow360.Domain.Entities.Hr;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Infrastructure.Persistence.Repositories;

public sealed class AccountingHrRepository : IAccountingHrRepository
{
    private readonly ApplicationDbContext _db;
    public AccountingHrRepository(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<LedgerAccount>> GetAccountsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.LedgerAccounts.AsNoTracking().Where(x => x.OrganizationId == orgId && x.Status).OrderBy(x => x.Code).ToListAsync(ct);

    public Task<LedgerAccount?> GetAccountByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.LedgerAccounts.FirstOrDefaultAsync(x => x.OrganizationId == orgId && x.Id == id, ct);

    public Task<LedgerAccount?> GetAccountByCodeAsync(Guid orgId, string code, CancellationToken ct = default)
    {
        var norm = code.Trim().ToUpperInvariant();
        return _db.LedgerAccounts.FirstOrDefaultAsync(x => x.OrganizationId == orgId && x.Code == norm, ct);
    }

    public async Task AddAccountsAsync(IEnumerable<LedgerAccount> accounts, CancellationToken ct = default) =>
        await _db.LedgerAccounts.AddRangeAsync(accounts, ct);

    public async Task<IReadOnlyList<FinancialPeriod>> GetPeriodsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.FinancialPeriods.AsNoTracking().Where(x => x.OrganizationId == orgId).OrderByDescending(x => x.StartDate).ToListAsync(ct);

    public Task<FinancialPeriod?> GetPeriodByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.FinancialPeriods.FirstOrDefaultAsync(x => x.OrganizationId == orgId && x.Id == id, ct);

    public Task<bool> IsDateInClosedPeriodAsync(Guid orgId, DateOnly date, CancellationToken ct = default) =>
        _db.FinancialPeriods.AnyAsync(p => p.OrganizationId == orgId && p.IsClosed && date >= p.StartDate && date <= p.EndDate, ct);

    public async Task AddPeriodAsync(FinancialPeriod period, CancellationToken ct = default) => await _db.FinancialPeriods.AddAsync(period, ct);

    public async Task<IReadOnlyList<JournalEntry>> GetJournalEntriesAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.JournalEntries.Include(x => x.Lines).AsSplitQuery().AsNoTracking().Where(x => x.OrganizationId == orgId).OrderByDescending(x => x.EntryDate).ToListAsync(ct);

    public Task<JournalEntry?> GetJournalEntryByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.JournalEntries.Include(x => x.Lines).FirstOrDefaultAsync(x => x.OrganizationId == orgId && x.Id == id, ct);

    public async Task AddJournalEntryAsync(JournalEntry entry, CancellationToken ct = default) => await _db.JournalEntries.AddAsync(entry, ct);

    public async Task<IReadOnlyList<BankAccount>> GetBankAccountsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.BankAccounts.AsNoTracking().Where(x => x.OrganizationId == orgId && x.Status).OrderBy(x => x.AccountName).ToListAsync(ct);

    public async Task AddBankAccountAsync(BankAccount account, CancellationToken ct = default) => await _db.BankAccounts.AddAsync(account, ct);

    public async Task<IReadOnlyList<BankTransaction>> GetBankTransactionsAsync(Guid orgId, Guid bankAccountId, CancellationToken ct = default) =>
        await _db.BankTransactions.AsNoTracking().Where(x => x.OrganizationId == orgId && x.BankAccountId == bankAccountId).OrderByDescending(x => x.TransactionDate).ToListAsync(ct);

    public async Task AddBankTransactionAsync(BankTransaction tx, CancellationToken ct = default) => await _db.BankTransactions.AddAsync(tx, ct);

    public async Task<IReadOnlyList<Department>> GetDepartmentsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.HrDepartments.AsNoTracking().Where(x => x.OrganizationId == orgId && x.Status).OrderBy(x => x.Name).ToListAsync(ct);

    public async Task AddDepartmentAsync(Department dept, CancellationToken ct = default) => await _db.HrDepartments.AddAsync(dept, ct);

    public async Task<IReadOnlyList<Designation>> GetDesignationsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.HrDesignations.AsNoTracking().Where(x => x.OrganizationId == orgId && x.Status).OrderBy(x => x.Name).ToListAsync(ct);

    public async Task AddDesignationAsync(Designation desig, CancellationToken ct = default) => await _db.HrDesignations.AddAsync(desig, ct);

    public async Task<IReadOnlyList<Employee>> GetEmployeesAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.HrEmployees.AsNoTracking().Where(x => x.OrganizationId == orgId && x.Status).OrderBy(x => x.FullName).ToListAsync(ct);

    public Task<Employee?> GetEmployeeByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.HrEmployees.FirstOrDefaultAsync(x => x.OrganizationId == orgId && x.Id == id, ct);

    public async Task AddEmployeeAsync(Employee emp, CancellationToken ct = default) => await _db.HrEmployees.AddAsync(emp, ct);

    public async Task<IReadOnlyList<LeaveRequest>> GetLeavesAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.HrLeaveRequests.AsNoTracking().Where(x => x.OrganizationId == orgId).OrderByDescending(x => x.StartDate).ToListAsync(ct);

    public Task<LeaveRequest?> GetLeaveByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.HrLeaveRequests.FirstOrDefaultAsync(x => x.OrganizationId == orgId && x.Id == id, ct);

    public async Task AddLeaveAsync(LeaveRequest leave, CancellationToken ct = default) => await _db.HrLeaveRequests.AddAsync(leave, ct);

    public async Task<IReadOnlyList<PayrollRun>> GetPayrollRunsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.HrPayrollRuns.Include(x => x.Payslips).AsSplitQuery().AsNoTracking().Where(x => x.OrganizationId == orgId).OrderByDescending(x => x.Year).ThenByDescending(x => x.Month).ToListAsync(ct);

    public Task<PayrollRun?> GetPayrollRunByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.HrPayrollRuns.Include(x => x.Payslips).FirstOrDefaultAsync(x => x.OrganizationId == orgId && x.Id == id, ct);

    public async Task AddPayrollRunAsync(PayrollRun run, CancellationToken ct = default) => await _db.HrPayrollRuns.AddAsync(run, ct);
}
