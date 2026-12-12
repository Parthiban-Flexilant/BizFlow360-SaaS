using BizFlow360.Domain.Entities.Accounting;
using BizFlow360.Domain.Entities.Hr;

namespace BizFlow360.Application.Common.Interfaces;

public interface IAccountingHrRepository
{
    Task<IReadOnlyList<LedgerAccount>> GetAccountsAsync(Guid orgId, CancellationToken ct = default);
    Task<LedgerAccount?> GetAccountByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task<LedgerAccount?> GetAccountByCodeAsync(Guid orgId, string code, CancellationToken ct = default);
    Task AddAccountsAsync(IEnumerable<LedgerAccount> accounts, CancellationToken ct = default);
    Task<IReadOnlyList<FinancialPeriod>> GetPeriodsAsync(Guid orgId, CancellationToken ct = default);
    Task<FinancialPeriod?> GetPeriodByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task<bool> IsDateInClosedPeriodAsync(Guid orgId, DateOnly date, CancellationToken ct = default);
    Task AddPeriodAsync(FinancialPeriod period, CancellationToken ct = default);
    Task<IReadOnlyList<JournalEntry>> GetJournalEntriesAsync(Guid orgId, CancellationToken ct = default);
    Task<JournalEntry?> GetJournalEntryByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddJournalEntryAsync(JournalEntry entry, CancellationToken ct = default);
    Task<IReadOnlyList<BankAccount>> GetBankAccountsAsync(Guid orgId, CancellationToken ct = default);
    Task AddBankAccountAsync(BankAccount account, CancellationToken ct = default);
    Task<IReadOnlyList<BankTransaction>> GetBankTransactionsAsync(Guid orgId, Guid bankAccountId, CancellationToken ct = default);
    Task AddBankTransactionAsync(BankTransaction tx, CancellationToken ct = default);

    Task<IReadOnlyList<Department>> GetDepartmentsAsync(Guid orgId, CancellationToken ct = default);
    Task AddDepartmentAsync(Department dept, CancellationToken ct = default);
    Task<IReadOnlyList<Designation>> GetDesignationsAsync(Guid orgId, CancellationToken ct = default);
    Task AddDesignationAsync(Designation desig, CancellationToken ct = default);
    Task<IReadOnlyList<Employee>> GetEmployeesAsync(Guid orgId, CancellationToken ct = default);
    Task<Employee?> GetEmployeeByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddEmployeeAsync(Employee emp, CancellationToken ct = default);
    Task<IReadOnlyList<LeaveRequest>> GetLeavesAsync(Guid orgId, CancellationToken ct = default);
    Task<LeaveRequest?> GetLeaveByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddLeaveAsync(LeaveRequest leave, CancellationToken ct = default);
    Task<IReadOnlyList<PayrollRun>> GetPayrollRunsAsync(Guid orgId, CancellationToken ct = default);
    Task<PayrollRun?> GetPayrollRunByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddPayrollRunAsync(PayrollRun run, CancellationToken ct = default);
}
