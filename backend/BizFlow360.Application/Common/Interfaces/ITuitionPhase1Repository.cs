using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Entities.Tuition;

namespace BizFlow360.Application.Common.Interfaces;

public interface ITuitionMasterSeeder
{
    Task SeedDefaultsForOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);
}

public interface ITuitionPhase1Repository
{
    Task<IReadOnlyList<Branch>> GetActiveBranchesAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<Branch?> GetActiveBranchAsync(Guid organizationId, Guid branchId, CancellationToken cancellationToken = default);

    // Generic Master Lookup Operations (explicitly org-scoped)
    Task<IReadOnlyList<T>> GetMastersAsync<T>(
        Guid organizationId,
        bool includeInactive,
        string? search,
        CancellationToken cancellationToken = default) where T : TuitionMasterEntity;

    Task<T?> GetMasterByIdAsync<T>(
        Guid organizationId,
        Guid id,
        CancellationToken cancellationToken = default) where T : TuitionMasterEntity;

    Task<bool> MasterNameExistsAsync<T>(
        Guid organizationId,
        string name,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default) where T : TuitionMasterEntity;

    Task AddMasterAsync<T>(T entity, CancellationToken cancellationToken = default) where T : TuitionMasterEntity;

    // Students & Guardians
    Task<(IReadOnlyList<TuitionStudent> Items, int TotalCount)> GetStudentsAsync(
        Guid organizationId,
        bool includeInactive,
        string? search,
        Guid? studentTypeId,
        Guid? classId,
        int page,
        int pageSize,
        Guid? courseId = null,
        Guid? batchId = null,
        Guid? academicYearId = null,
        string? sortBy = null,
        CancellationToken cancellationToken = default);

    Task<TuitionStudent?> GetStudentByIdAsync(Guid organizationId, Guid studentId, CancellationToken cancellationToken = default);
    Task<bool> StudentAdmissionNumberExistsAsync(Guid organizationId, string admissionNumber, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task AddStudentAsync(TuitionStudent student, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<TuitionGuardian> Items, int TotalCount)> GetGuardiansAsync(
        Guid organizationId,
        bool includeInactive,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<TuitionGuardian?> GetGuardianByIdAsync(Guid organizationId, Guid guardianId, CancellationToken cancellationToken = default);
    Task AddGuardianAsync(TuitionGuardian guardian, CancellationToken cancellationToken = default);
    Task AddStudentGuardianAsync(TuitionStudentGuardian link, CancellationToken cancellationToken = default);
    Task<bool> GuardianHasActiveStudentsAsync(Guid organizationId, Guid guardianId, CancellationToken cancellationToken = default);

    // Courses, Teachers, Batches & Enrollments
    Task<(IReadOnlyList<TuitionCourse> Items, int TotalCount)> GetCoursesAsync(
        Guid organizationId,
        bool includeInactive,
        string? search,
        Guid? categoryId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<TuitionCourse?> GetCourseByIdAsync(Guid organizationId, Guid courseId, CancellationToken cancellationToken = default);
    Task<bool> CourseCodeExistsAsync(Guid organizationId, string courseCode, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task AddCourseAsync(TuitionCourse course, CancellationToken cancellationToken = default);
    Task<bool> CourseHasActiveDependenciesAsync(Guid organizationId, Guid courseId, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<TuitionTeacher> Items, int TotalCount)> GetTeachersAsync(
        Guid organizationId,
        bool includeInactive,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<TuitionTeacher?> GetTeacherByIdAsync(Guid organizationId, Guid teacherId, CancellationToken cancellationToken = default);
    Task<bool> TeacherCodeExistsAsync(Guid organizationId, string teacherCode, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task AddTeacherAsync(TuitionTeacher teacher, CancellationToken cancellationToken = default);
    Task<bool> TeacherHasActiveBatchesAsync(Guid organizationId, Guid teacherId, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<TuitionBatch> Items, int TotalCount)> GetBatchesAsync(
        Guid organizationId,
        bool includeInactive,
        string? search,
        Guid? courseId,
        Guid? academicYearId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<TuitionBatch?> GetBatchByIdAsync(Guid organizationId, Guid batchId, CancellationToken cancellationToken = default);
    Task<bool> BatchCodeExistsAsync(Guid organizationId, string batchCode, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task AddBatchAsync(TuitionBatch batch, CancellationToken cancellationToken = default);
    Task<int> GetActiveEnrollmentCountForBatchAsync(Guid organizationId, Guid batchId, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<TuitionEnrollment> Items, int TotalCount)> GetEnrollmentsAsync(
        Guid organizationId,
        Guid? studentId,
        Guid? courseId,
        Guid? batchId,
        int? enrollmentStatus,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<TuitionEnrollment?> GetEnrollmentByIdAsync(Guid organizationId, Guid enrollmentId, CancellationToken cancellationToken = default);
    Task<bool> ActiveEnrollmentExistsAsync(Guid organizationId, Guid studentId, Guid courseId, Guid batchId, CancellationToken cancellationToken = default);
    Task AddEnrollmentAsync(TuitionEnrollment enrollment, CancellationToken cancellationToken = default);

    Task<bool> StudentHasActiveEnrollmentsAsync(Guid organizationId, Guid studentId, CancellationToken cancellationToken = default);
    Task<bool> SubjectHasActiveDependenciesAsync(Guid organizationId, Guid subjectId, CancellationToken cancellationToken = default);
}
