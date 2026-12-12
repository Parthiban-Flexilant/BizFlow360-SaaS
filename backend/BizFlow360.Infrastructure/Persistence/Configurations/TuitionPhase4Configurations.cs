using BizFlow360.Domain.Entities.Tuition;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BizFlow360.Infrastructure.Persistence.Configurations;

public sealed class TuitionExamConfiguration : IEntityTypeConfiguration<TuitionExam>
{
    public void Configure(EntityTypeBuilder<TuitionExam> builder)
    {
        builder.ToTable("TuitionExams");
        builder.HasKey(e => e.Id);
        builder.HasAlternateKey(e => new { e.OrganizationId, e.Id });

        builder.Property(e => e.OrganizationId).IsRequired();
        builder.Property(e => e.ExamName).IsRequired().HasMaxLength(150);
        builder.Property(e => e.Status).IsRequired().HasDefaultValue(true);
        builder.Property(e => e.RowVersion).IsRowVersion();

        builder.HasIndex(e => new { e.OrganizationId, e.BatchId, e.ExamDate })
            .HasDatabaseName("IX_TuitionExams_OrgId_Batch_Date");

        builder.HasOne(e => e.ExamType)
            .WithMany()
            .HasForeignKey(e => new { e.OrganizationId, e.ExamTypeId })
            .HasPrincipalKey(t => new { t.OrganizationId, t.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Course)
            .WithMany()
            .HasForeignKey(e => new { e.OrganizationId, e.CourseId })
            .HasPrincipalKey(c => new { c.OrganizationId, c.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Batch)
            .WithMany()
            .HasForeignKey(e => new { e.OrganizationId, e.BatchId })
            .HasPrincipalKey(b => new { b.OrganizationId, b.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Subject)
            .WithMany()
            .HasForeignKey(e => new { e.OrganizationId, e.SubjectId })
            .HasPrincipalKey(s => new { s.OrganizationId, s.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TuitionExamResultConfiguration : IEntityTypeConfiguration<TuitionExamResult>
{
    public void Configure(EntityTypeBuilder<TuitionExamResult> builder)
    {
        builder.ToTable("TuitionExamResults");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.OrganizationId).IsRequired();
        builder.Property(r => r.Remarks).HasMaxLength(500);

        builder.HasIndex(r => new { r.OrganizationId, r.ExamId, r.StudentId })
            .IsUnique()
            .HasDatabaseName("IX_TuitionExamResults_OrgId_Exam_Student");

        builder.HasOne(r => r.Exam)
            .WithMany(e => e.Results)
            .HasForeignKey(r => new { r.OrganizationId, r.ExamId })
            .HasPrincipalKey(e => new { e.OrganizationId, e.Id })
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.Student)
            .WithMany()
            .HasForeignKey(r => new { r.OrganizationId, r.StudentId })
            .HasPrincipalKey(s => new { s.OrganizationId, s.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.GradeScale)
            .WithMany()
            .HasForeignKey(r => new { r.OrganizationId, r.GradeId })
            .HasPrincipalKey(g => new { g.OrganizationId, g.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
