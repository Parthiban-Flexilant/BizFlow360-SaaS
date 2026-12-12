using BizFlow360.Domain.Entities.Tuition;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BizFlow360.Infrastructure.Persistence.Configurations;

internal static class TuitionConfigHelpers
{
    public static void ConfigureMasterBase<TEntity>(
        EntityTypeBuilder<TEntity> builder,
        string tableName,
        string indexPrefix) where TEntity : TuitionMasterEntity
    {
        builder.ToTable(tableName);
        builder.HasKey(e => e.Id);
        builder.HasAlternateKey(e => new { e.OrganizationId, e.Id });

        builder.Property(e => e.OrganizationId).IsRequired();
        builder.Property(e => e.Name).IsRequired().HasMaxLength(120);
        builder.Property(e => e.Code).HasMaxLength(40);
        builder.Property(e => e.DisplayOrder).IsRequired().HasDefaultValue(0);
        builder.Property(e => e.Status).IsRequired().HasDefaultValue(true);

        builder.HasIndex(e => new { e.OrganizationId, e.Name })
            .IsUnique()
            .HasDatabaseName($"IX_{indexPrefix}_OrgId_Name");

        builder.HasIndex(e => new { e.OrganizationId, e.Status })
            .HasDatabaseName($"IX_{indexPrefix}_OrgId_Status");
    }
}

public sealed class TuitionCourseCategoryConfiguration : IEntityTypeConfiguration<TuitionCourseCategory>
{
    public void Configure(EntityTypeBuilder<TuitionCourseCategory> builder) =>
        TuitionConfigHelpers.ConfigureMasterBase(builder, "TuitionCourseCategories", "TuitionCourseCategories");
}

public sealed class TuitionCourseLevelConfiguration : IEntityTypeConfiguration<TuitionCourseLevel>
{
    public void Configure(EntityTypeBuilder<TuitionCourseLevel> builder) =>
        TuitionConfigHelpers.ConfigureMasterBase(builder, "TuitionCourseLevels", "TuitionCourseLevels");
}

public sealed class TuitionClassGradeConfiguration : IEntityTypeConfiguration<TuitionClassGrade>
{
    public void Configure(EntityTypeBuilder<TuitionClassGrade> builder) =>
        TuitionConfigHelpers.ConfigureMasterBase(builder, "TuitionClassGrades", "TuitionClassGrades");
}

public sealed class TuitionAcademicYearConfiguration : IEntityTypeConfiguration<TuitionAcademicYear>
{
    public void Configure(EntityTypeBuilder<TuitionAcademicYear> builder)
    {
        TuitionConfigHelpers.ConfigureMasterBase(builder, "TuitionAcademicYears", "TuitionAcademicYears");
        builder.Property(e => e.StartDate).IsRequired();
        builder.Property(e => e.EndDate).IsRequired();
        builder.Property(e => e.IsCurrent).IsRequired().HasDefaultValue(false);
    }
}

public sealed class TuitionBatchTypeConfiguration : IEntityTypeConfiguration<TuitionBatchType>
{
    public void Configure(EntityTypeBuilder<TuitionBatchType> builder) =>
        TuitionConfigHelpers.ConfigureMasterBase(builder, "TuitionBatchTypes", "TuitionBatchTypes");
}

public sealed class TuitionFeeTypeConfiguration : IEntityTypeConfiguration<TuitionFeeType>
{
    public void Configure(EntityTypeBuilder<TuitionFeeType> builder) =>
        TuitionConfigHelpers.ConfigureMasterBase(builder, "TuitionFeeTypes", "TuitionFeeTypes");
}

public sealed class TuitionPaymentMethodConfiguration : IEntityTypeConfiguration<TuitionPaymentMethod>
{
    public void Configure(EntityTypeBuilder<TuitionPaymentMethod> builder) =>
        TuitionConfigHelpers.ConfigureMasterBase(builder, "TuitionPaymentMethods", "TuitionPaymentMethods");
}

public sealed class TuitionExamTypeConfiguration : IEntityTypeConfiguration<TuitionExamType>
{
    public void Configure(EntityTypeBuilder<TuitionExamType> builder) =>
        TuitionConfigHelpers.ConfigureMasterBase(builder, "TuitionExamTypes", "TuitionExamTypes");
}

public sealed class TuitionGradeScaleConfiguration : IEntityTypeConfiguration<TuitionGradeScale>
{
    public void Configure(EntityTypeBuilder<TuitionGradeScale> builder)
    {
        TuitionConfigHelpers.ConfigureMasterBase(builder, "TuitionGradeScales", "TuitionGradeScales");
        builder.Property(e => e.MinPercentage).IsRequired();
        builder.Property(e => e.MaxPercentage).IsRequired();
    }
}

public sealed class TuitionGuardianRelationshipConfiguration : IEntityTypeConfiguration<TuitionGuardianRelationship>
{
    public void Configure(EntityTypeBuilder<TuitionGuardianRelationship> builder) =>
        TuitionConfigHelpers.ConfigureMasterBase(builder, "TuitionGuardianRelationships", "TuitionGuardianRelationships");
}

public sealed class TuitionStudentTypeConfiguration : IEntityTypeConfiguration<TuitionStudentType>
{
    public void Configure(EntityTypeBuilder<TuitionStudentType> builder)
    {
        TuitionConfigHelpers.ConfigureMasterBase(builder, "TuitionStudentTypes", "TuitionStudentTypes");
        builder.Property(e => e.RequiresGuardian).IsRequired().HasDefaultValue(false);
    }
}

public sealed class TuitionAttendanceStatusConfiguration : IEntityTypeConfiguration<TuitionAttendanceStatus>
{
    public void Configure(EntityTypeBuilder<TuitionAttendanceStatus> builder)
    {
        TuitionConfigHelpers.ConfigureMasterBase(builder, "TuitionAttendanceStatuses", "TuitionAttendanceStatuses");
        builder.Property(e => e.CountsAsPresent).IsRequired().HasDefaultValue(true);
    }
}

public sealed class TuitionSubjectConfiguration : IEntityTypeConfiguration<TuitionSubject>
{
    public void Configure(EntityTypeBuilder<TuitionSubject> builder) =>
        TuitionConfigHelpers.ConfigureMasterBase(builder, "TuitionSubjects", "TuitionSubjects");
}

public sealed class TuitionStudentConfiguration : IEntityTypeConfiguration<TuitionStudent>
{
    public void Configure(EntityTypeBuilder<TuitionStudent> builder)
    {
        builder.ToTable("TuitionStudents");
        builder.HasKey(s => s.Id);
        builder.HasAlternateKey(s => new { s.OrganizationId, s.Id });

        builder.Property(s => s.OrganizationId).IsRequired();
        builder.Property(s => s.AdmissionNumber).IsRequired().HasMaxLength(40);
        builder.Property(s => s.StudentName).IsRequired().HasMaxLength(150);
        builder.Property(s => s.Gender).HasMaxLength(20);
        builder.Property(s => s.PhoneNumber).IsRequired().HasMaxLength(30);
        builder.Property(s => s.Email).HasMaxLength(256);
        builder.Property(s => s.Address).HasMaxLength(350);
        builder.Property(s => s.SchoolOrCollegeName).HasMaxLength(200);
        builder.Property(s => s.Status).IsRequired().HasDefaultValue(true);
        builder.Property(s => s.RowVersion).IsRowVersion();

        builder.HasIndex(s => new { s.OrganizationId, s.AdmissionNumber })
            .IsUnique()
            .HasDatabaseName("IX_TuitionStudents_OrgId_AdmissionNumber");
        builder.HasIndex(s => new { s.OrganizationId, s.StudentName })
            .HasDatabaseName("IX_TuitionStudents_OrgId_Name");
        builder.HasIndex(s => new { s.OrganizationId, s.PhoneNumber })
            .HasDatabaseName("IX_TuitionStudents_OrgId_Phone");
        builder.HasIndex(s => new { s.OrganizationId, s.Status })
            .HasDatabaseName("IX_TuitionStudents_OrgId_Status");

        builder.HasOne(s => s.StudentType)
            .WithMany()
            .HasForeignKey(s => new { s.OrganizationId, s.StudentTypeId })
            .HasPrincipalKey(t => new { t.OrganizationId, t.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.ClassGrade)
            .WithMany()
            .HasForeignKey(s => new { s.OrganizationId, s.ClassId })
            .HasPrincipalKey(c => new { c.OrganizationId, c.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TuitionGuardianConfiguration : IEntityTypeConfiguration<TuitionGuardian>
{
    public void Configure(EntityTypeBuilder<TuitionGuardian> builder)
    {
        builder.ToTable("TuitionGuardians");
        builder.HasKey(g => g.Id);
        builder.HasAlternateKey(g => new { g.OrganizationId, g.Id });

        builder.Property(g => g.OrganizationId).IsRequired();
        builder.Property(g => g.FullName).IsRequired().HasMaxLength(150);
        builder.Property(g => g.PhoneNumber).IsRequired().HasMaxLength(30);
        builder.Property(g => g.AlternatePhone).HasMaxLength(30);
        builder.Property(g => g.Email).HasMaxLength(256);
        builder.Property(g => g.Address).HasMaxLength(350);
        builder.Property(g => g.Occupation).HasMaxLength(120);
        builder.Property(g => g.Status).IsRequired().HasDefaultValue(true);

        builder.HasIndex(g => new { g.OrganizationId, g.FullName })
            .HasDatabaseName("IX_TuitionGuardians_OrgId_Name");
        builder.HasIndex(g => new { g.OrganizationId, g.PhoneNumber })
            .HasDatabaseName("IX_TuitionGuardians_OrgId_Phone");
    }
}

public sealed class TuitionStudentGuardianConfiguration : IEntityTypeConfiguration<TuitionStudentGuardian>
{
    public void Configure(EntityTypeBuilder<TuitionStudentGuardian> builder)
    {
        builder.ToTable("TuitionStudentGuardians");
        builder.HasKey(sg => sg.Id);

        builder.Property(sg => sg.OrganizationId).IsRequired();
        builder.Property(sg => sg.Status).IsRequired().HasDefaultValue(true);

        builder.HasIndex(sg => new { sg.OrganizationId, sg.StudentId, sg.GuardianId })
            .IsUnique()
            .HasDatabaseName("IX_TuitionStudentGuardians_OrgId_Student_Guardian");

        builder.HasOne(sg => sg.Student)
            .WithMany(s => s.StudentGuardians)
            .HasForeignKey(sg => new { sg.OrganizationId, sg.StudentId })
            .HasPrincipalKey(s => new { s.OrganizationId, s.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(sg => sg.Guardian)
            .WithMany(g => g.StudentGuardians)
            .HasForeignKey(sg => new { sg.OrganizationId, sg.GuardianId })
            .HasPrincipalKey(g => new { g.OrganizationId, g.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(sg => sg.Relationship)
            .WithMany()
            .HasForeignKey(sg => new { sg.OrganizationId, sg.RelationshipId })
            .HasPrincipalKey(r => new { r.OrganizationId, r.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TuitionCourseConfiguration : IEntityTypeConfiguration<TuitionCourse>
{
    public void Configure(EntityTypeBuilder<TuitionCourse> builder)
    {
        builder.ToTable("TuitionCourses");
        builder.HasKey(c => c.Id);
        builder.HasAlternateKey(c => new { c.OrganizationId, c.Id });

        builder.Property(c => c.OrganizationId).IsRequired();
        builder.Property(c => c.CourseCode).IsRequired().HasMaxLength(40);
        builder.Property(c => c.CourseName).IsRequired().HasMaxLength(150);
        builder.Property(c => c.Description).HasMaxLength(1000);
        builder.Property(c => c.Status).IsRequired().HasDefaultValue(true);
        builder.Property(c => c.RowVersion).IsRowVersion();

        builder.HasIndex(c => new { c.OrganizationId, c.CourseCode })
            .IsUnique()
            .HasDatabaseName("IX_TuitionCourses_OrgId_CourseCode");
        builder.HasIndex(c => new { c.OrganizationId, c.Status })
            .HasDatabaseName("IX_TuitionCourses_OrgId_Status");

        builder.HasOne(c => c.Category)
            .WithMany()
            .HasForeignKey(c => new { c.OrganizationId, c.CategoryId })
            .HasPrincipalKey(cat => new { cat.OrganizationId, cat.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Level)
            .WithMany()
            .HasForeignKey(c => new { c.OrganizationId, c.LevelId })
            .HasPrincipalKey(l => new { l.OrganizationId, l.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.ClassGrade)
            .WithMany()
            .HasForeignKey(c => new { c.OrganizationId, c.ClassId })
            .HasPrincipalKey(g => new { g.OrganizationId, g.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TuitionCourseSubjectConfiguration : IEntityTypeConfiguration<TuitionCourseSubject>
{
    public void Configure(EntityTypeBuilder<TuitionCourseSubject> builder)
    {
        builder.ToTable("TuitionCourseSubjects");
        builder.HasKey(cs => cs.Id);
        builder.Property(cs => cs.Id).ValueGeneratedNever();

        builder.Property(cs => cs.OrganizationId).IsRequired();

        builder.HasIndex(cs => new { cs.OrganizationId, cs.CourseId, cs.SubjectId })
            .IsUnique()
            .HasDatabaseName("IX_TuitionCourseSubjects_OrgId_Course_Subject");

        builder.HasOne(cs => cs.Course)
            .WithMany(c => c.CourseSubjects)
            .HasForeignKey(cs => new { cs.OrganizationId, cs.CourseId })
            .HasPrincipalKey(c => new { c.OrganizationId, c.Id })
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(cs => cs.Subject)
            .WithMany()
            .HasForeignKey(cs => new { cs.OrganizationId, cs.SubjectId })
            .HasPrincipalKey(s => new { s.OrganizationId, s.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TuitionTeacherConfiguration : IEntityTypeConfiguration<TuitionTeacher>
{
    public void Configure(EntityTypeBuilder<TuitionTeacher> builder)
    {
        builder.ToTable("TuitionTeachers");
        builder.HasKey(t => t.Id);
        builder.HasAlternateKey(t => new { t.OrganizationId, t.Id });

        builder.Property(t => t.OrganizationId).IsRequired();
        builder.Property(t => t.TeacherCode).IsRequired().HasMaxLength(40);
        builder.Property(t => t.FullName).IsRequired().HasMaxLength(150);
        builder.Property(t => t.PhoneNumber).IsRequired().HasMaxLength(30);
        builder.Property(t => t.Email).HasMaxLength(256);
        builder.Property(t => t.Qualification).HasMaxLength(200);
        builder.Property(t => t.Specialization).HasMaxLength(200);
        builder.Property(t => t.Status).IsRequired().HasDefaultValue(true);

        builder.HasIndex(t => new { t.OrganizationId, t.TeacherCode })
            .IsUnique()
            .HasDatabaseName("IX_TuitionTeachers_OrgId_TeacherCode");
        builder.HasIndex(t => new { t.OrganizationId, t.Status })
            .HasDatabaseName("IX_TuitionTeachers_OrgId_Status");
    }
}

public sealed class TuitionBatchConfiguration : IEntityTypeConfiguration<TuitionBatch>
{
    public void Configure(EntityTypeBuilder<TuitionBatch> builder)
    {
        builder.ToTable("TuitionBatches");
        builder.HasKey(b => b.Id);
        builder.HasAlternateKey(b => new { b.OrganizationId, b.Id });

        builder.Property(b => b.OrganizationId).IsRequired();
        builder.Property(b => b.BatchCode).IsRequired().HasMaxLength(40);
        builder.Property(b => b.BatchName).IsRequired().HasMaxLength(150);
        builder.Property(b => b.ScheduleSummary).HasMaxLength(300);
        builder.Property(b => b.Status).IsRequired().HasDefaultValue(true);
        builder.Property(b => b.RowVersion).IsRowVersion();

        builder.HasIndex(b => new { b.OrganizationId, b.BatchCode })
            .IsUnique()
            .HasDatabaseName("IX_TuitionBatches_OrgId_BatchCode");
        builder.HasIndex(b => new { b.OrganizationId, b.Status })
            .HasDatabaseName("IX_TuitionBatches_OrgId_Status");

        builder.HasOne(b => b.Course)
            .WithMany(c => c.Batches)
            .HasForeignKey(b => new { b.OrganizationId, b.CourseId })
            .HasPrincipalKey(c => new { c.OrganizationId, c.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.AcademicYear)
            .WithMany()
            .HasForeignKey(b => new { b.OrganizationId, b.AcademicYearId })
            .HasPrincipalKey(y => new { y.OrganizationId, y.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.BatchType)
            .WithMany()
            .HasForeignKey(b => new { b.OrganizationId, b.BatchTypeId })
            .HasPrincipalKey(bt => new { bt.OrganizationId, bt.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.PrimaryTeacher)
            .WithMany()
            .HasForeignKey(b => new { b.OrganizationId, b.PrimaryTeacherId })
            .HasPrincipalKey(t => new { t.OrganizationId, t.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.Branch)
            .WithMany()
            .HasForeignKey(b => b.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TuitionBatchSubjectConfiguration : IEntityTypeConfiguration<TuitionBatchSubject>
{
    public void Configure(EntityTypeBuilder<TuitionBatchSubject> builder)
    {
        builder.ToTable("TuitionBatchSubjects");
        builder.HasKey(bs => bs.Id);
        builder.Property(bs => bs.Id).ValueGeneratedNever();

        builder.Property(bs => bs.OrganizationId).IsRequired();

        builder.HasIndex(bs => new { bs.OrganizationId, bs.BatchId, bs.SubjectId })
            .IsUnique()
            .HasDatabaseName("IX_TuitionBatchSubjects_OrgId_Batch_Subject");

        builder.HasOne(bs => bs.Batch)
            .WithMany(b => b.BatchSubjects)
            .HasForeignKey(bs => new { bs.OrganizationId, bs.BatchId })
            .HasPrincipalKey(b => new { b.OrganizationId, b.Id })
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(bs => bs.Subject)
            .WithMany()
            .HasForeignKey(bs => new { bs.OrganizationId, bs.SubjectId })
            .HasPrincipalKey(s => new { s.OrganizationId, s.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(bs => bs.Teacher)
            .WithMany()
            .HasForeignKey(bs => new { bs.OrganizationId, bs.TeacherId })
            .HasPrincipalKey(t => new { t.OrganizationId, t.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TuitionEnrollmentConfiguration : IEntityTypeConfiguration<TuitionEnrollment>
{
    public void Configure(EntityTypeBuilder<TuitionEnrollment> builder)
    {
        builder.ToTable("TuitionEnrollments");
        builder.HasKey(e => e.Id);
        builder.HasAlternateKey(e => new { e.OrganizationId, e.Id });

        builder.Property(e => e.OrganizationId).IsRequired();
        builder.Property(e => e.EnrollmentStatus).HasConversion<int>().IsRequired();
        builder.Property(e => e.RowVersion).IsRowVersion();

        builder.HasIndex(e => new { e.OrganizationId, e.StudentId, e.CourseId, e.BatchId })
            .IsUnique()
            .HasFilter("[EnrollmentStatus] = 1")
            .HasDatabaseName("IX_TuitionEnrollments_OrgId_ActiveUnique");

        builder.HasIndex(e => new { e.OrganizationId, e.EnrollmentStatus })
            .HasDatabaseName("IX_TuitionEnrollments_OrgId_Status");

        builder.HasOne(e => e.Student)
            .WithMany(s => s.Enrollments)
            .HasForeignKey(e => new { e.OrganizationId, e.StudentId })
            .HasPrincipalKey(s => new { s.OrganizationId, s.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Course)
            .WithMany()
            .HasForeignKey(e => new { e.OrganizationId, e.CourseId })
            .HasPrincipalKey(c => new { c.OrganizationId, c.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Batch)
            .WithMany(b => b.Enrollments)
            .HasForeignKey(e => new { e.OrganizationId, e.BatchId })
            .HasPrincipalKey(b => new { b.OrganizationId, b.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
