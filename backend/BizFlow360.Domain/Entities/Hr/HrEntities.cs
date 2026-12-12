using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Domain.Entities.Hr;

public sealed class Department : AuditableEntity, IOrganizationScoped
{
    private Department() { }
    public Guid OrganizationId { get; private set; }
    public string Name { get; private set; } = default!;
    public string Code { get; private set; } = default!;
    public bool Status { get; private set; } = true;

    public static Department Create(Guid orgId, string name, string code) =>
        new() { Id = Guid.NewGuid(), OrganizationId = orgId, Name = name.Trim(), Code = code.Trim().ToUpperInvariant(), Status = true };
}

public sealed class Designation : AuditableEntity, IOrganizationScoped
{
    private Designation() { }
    public Guid OrganizationId { get; private set; }
    public string Name { get; private set; } = default!;
    public string Code { get; private set; } = default!;
    public bool Status { get; private set; } = true;

    public static Designation Create(Guid orgId, string name, string code) =>
        new() { Id = Guid.NewGuid(), OrganizationId = orgId, Name = name.Trim(), Code = code.Trim().ToUpperInvariant(), Status = true };
}

public sealed class Employee : AuditableEntity, IOrganizationScoped
{
    private Employee() { }
    public Guid OrganizationId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public Guid? DesignationId { get; private set; }
    public string EmployeeCode { get; private set; } = default!;
    public string FullName { get; private set; } = default!;
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public DateOnly JoinDate { get; private set; }
    public decimal BaseSalary { get; private set; }
    public decimal Allowances { get; private set; }
    public decimal Deductions { get; private set; }
    public bool Status { get; private set; } = true;

    public static Employee Create(Guid orgId, Guid branchId, Guid? deptId, Guid? desigId, string code, string fullName, string? email, string? phone, DateOnly joinDate, decimal baseSalary, decimal allowances, decimal deductions)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        return new Employee
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            BranchId = branchId,
            DepartmentId = deptId,
            DesignationId = desigId,
            EmployeeCode = code.Trim().ToUpperInvariant(),
            FullName = fullName.Trim(),
            Email = email?.Trim().ToLowerInvariant(),
            Phone = phone?.Trim(),
            JoinDate = joinDate,
            BaseSalary = Math.Max(0, decimal.Round(baseSalary, 2)),
            Allowances = Math.Max(0, decimal.Round(allowances, 2)),
            Deductions = Math.Max(0, decimal.Round(deductions, 2)),
            Status = true
        };
    }

    public void SetStatus(bool active) { Status = active; SetUpdatedAt(); }
}

public sealed class LeaveRequest : AuditableEntity, IOrganizationScoped
{
    private LeaveRequest() { }
    public Guid OrganizationId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public string LeaveType { get; private set; } = default!;
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public int Days { get; private set; }
    public string? Reason { get; private set; }
    public LeaveRequestStatus Status { get; private set; }

    public static LeaveRequest Create(Guid orgId, Guid empId, string leaveType, DateOnly start, DateOnly end, string? reason)
    {
        if (end < start) throw new BusinessRuleException("InvalidLeaveDates", "Leave end date cannot precede start date.");
        return new LeaveRequest
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            EmployeeId = empId,
            LeaveType = leaveType.Trim(),
            StartDate = start,
            EndDate = end,
            Days = end.DayNumber - start.DayNumber + 1,
            Reason = reason?.Trim(),
            Status = LeaveRequestStatus.Pending
        };
    }

    public void Approve() { Status = LeaveRequestStatus.Approved; SetUpdatedAt(); }
    public void Reject() { Status = LeaveRequestStatus.Rejected; SetUpdatedAt(); }
}

public sealed class PayrollRun : AuditableEntity, IOrganizationScoped
{
    private readonly List<Payslip> _payslips = [];
    private PayrollRun() { }
    public Guid OrganizationId { get; private set; }
    public int Year { get; private set; }
    public int Month { get; private set; }
    public string RunNumber { get; private set; } = default!;
    public PayrollRunStatus Status { get; private set; }
    public decimal TotalGross { get; private set; }
    public decimal TotalDeductions { get; private set; }
    public decimal TotalNet { get; private set; }
    public IReadOnlyCollection<Payslip> Payslips => _payslips.AsReadOnly();

    public static PayrollRun Create(Guid orgId, int year, int month, string runNumber) =>
        new() { Id = Guid.NewGuid(), OrganizationId = orgId, Year = year, Month = month, RunNumber = runNumber.Trim().ToUpperInvariant(), Status = PayrollRunStatus.Draft };

    public void AddPayslip(Guid employeeId, decimal basic, decimal allowances, decimal deductions)
    {
        var slip = Payslip.Create(OrganizationId, Id, employeeId, basic, allowances, deductions);
        _payslips.Add(slip);
        TotalGross = decimal.Round(_payslips.Sum(p => p.BasicSalary + p.Allowances), 2);
        TotalDeductions = decimal.Round(_payslips.Sum(p => p.Deductions), 2);
        TotalNet = decimal.Round(_payslips.Sum(p => p.NetPay), 2);
        SetUpdatedAt();
    }

    public void Approve()
    {
        if (Status != PayrollRunStatus.Draft) throw new BusinessRuleException("InvalidPayrollStatus", "Only draft payroll runs can be approved.");
        if (_payslips.Count == 0) throw new BusinessRuleException("EmptyPayroll", "Payroll run has no payslips.");
        Status = PayrollRunStatus.Approved;
        SetUpdatedAt();
    }
}

public sealed class Payslip : AuditableEntity, IOrganizationScoped
{
    private Payslip() { }
    public Guid OrganizationId { get; private set; }
    public Guid PayrollRunId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public decimal BasicSalary { get; private set; }
    public decimal Allowances { get; private set; }
    public decimal Deductions { get; private set; }
    public decimal NetPay { get; private set; }

    public static Payslip Create(Guid orgId, Guid runId, Guid empId, decimal basic, decimal allowances, decimal deductions)
    {
        var net = Math.Max(0, decimal.Round(basic + allowances - deductions, 2));
        return new Payslip
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            PayrollRunId = runId,
            EmployeeId = empId,
            BasicSalary = decimal.Round(basic, 2),
            Allowances = decimal.Round(allowances, 2),
            Deductions = decimal.Round(deductions, 2),
            NetPay = net
        };
    }
}
