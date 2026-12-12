using BizFlow360.Domain.Entities.Accounting;
using BizFlow360.Domain.Entities.Hr;
using BizFlow360.Domain.Entities.Projects;

namespace BizFlow360.Application.Common.Interfaces;

public interface IFinanceHrProjectsDocsProRepository
{
    Task<IReadOnlyList<ExpenseClaim>> GetExpenseClaimsAsync(Guid orgId, CancellationToken ct = default);
    Task<ExpenseClaim?> GetExpenseClaimByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddExpenseClaimAsync(ExpenseClaim claim, CancellationToken ct = default);

    Task<IReadOnlyList<LedgerAccount>> GetLedgerAccountsAsync(Guid orgId, CancellationToken ct = default);
    Task<IReadOnlyList<JournalEntry>> GetPostedJournalsWithLinesAsync(Guid orgId, CancellationToken ct = default);
    Task<(decimal ArTotal, decimal ApTotal)> GetArApTotalsAsync(Guid orgId, CancellationToken ct = default);

    Task<IReadOnlyList<HrAttendanceLog>> GetAttendanceLogsAsync(Guid orgId, DateOnly? date, CancellationToken ct = default);
    Task AddAttendanceLogAsync(HrAttendanceLog log, CancellationToken ct = default);
    Task<IReadOnlyList<HrEmployeeLoan>> GetLoansAsync(Guid orgId, CancellationToken ct = default);
    Task<HrEmployeeLoan?> GetLoanByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddLoanAsync(HrEmployeeLoan loan, CancellationToken ct = default);
    Task<IReadOnlyList<Payslip>> GetPayslipsByRunAsync(Guid orgId, Guid payrollRunId, CancellationToken ct = default);

    Task<IReadOnlyList<ProjectMilestone>> GetMilestonesAsync(Guid orgId, Guid projectId, CancellationToken ct = default);
    Task<ProjectMilestone?> GetMilestoneByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddMilestoneAsync(ProjectMilestone milestone, CancellationToken ct = default);
    Task<IReadOnlyList<ProjectTimesheet>> GetTimesheetsAsync(Guid orgId, Guid projectId, CancellationToken ct = default);
    Task AddTimesheetAsync(ProjectTimesheet ts, CancellationToken ct = default);
    Task<ProjectItem?> GetProjectByIdAsync(Guid orgId, Guid projectId, CancellationToken ct = default);

    Task<IReadOnlyList<DocumentFolder>> GetFoldersAsync(Guid orgId, CancellationToken ct = default);
    Task AddFolderAsync(DocumentFolder folder, CancellationToken ct = default);
    Task<IReadOnlyList<DocumentMetadata>> GetDocumentMetadatasAsync(Guid orgId, CancellationToken ct = default);
    Task<DocumentMetadata?> GetDocumentMetadataByDocIdAsync(Guid orgId, Guid documentId, CancellationToken ct = default);
    Task AddDocumentMetadataAsync(DocumentMetadata meta, CancellationToken ct = default);
    Task<IReadOnlyList<DocumentRecord>> GetDocumentsAsync(Guid orgId, CancellationToken ct = default);

    Task<IReadOnlyList<(string Module, string Title, string Subtitle, string LinkPath)>> GlobalSearchAsync(Guid orgId, string term, CancellationToken ct = default);
}