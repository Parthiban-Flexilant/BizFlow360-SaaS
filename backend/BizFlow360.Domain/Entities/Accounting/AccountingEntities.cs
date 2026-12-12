using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Domain.Entities.Accounting;

public sealed class LedgerAccount : AuditableEntity, IOrganizationScoped
{
    private LedgerAccount() { }
    public Guid OrganizationId { get; private set; }
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public AccountType AccountType { get; private set; }
    public decimal CurrentBalance { get; private set; }
    public bool IsSystemAccount { get; private set; }
    public bool Status { get; private set; } = true;

    public static LedgerAccount Create(Guid orgId, string code, string name, AccountType type, bool isSystem = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new LedgerAccount
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            Code = code.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            AccountType = type,
            CurrentBalance = 0,
            IsSystemAccount = isSystem,
            Status = true
        };
    }

    public void ApplyPosting(decimal debit, decimal credit)
    {
        // Normal balance: Asset/Expense increase with Debit; Liability/Equity/Income increase with Credit
        var delta = (AccountType == AccountType.Asset || AccountType == AccountType.Expense)
            ? (debit - credit)
            : (credit - debit);
        CurrentBalance = decimal.Round(CurrentBalance + delta, 2);
        SetUpdatedAt();
    }
}

public sealed class FinancialPeriod : AuditableEntity, IOrganizationScoped
{
    private FinancialPeriod() { }
    public Guid OrganizationId { get; private set; }
    public string Name { get; private set; } = default!;
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public bool IsClosed { get; private set; }

    public static FinancialPeriod Create(Guid orgId, string name, DateOnly startDate, DateOnly endDate)
    {
        if (endDate < startDate) throw new BusinessRuleException("InvalidPeriod", "Period end date cannot precede start date.");
        return new FinancialPeriod { Id = Guid.NewGuid(), OrganizationId = orgId, Name = name.Trim(), StartDate = startDate, EndDate = endDate, IsClosed = false };
    }

    public void Close() { IsClosed = true; SetUpdatedAt(); }
}

public sealed class JournalEntry : AuditableEntity, IOrganizationScoped
{
    private readonly List<JournalEntryLine> _lines = [];
    private JournalEntry() { }
    public Guid OrganizationId { get; private set; }
    public string EntryNumber { get; private set; } = default!;
    public DateOnly EntryDate { get; private set; }
    public string Description { get; private set; } = default!;
    public string? SourceModule { get; private set; }
    public string? SourceReferenceId { get; private set; }
    public JournalEntryStatus Status { get; private set; }
    public Guid? ReversedByEntryId { get; private set; }
    public IReadOnlyCollection<JournalEntryLine> Lines => _lines.AsReadOnly();

    public static JournalEntry Create(Guid orgId, string entryNumber, DateOnly entryDate, string description, string? sourceModule = null, string? sourceRefId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        return new JournalEntry
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            EntryNumber = entryNumber.Trim().ToUpperInvariant(),
            EntryDate = entryDate,
            Description = description.Trim(),
            SourceModule = sourceModule?.Trim(),
            SourceReferenceId = sourceRefId?.Trim(),
            Status = JournalEntryStatus.Draft
        };
    }

    public void AddLine(Guid accountId, decimal debit, decimal credit, string? memo = null)
    {
        if (Status != JournalEntryStatus.Draft)
            throw new BusinessRuleException("ImmutableJournal", "Posted or reversed journal entries cannot be edited.");
        if (debit < 0 || credit < 0 || (debit == 0 && credit == 0) || (debit > 0 && credit > 0))
            throw new BusinessRuleException("InvalidJournalLine", "Each line must have either a positive debit or positive credit.");
        _lines.Add(JournalEntryLine.Create(OrganizationId, Id, accountId, debit, credit, memo));
    }

    public void Post()
    {
        if (Status != JournalEntryStatus.Draft)
            throw new BusinessRuleException("AlreadyPosted", "Only draft journal entries can be posted.");
        if (_lines.Count < 2)
            throw new BusinessRuleException("InsufficientLines", "A journal entry requires at least two lines.");
        var totalDebit = decimal.Round(_lines.Sum(l => l.DebitAmount), 2);
        var totalCredit = decimal.Round(_lines.Sum(l => l.CreditAmount), 2);
        if (totalDebit <= 0 || totalDebit != totalCredit)
            throw new BusinessRuleException("UnbalancedJournal", $"Journal entry is unbalanced. Debit: {totalDebit}, Credit: {totalCredit}.");

        Status = JournalEntryStatus.Posted;
        SetUpdatedAt();
    }

    public void MarkReversed(Guid reversalEntryId)
    {
        if (Status != JournalEntryStatus.Posted)
            throw new BusinessRuleException("CannotReverse", "Only posted journal entries can be reversed.");
        Status = JournalEntryStatus.Reversed;
        ReversedByEntryId = reversalEntryId;
        SetUpdatedAt();
    }
}

public sealed class JournalEntryLine : AuditableEntity, IOrganizationScoped
{
    private JournalEntryLine() { }
    public Guid OrganizationId { get; private set; }
    public Guid JournalEntryId { get; private set; }
    public Guid AccountId { get; private set; }
    public decimal DebitAmount { get; private set; }
    public decimal CreditAmount { get; private set; }
    public string? Memo { get; private set; }

    public static JournalEntryLine Create(Guid orgId, Guid entryId, Guid accountId, decimal debit, decimal credit, string? memo) =>
        new()
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            JournalEntryId = entryId,
            AccountId = accountId,
            DebitAmount = decimal.Round(debit, 2),
            CreditAmount = decimal.Round(credit, 2),
            Memo = memo?.Trim()
        };
}

public sealed class BankAccount : AuditableEntity, IOrganizationScoped
{
    private BankAccount() { }
    public Guid OrganizationId { get; private set; }
    public string AccountName { get; private set; } = default!;
    public string BankName { get; private set; } = default!;
    public string AccountNumberMasked { get; private set; } = default!;
    public Guid LedgerAccountId { get; private set; }
    public decimal CurrentBalance { get; private set; }
    public bool Status { get; private set; } = true;

    public static BankAccount Create(Guid orgId, string accountName, string bankName, string maskedNo, Guid ledgerAccountId, decimal openingBalance) =>
        new()
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            AccountName = accountName.Trim(),
            BankName = bankName.Trim(),
            AccountNumberMasked = maskedNo.Trim(),
            LedgerAccountId = ledgerAccountId,
            CurrentBalance = decimal.Round(openingBalance, 2),
            Status = true
        };

    public void ApplyDelta(decimal delta) { CurrentBalance = decimal.Round(CurrentBalance + delta, 2); SetUpdatedAt(); }
}

public sealed class BankTransaction : AuditableEntity, IOrganizationScoped
{
    private BankTransaction() { }
    public Guid OrganizationId { get; private set; }
    public Guid BankAccountId { get; private set; }
    public DateOnly TransactionDate { get; private set; }
    public string Description { get; private set; } = default!;
    public decimal AmountDelta { get; private set; }
    public bool IsReconciled { get; private set; }
    public DateTime? ReconciledAtUtc { get; private set; }

    public static BankTransaction Create(Guid orgId, Guid bankAccountId, DateOnly date, string desc, decimal amountDelta) =>
        new()
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            BankAccountId = bankAccountId,
            TransactionDate = date,
            Description = desc.Trim(),
            AmountDelta = decimal.Round(amountDelta, 2),
            IsReconciled = false
        };

    public void Reconcile() { IsReconciled = true; ReconciledAtUtc = DateTime.UtcNow; SetUpdatedAt(); }
}
