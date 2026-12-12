using BizFlow360.Domain.Entities.Accounting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BizFlow360.Infrastructure.Persistence.Configurations;

public sealed class ExpenseClaimConfiguration : IEntityTypeConfiguration<ExpenseClaim>
{
    public void Configure(EntityTypeBuilder<ExpenseClaim> builder)
    {
        builder.ToTable("ExpenseClaims");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ClaimNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.EmployeeName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.Category).IsRequired().HasMaxLength(80);
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(20);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.HasIndex(x => new { x.OrganizationId, x.ClaimNumber }).IsUnique();
    }
}

public sealed class HrAttendanceLogConfiguration : IEntityTypeConfiguration<HrAttendanceLog>
{
    public void Configure(EntityTypeBuilder<HrAttendanceLog> builder)
    {
        builder.ToTable("HrAttendanceLogs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ShiftName).IsRequired().HasMaxLength(60);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(20);
        builder.Property(x => x.OvertimeHours).HasPrecision(6, 2);
        builder.HasIndex(x => new { x.OrganizationId, x.EmployeeId, x.WorkDate }).IsUnique();
    }
}

public sealed class HrEmployeeLoanConfiguration : IEntityTypeConfiguration<HrEmployeeLoan>
{
    public void Configure(EntityTypeBuilder<HrEmployeeLoan> builder)
    {
        builder.ToTable("HrEmployeeLoans");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.LoanNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.PrincipalAmount).HasPrecision(18, 2);
        builder.Property(x => x.BalanceRemaining).HasPrecision(18, 2);
        builder.Property(x => x.MonthlyDeduction).HasPrecision(18, 2);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(20);
        builder.HasIndex(x => new { x.OrganizationId, x.LoanNumber }).IsUnique();
    }
}

public sealed class ProjectMilestoneConfiguration : IEntityTypeConfiguration<ProjectMilestone>
{
    public void Configure(EntityTypeBuilder<ProjectMilestone> builder)
    {
        builder.ToTable("ProjectMilestones");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(150);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(20);
        builder.HasIndex(x => new { x.OrganizationId, x.ProjectId });
    }
}

public sealed class ProjectTimesheetConfiguration : IEntityTypeConfiguration<ProjectTimesheet>
{
    public void Configure(EntityTypeBuilder<ProjectTimesheet> builder)
    {
        builder.ToTable("ProjectTimesheets");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.EmployeeName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.Hours).HasPrecision(6, 2);
        builder.Property(x => x.Notes).HasMaxLength(400);
        builder.HasIndex(x => new { x.OrganizationId, x.ProjectId, x.WorkDate });
    }
}

public sealed class DocumentFolderConfiguration : IEntityTypeConfiguration<DocumentFolder>
{
    public void Configure(EntityTypeBuilder<DocumentFolder> builder)
    {
        builder.ToTable("DocumentFolders");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(120);
        builder.HasIndex(x => new { x.OrganizationId, x.ParentFolderId });
    }
}

public sealed class DocumentMetadataConfiguration : IEntityTypeConfiguration<DocumentMetadata>
{
    public void Configure(EntityTypeBuilder<DocumentMetadata> builder)
    {
        builder.ToTable("DocumentMetadatas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TagsCsv).HasMaxLength(400);
        builder.Property(x => x.AccessScope).IsRequired().HasMaxLength(30);
        builder.HasIndex(x => new { x.OrganizationId, x.DocumentId }).IsUnique();
    }
}