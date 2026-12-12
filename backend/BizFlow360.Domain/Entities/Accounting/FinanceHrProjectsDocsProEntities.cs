using BizFlow360.Domain.Common;

namespace BizFlow360.Domain.Entities.Accounting;

public sealed class ExpenseClaim : AuditableEntity, IOrganizationScoped
{
    private ExpenseClaim() { }
    public Guid OrganizationId { get; private set; }
    public string ClaimNumber { get; private set; } = default!;
    public string EmployeeName { get; private set; } = default!;
    public string Category { get; private set; } = default!;
    public decimal Amount { get; private set; }
    public DateOnly ExpenseDate { get; private set; }
    public string Status { get; private set; } = "Pending"; // Pending, Approved, Rejected, Paid
    public string? Notes { get; private set; }

    public static ExpenseClaim Create(Guid orgId, string claimNumber, string employeeName, string category, decimal amount, DateOnly expenseDate, string? notes)
    {
        if (orgId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(orgId));
        ArgumentException.ThrowIfNullOrWhiteSpace(employeeName);
        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        if (amount <= 0) throw new BusinessRuleException("InvalidAmount", "Expense amount must be positive.");

        return new ExpenseClaim
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            ClaimNumber = claimNumber.Trim().ToUpperInvariant(),
            EmployeeName = employeeName.Trim(),
            Category = category.Trim(),
            Amount = decimal.Round(amount, 2),
            ExpenseDate = expenseDate,
            Status = "Pending",
            Notes = notes?.Trim()
        };
    }

    public void SetStatus(string status) { Status = status.Trim(); SetUpdatedAt(); }
}

public sealed class HrAttendanceLog : AuditableEntity, IOrganizationScoped
{
    private HrAttendanceLog() { }
    public Guid OrganizationId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public DateOnly WorkDate { get; private set; }
    public string ShiftName { get; private set; } = "General";
    public string Status { get; private set; } = "Present"; // Present, Absent, Late, HalfDay
    public decimal OvertimeHours { get; private set; }

    public static HrAttendanceLog Create(Guid orgId, Guid employeeId, DateOnly workDate, string shiftName, string status, decimal overtimeHours)
    {
        if (orgId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(orgId));
        if (employeeId == Guid.Empty) throw new ArgumentException("EmployeeId is required.", nameof(employeeId));
        return new HrAttendanceLog
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            EmployeeId = employeeId,
            WorkDate = workDate,
            ShiftName = string.IsNullOrWhiteSpace(shiftName) ? "General" : shiftName.Trim(),
            Status = string.IsNullOrWhiteSpace(status) ? "Present" : status.Trim(),
            OvertimeHours = Math.Max(0, decimal.Round(overtimeHours, 2))
        };
    }
}

public sealed class HrEmployeeLoan : AuditableEntity, IOrganizationScoped
{
    private HrEmployeeLoan() { }
    public Guid OrganizationId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public string LoanNumber { get; private set; } = default!;
    public decimal PrincipalAmount { get; private set; }
    public decimal BalanceRemaining { get; private set; }
    public decimal MonthlyDeduction { get; private set; }
    public string Status { get; private set; } = "Active"; // Active, Closed

    public static HrEmployeeLoan Create(Guid orgId, Guid employeeId, string loanNumber, decimal principalAmount, decimal monthlyDeduction)
    {
        if (orgId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(orgId));
        if (principalAmount <= 0) throw new BusinessRuleException("InvalidLoanAmount", "Principal amount must be positive.");
        var p = decimal.Round(principalAmount, 2);
        return new HrEmployeeLoan
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            EmployeeId = employeeId,
            LoanNumber = loanNumber.Trim().ToUpperInvariant(),
            PrincipalAmount = p,
            BalanceRemaining = p,
            MonthlyDeduction = Math.Max(0, decimal.Round(monthlyDeduction, 2)),
            Status = "Active"
        };
    }

    public void RecordRepayment(decimal amount)
    {
        if (amount <= 0) throw new BusinessRuleException("InvalidRepayment", "Repayment must be positive.");
        BalanceRemaining = Math.Max(0, decimal.Round(BalanceRemaining - amount, 2));
        if (BalanceRemaining == 0) Status = "Closed";
        SetUpdatedAt();
    }
}

public sealed class ProjectMilestone : AuditableEntity, IOrganizationScoped
{
    private ProjectMilestone() { }
    public Guid OrganizationId { get; private set; }
    public Guid ProjectId { get; private set; }
    public string Title { get; private set; } = default!;
    public DateOnly DueDate { get; private set; }
    public string Status { get; private set; } = "Pending"; // Pending, Achieved

    public static ProjectMilestone Create(Guid orgId, Guid projectId, string title, DateOnly dueDate)
    {
        if (orgId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(orgId));
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        return new ProjectMilestone
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            ProjectId = projectId,
            Title = title.Trim(),
            DueDate = dueDate,
            Status = "Pending"
        };
    }

    public void MarkAchieved() { Status = "Achieved"; SetUpdatedAt(); }
}

public sealed class ProjectTimesheet : AuditableEntity, IOrganizationScoped
{
    private ProjectTimesheet() { }
    public Guid OrganizationId { get; private set; }
    public Guid ProjectId { get; private set; }
    public Guid? TaskId { get; private set; }
    public string EmployeeName { get; private set; } = default!;
    public DateOnly WorkDate { get; private set; }
    public decimal Hours { get; private set; }
    public bool Billable { get; private set; } = true;
    public string? Notes { get; private set; }

    public static ProjectTimesheet Create(Guid orgId, Guid projectId, Guid? taskId, string employeeName, DateOnly workDate, decimal hours, bool billable, string? notes)
    {
        if (orgId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(orgId));
        ArgumentException.ThrowIfNullOrWhiteSpace(employeeName);
        if (hours <= 0 || hours > 24) throw new BusinessRuleException("InvalidHours", "Hours must be between 0 and 24.");
        return new ProjectTimesheet
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            ProjectId = projectId,
            TaskId = taskId,
            EmployeeName = employeeName.Trim(),
            WorkDate = workDate,
            Hours = decimal.Round(hours, 2),
            Billable = billable,
            Notes = notes?.Trim()
        };
    }
}

public sealed class DocumentFolder : AuditableEntity, IOrganizationScoped
{
    private DocumentFolder() { }
    public Guid OrganizationId { get; private set; }
    public string Name { get; private set; } = default!;
    public Guid? ParentFolderId { get; private set; }

    public static DocumentFolder Create(Guid orgId, string name, Guid? parentFolderId)
    {
        if (orgId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(orgId));
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new DocumentFolder
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            Name = name.Trim(),
            ParentFolderId = parentFolderId
        };
    }
}

public sealed class DocumentMetadata : AuditableEntity, IOrganizationScoped
{
    private DocumentMetadata() { }
    public Guid OrganizationId { get; private set; }
    public Guid DocumentId { get; private set; }
    public Guid? FolderId { get; private set; }
    public string TagsCsv { get; private set; } = string.Empty;
    public int VersionNumber { get; private set; } = 1;
    public DateOnly? ExpiryDate { get; private set; }
    public string AccessScope { get; private set; } = "Organization"; // Organization, ManagersOnly, Private

    public static DocumentMetadata Create(Guid orgId, Guid documentId, Guid? folderId, string? tagsCsv, DateOnly? expiryDate, string? accessScope)
    {
        if (orgId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(orgId));
        return new DocumentMetadata
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            DocumentId = documentId,
            FolderId = folderId,
            TagsCsv = tagsCsv?.Trim() ?? string.Empty,
            VersionNumber = 1,
            ExpiryDate = expiryDate,
            AccessScope = string.IsNullOrWhiteSpace(accessScope) ? "Organization" : accessScope.Trim()
        };
    }

    public void BumpVersion(string? tagsCsv, DateOnly? expiryDate)
    {
        VersionNumber++;
        if (tagsCsv is not null) TagsCsv = tagsCsv.Trim();
        if (expiryDate.HasValue) ExpiryDate = expiryDate;
        SetUpdatedAt();
    }
}