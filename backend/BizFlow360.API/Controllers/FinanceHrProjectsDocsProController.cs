using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Operations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

[ApiController]
[Authorize(Policy = "RequireOrganization")]
public sealed class FinanceHrProjectsDocsProController : ControllerBase
{
    private readonly IFinanceHrProjectsDocsProService _service;
    public FinanceHrProjectsDocsProController(IFinanceHrProjectsDocsProService service) => _service = service;

    [HttpGet("api/accounting/expenses")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ExpenseClaimDto>>>> GetExpenses(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<ExpenseClaimDto>>.Ok(await _service.GetExpenseClaimsAsync(ct)));

    [HttpPost("api/accounting/expenses")]
    public async Task<ActionResult<ApiResponse<ExpenseClaimDto>>> CreateExpense([FromBody] CreateExpenseClaimRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<ExpenseClaimDto>.Ok(await _service.CreateExpenseClaimAsync(req, ct), "Expense claim submitted."));

    [HttpPatch("api/accounting/expenses/{id:guid}/status")]
    public async Task<ActionResult<ApiResponse<ExpenseClaimDto>>> UpdateExpenseStatus(Guid id, [FromQuery] string status, CancellationToken ct = default)
        => Ok(ApiResponse<ExpenseClaimDto>.Ok(await _service.UpdateExpenseClaimStatusAsync(id, status, ct)));

    [HttpGet("api/accounting/statements/pnl")]
    public async Task<ActionResult<ApiResponse<ProfitAndLossDto>>> GetPnl(CancellationToken ct = default)
        => Ok(ApiResponse<ProfitAndLossDto>.Ok(await _service.GetProfitAndLossAsync(ct)));

    [HttpGet("api/accounting/statements/balance-sheet")]
    public async Task<ActionResult<ApiResponse<BalanceSheetDto>>> GetBalanceSheet(CancellationToken ct = default)
        => Ok(ApiResponse<BalanceSheetDto>.Ok(await _service.GetBalanceSheetAsync(ct)));

    [HttpGet("api/accounting/aging")]
    public async Task<ActionResult<ApiResponse<ArApAgingDto>>> GetAging(CancellationToken ct = default)
        => Ok(ApiResponse<ArApAgingDto>.Ok(await _service.GetArApAgingAsync(ct)));

    [HttpGet("api/hr/attendance")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<HrAttendanceLogDto>>>> GetAttendance([FromQuery] DateOnly? date, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<HrAttendanceLogDto>>.Ok(await _service.GetAttendanceLogsAsync(date, ct)));

    [HttpPost("api/hr/attendance")]
    public async Task<ActionResult<ApiResponse<HrAttendanceLogDto>>> RecordAttendance([FromBody] RecordHrAttendanceRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<HrAttendanceLogDto>.Ok(await _service.RecordAttendanceAsync(req, ct), "Attendance recorded."));

    [HttpGet("api/hr/loans")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<HrEmployeeLoanDto>>>> GetLoans(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<HrEmployeeLoanDto>>.Ok(await _service.GetLoansAsync(ct)));

    [HttpPost("api/hr/loans")]
    public async Task<ActionResult<ApiResponse<HrEmployeeLoanDto>>> CreateLoan([FromBody] CreateHrLoanRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<HrEmployeeLoanDto>.Ok(await _service.CreateLoanAsync(req, ct), "Loan created."));

    [HttpPost("api/hr/loans/{id:guid}/repay")]
    public async Task<ActionResult<ApiResponse<HrEmployeeLoanDto>>> RepayLoan(Guid id, [FromQuery] decimal amount, CancellationToken ct = default)
        => Ok(ApiResponse<HrEmployeeLoanDto>.Ok(await _service.RecordLoanRepaymentAsync(id, amount, ct), "Repayment recorded."));

    [HttpGet("api/hr/payroll/{id:guid}/payslips")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PayslipDetailDto>>>> GetPayslips(Guid id, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<PayslipDetailDto>>.Ok(await _service.GetPayslipsByRunAsync(id, ct)));

    [HttpGet("api/projects/{projectId:guid}/milestones")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ProjectMilestoneDto>>>> GetMilestones(Guid projectId, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<ProjectMilestoneDto>>.Ok(await _service.GetMilestonesAsync(projectId, ct)));

    [HttpPost("api/projects/milestones")]
    public async Task<ActionResult<ApiResponse<ProjectMilestoneDto>>> CreateMilestone([FromBody] CreateMilestoneRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<ProjectMilestoneDto>.Ok(await _service.CreateMilestoneAsync(req, ct), "Milestone created."));

    [HttpPost("api/projects/milestones/{id:guid}/achieve")]
    public async Task<ActionResult<ApiResponse<ProjectMilestoneDto>>> AchieveMilestone(Guid id, CancellationToken ct = default)
        => Ok(ApiResponse<ProjectMilestoneDto>.Ok(await _service.AchieveMilestoneAsync(id, ct), "Milestone achieved."));

    [HttpGet("api/projects/{projectId:guid}/timesheets")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ProjectTimesheetDto>>>> GetTimesheets(Guid projectId, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<ProjectTimesheetDto>>.Ok(await _service.GetTimesheetsAsync(projectId, ct)));

    [HttpPost("api/projects/timesheets")]
    public async Task<ActionResult<ApiResponse<ProjectTimesheetDto>>> LogTimesheet([FromBody] LogTimesheetRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<ProjectTimesheetDto>.Ok(await _service.LogTimesheetAsync(req, ct), "Timesheet logged."));

    [HttpGet("api/projects/{projectId:guid}/budget-summary")]
    public async Task<ActionResult<ApiResponse<ProjectBudgetSummaryDto>>> GetBudgetSummary(Guid projectId, CancellationToken ct = default)
        => Ok(ApiResponse<ProjectBudgetSummaryDto>.Ok(await _service.GetProjectBudgetSummaryAsync(projectId, ct)));

    [HttpGet("api/documents/folders")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<DocumentFolderDto>>>> GetFolders(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<DocumentFolderDto>>.Ok(await _service.GetFoldersAsync(ct)));

    [HttpPost("api/documents/folders")]
    public async Task<ActionResult<ApiResponse<DocumentFolderDto>>> CreateFolder([FromBody] CreateDocumentFolderRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<DocumentFolderDto>.Ok(await _service.CreateFolderAsync(req, ct), "Folder created."));

    [HttpPost("api/documents/metadata")]
    public async Task<ActionResult<ApiResponse<DocumentMetadataDto>>> UpsertMetadata([FromBody] UpsertDocumentMetadataRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<DocumentMetadataDto>.Ok(await _service.UpsertDocumentMetadataAsync(req, ct), "Document metadata saved."));

    [HttpGet("api/documents/expiring")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ExpiringDocumentDto>>>> GetExpiringDocuments([FromQuery] int withinDays = 30, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<ExpiringDocumentDto>>.Ok(await _service.GetExpiringDocumentsAsync(withinDays, ct)));

    [HttpGet("api/shared/search")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<GlobalSearchHitDto>>>> GlobalSearch([FromQuery] string q, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<GlobalSearchHitDto>>.Ok(await _service.GlobalSearchAsync(q, ct)));
}