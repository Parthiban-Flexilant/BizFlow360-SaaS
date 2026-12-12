namespace BizFlow360.Application.Tuition;

public interface ITuitionPhase1Service
{
    Task<IReadOnlyList<TuitionBranchDto>> GetBranchesAsync(CancellationToken cancellationToken = default);
    Task SeedDefaultMastersAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TuitionMasterDto>> GetMastersAsync(string masterType, bool includeInactive = false, string? search = null, CancellationToken cancellationToken = default);
    Task<TuitionMasterDto> CreateMasterAsync(string masterType, SaveTuitionMasterRequest request, CancellationToken cancellationToken = default);
    Task<TuitionMasterDto> UpdateMasterAsync(string masterType, Guid id, SaveTuitionMasterRequest request, CancellationToken cancellationToken = default);
    Task SoftDeleteMasterAsync(string masterType, Guid id, CancellationToken cancellationToken = default);
    Task<TuitionMasterDto> RestoreMasterAsync(string masterType, Guid id, CancellationToken cancellationToken = default);

    Task<TuitionPagedResult<TuitionStudentSummaryDto>> GetStudentsAsync(bool includeInactive, string? search, Guid? studentTypeId, Guid? classId, int page, int pageSize, Guid? courseId = null, Guid? batchId = null, Guid? academicYearId = null, string? sortBy = null, CancellationToken cancellationToken = default);
    Task<TuitionStudentDetailDto> GetStudentByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TuitionStudentDetailDto> CreateStudentAsync(CreateStudentRequest request, CancellationToken cancellationToken = default);
    Task<TuitionStudentDetailDto> UpdateStudentAsync(Guid id, UpdateStudentRequest request, CancellationToken cancellationToken = default);
    Task SoftDeleteStudentAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TuitionStudentDetailDto> RestoreStudentAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TuitionStudentDetailDto> AttachGuardianToStudentAsync(Guid studentId, AttachGuardianInput request, CancellationToken cancellationToken = default);
    Task<TuitionStudentDetailDto> DetachGuardianFromStudentAsync(Guid studentId, Guid guardianId, CancellationToken cancellationToken = default);

    Task<TuitionPagedResult<TuitionGuardianDto>> GetGuardiansAsync(bool includeInactive, string? search, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<TuitionGuardianDto> CreateGuardianAsync(SaveGuardianRequest request, CancellationToken cancellationToken = default);
    Task<TuitionGuardianDto> UpdateGuardianAsync(Guid id, SaveGuardianRequest request, CancellationToken cancellationToken = default);
    Task SoftDeleteGuardianAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TuitionGuardianDto> RestoreGuardianAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TuitionPagedResult<TuitionCourseDto>> GetCoursesAsync(bool includeInactive, string? search, Guid? categoryId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<TuitionCourseDto> CreateCourseAsync(SaveCourseRequest request, CancellationToken cancellationToken = default);
    Task<TuitionCourseDto> UpdateCourseAsync(Guid id, SaveCourseRequest request, CancellationToken cancellationToken = default);
    Task SoftDeleteCourseAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TuitionCourseDto> RestoreCourseAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TuitionPagedResult<TuitionTeacherDto>> GetTeachersAsync(bool includeInactive, string? search, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<TuitionTeacherDto> CreateTeacherAsync(SaveTeacherRequest request, CancellationToken cancellationToken = default);
    Task<TuitionTeacherDto> UpdateTeacherAsync(Guid id, SaveTeacherRequest request, CancellationToken cancellationToken = default);
    Task SoftDeleteTeacherAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TuitionTeacherDto> RestoreTeacherAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TuitionPagedResult<TuitionBatchDto>> GetBatchesAsync(bool includeInactive, string? search, Guid? courseId, Guid? academicYearId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<TuitionBatchDto> CreateBatchAsync(SaveBatchRequest request, CancellationToken cancellationToken = default);
    Task<TuitionBatchDto> UpdateBatchAsync(Guid id, SaveBatchRequest request, CancellationToken cancellationToken = default);
    Task SoftDeleteBatchAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TuitionBatchDto> RestoreBatchAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TuitionPagedResult<TuitionEnrollmentDto>> GetEnrollmentsAsync(Guid? studentId, Guid? courseId, Guid? batchId, int? enrollmentStatus, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<TuitionEnrollmentDto> CreateEnrollmentAsync(CreateEnrollmentRequest request, CancellationToken cancellationToken = default);
    Task<TuitionEnrollmentDto> ChangeEnrollmentStatusAsync(Guid id, ChangeEnrollmentStatusRequest request, CancellationToken cancellationToken = default);
}
