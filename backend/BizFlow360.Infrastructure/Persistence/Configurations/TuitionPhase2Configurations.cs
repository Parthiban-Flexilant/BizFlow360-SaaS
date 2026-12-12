using BizFlow360.Domain.Entities.Tuition;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BizFlow360.Infrastructure.Persistence.Configurations;

public sealed class TuitionBatchSessionConfiguration : IEntityTypeConfiguration<TuitionBatchSession>
{
    public void Configure(EntityTypeBuilder<TuitionBatchSession> builder)
    {
        builder.ToTable("TuitionBatchSessions");
        builder.HasKey(s => s.Id);
        builder.HasAlternateKey(s => new { s.OrganizationId, s.Id });

        builder.Property(s => s.OrganizationId).IsRequired();
        builder.Property(s => s.Topic).HasMaxLength(250);
        builder.Property(s => s.Notes).HasMaxLength(1000);
        builder.Property(s => s.SessionStatus).HasConversion<int>().IsRequired();
        builder.Property(s => s.RowVersion).IsRowVersion();

        builder.HasIndex(s => new { s.OrganizationId, s.BatchId, s.SessionDate })
            .HasDatabaseName("IX_TuitionBatchSessions_OrgId_Batch_Date");

        builder.HasOne(s => s.Batch)
            .WithMany()
            .HasForeignKey(s => new { s.OrganizationId, s.BatchId })
            .HasPrincipalKey(b => new { b.OrganizationId, b.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.Subject)
            .WithMany()
            .HasForeignKey(s => new { s.OrganizationId, s.SubjectId })
            .HasPrincipalKey(sub => new { sub.OrganizationId, sub.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.Teacher)
            .WithMany()
            .HasForeignKey(s => new { s.OrganizationId, s.TeacherId })
            .HasPrincipalKey(t => new { t.OrganizationId, t.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TuitionAttendanceConfiguration : IEntityTypeConfiguration<TuitionAttendance>
{
    public void Configure(EntityTypeBuilder<TuitionAttendance> builder)
    {
        builder.ToTable("TuitionAttendances");
        builder.HasKey(a => a.Id);
        builder.HasAlternateKey(a => new { a.OrganizationId, a.Id });

        builder.Property(a => a.OrganizationId).IsRequired();
        builder.Property(a => a.Remarks).HasMaxLength(500);
        builder.Property(a => a.RecordedByUserId).IsRequired().HasMaxLength(128);
        builder.Property(a => a.RecordedAtUtc).IsRequired();

        builder.HasIndex(a => new { a.OrganizationId, a.BatchSessionId, a.EnrollmentId })
            .IsUnique()
            .HasDatabaseName("IX_TuitionAttendances_OrgId_Session_Enrollment");

        builder.HasIndex(a => new { a.OrganizationId, a.StudentId, a.RecordedAtUtc })
            .HasDatabaseName("IX_TuitionAttendances_OrgId_Student_Date");

        builder.HasOne(a => a.BatchSession)
            .WithMany(s => s.Attendances)
            .HasForeignKey(a => new { a.OrganizationId, a.BatchSessionId })
            .HasPrincipalKey(s => new { s.OrganizationId, s.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Enrollment)
            .WithMany()
            .HasForeignKey(a => new { a.OrganizationId, a.EnrollmentId })
            .HasPrincipalKey(e => new { e.OrganizationId, e.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Student)
            .WithMany()
            .HasForeignKey(a => new { a.OrganizationId, a.StudentId })
            .HasPrincipalKey(st => new { st.OrganizationId, st.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.AttendanceStatus)
            .WithMany()
            .HasForeignKey(a => new { a.OrganizationId, a.AttendanceStatusId })
            .HasPrincipalKey(st => new { st.OrganizationId, st.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TuitionAttendanceAuditConfiguration : IEntityTypeConfiguration<TuitionAttendanceAudit>
{
    public void Configure(EntityTypeBuilder<TuitionAttendanceAudit> builder)
    {
        builder.ToTable("TuitionAttendanceAudits");
        builder.HasKey(h => h.Id);
        builder.Property(h => h.Id).ValueGeneratedNever();

        builder.Property(h => h.OrganizationId).IsRequired();
        builder.Property(h => h.Remarks).HasMaxLength(500);
        builder.Property(h => h.ChangedByUserId).IsRequired().HasMaxLength(128);
        builder.Property(h => h.ChangedAtUtc).IsRequired();

        builder.HasIndex(h => new { h.OrganizationId, h.AttendanceId })
            .HasDatabaseName("IX_TuitionAttendanceAudits_OrgId_AttendanceId");

        builder.HasOne(h => h.Attendance)
            .WithMany(a => a.AuditHistory)
            .HasForeignKey(h => new { h.OrganizationId, h.AttendanceId })
            .HasPrincipalKey(a => new { a.OrganizationId, a.Id })
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(h => h.PreviousStatus)
            .WithMany()
            .HasForeignKey(h => new { h.OrganizationId, h.PreviousStatusId })
            .HasPrincipalKey(s => new { s.OrganizationId, s.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(h => h.NewStatus)
            .WithMany()
            .HasForeignKey(h => new { h.OrganizationId, h.NewStatusId })
            .HasPrincipalKey(s => new { s.OrganizationId, s.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
