using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Operations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

[ApiController]
[Route("api/accounting")]
[Authorize(Policy = "RequireOrganization")]
public sealed class AccountingController : ControllerBase
{
    private readonly IAccountingHrService _service;
    public AccountingController(IAccountingHrService service) => _service = service;

    [HttpGet("accounts")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<LedgerAccountDto>>>> GetAccounts(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<LedgerAccountDto>>.Ok(await _service.GetAccountsAsync(ct)));

    [HttpPost("accounts")]
    public async Task<ActionResult<ApiResponse<LedgerAccountDto>>> CreateAccount([FromBody] CreateLedgerAccountRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<LedgerAccountDto>.Ok(await _service.CreateAccountAsync(req, ct)));

    [HttpGet("journals")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<JournalEntryDto>>>> GetJournals(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<JournalEntryDto>>.Ok(await _service.GetJournalEntriesAsync(ct)));

    [HttpPost("journals")]
    public async Task<ActionResult<ApiResponse<JournalEntryDto>>> PostJournal([FromBody] CreateJournalEntryRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<JournalEntryDto>.Ok(await _service.PostJournalEntryAsync(req, ct), "Journal entry posted."));

    [HttpPost("journals/{id:guid}/reverse")]
    public async Task<ActionResult<ApiResponse<JournalEntryDto>>> ReverseJournal(Guid id, CancellationToken ct = default)
        => Ok(ApiResponse<JournalEntryDto>.Ok(await _service.ReverseJournalEntryAsync(id, ct), "Journal entry reversed."));

    [HttpGet("trial-balance")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TrialBalanceRowDto>>>> GetTrialBalance(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<TrialBalanceRowDto>>.Ok(await _service.GetTrialBalanceAsync(ct)));

    [HttpGet("summary")]
    public async Task<ActionResult<ApiResponse<FinancialSummaryDto>>> GetSummary(CancellationToken ct = default)
        => Ok(ApiResponse<FinancialSummaryDto>.Ok(await _service.GetFinancialSummaryAsync(ct)));
}
