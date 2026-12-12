using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Tuition;

public sealed record TuitionPagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed record TuitionBranchDto(
    Guid Id,
    string Name,
    string BranchCode,
    bool IsMainBranch);

public sealed record TuitionMasterDto(
    Guid Id,
    string Name,
    string? Code,
    int DisplayOrder,
    bool Status,
    DateOnly? StartDate = null,
    DateOnly? EndDate = null,
    bool? IsCurrent = null,
    decimal? MinPercentage = null,
    decimal? MaxPercentage = null,
    bool? RequiresGuardian = null,
    bool? CountsAsPresent = null);

public sealed record SaveTuitionMasterRequest(
    string Name,
    string? Code,
    int DisplayOrder = 0,
    DateOnly? StartDate = null,
    DateOnly? EndDate = null,
    bool? IsCurrent = null,
    decimal? MinPercentage = null,
    decimal? MaxPercentage = null,
    bool? RequiresGuardian = null,
    bool? CountsAsPresent = null);

public sealed record TuitionGuardianDto(
    Guid Id,
    string FullName,
    string PhoneNumber,
    string? AlternatePhone,
    string? Email,
    string? Address,
    string? Occupation,
    bool Status,
    DateTime CreatedAtUtc);

public sealed record SaveGuardianRequest(
    string FullName,
    string PhoneNumber,
    string? AlternatePhone,
    string? Email,
    string? Address,
    string? Occupation);

public sealed record TuitionStudentGuardianDto(
    Guid LinkId,
    Guid GuardianId,
    string GuardianName,
    string PhoneNumber,
    Guid RelationshipId,
    string RelationshipName,
    bool IsPrimaryContact,
    bool IsEmergencyContact);

public sealed record AttachGuardianInput(
    Guid? ExistingGuardianId,
    SaveGuardianRequest? NewGuardian,
    Guid RelationshipId,
    bool IsPrimaryContact,
    bool IsEmergencyContact);

public sealed record TuitionStudentSummaryDto(
    Guid Id,
    string AdmissionNumber,
    string StudentName,
    DateOnly? DateOfBirth,
    string? Gender,
    string PhoneNumber,
    string? AlternatePhone,
    string? EmergencyContact,
    string? Email,
    Guid StudentTypeId,
    string StudentTypeName,
    bool RequiresGuardian,
    Guid? ClassId,
    string? ClassName,
    string? SchoolOrCollegeName,
    DateOnly AdmissionDate,
    string? Notes,
    bool Status,
    DateTime CreatedAtUtc);

public sealed record TuitionStudentDetailDto(
    Guid Id,
    string AdmissionNumber,
    string StudentName,
    DateOnly? DateOfBirth,
    string? Gender,
    string PhoneNumber,
    string? AlternatePhone,
    string? EmergencyContact,
    string? Email,
    string? Address,
    string? Notes,
    Guid StudentTypeId,
    string StudentTypeName,
    bool RequiresGuardian,
    Guid? ClassId,
    string? ClassName,
    string? SchoolOrCollegeName,
    DateOnly AdmissionDate,
    bool Status,
    DateTime CreatedAtUtc,
    IReadOnlyList<TuitionStudentGuardianDto> Guardians,
    IReadOnlyList<TuitionEnrollmentDto> Enrollments);

public sealed record CreateStudentRequest(
    string? AdmissionNumber,
    string StudentName,
    DateOnly? DateOfBirth,
    string? Gender,
    string PhoneNumber,
    string? Email,
    string? Address,
    Guid StudentTypeId,
    string? SchoolOrCollegeName,
    Guid? ClassId,
    DateOnly? AdmissionDate,
    AttachGuardianInput? PrimaryGuardian,
    string? AlternatePhone = null,
    string? EmergencyContact = null,
    string? Notes = null);

public sealed record UpdateStudentRequest(
    string StudentName,
    DateOnly? DateOfBirth,
    string? Gender,
    string PhoneNumber,
    string? Email,
    string? Address,
    Guid StudentTypeId,
    string? SchoolOrCollegeName,
    Guid? ClassId,
    DateOnly AdmissionDate,
    string? AlternatePhone = null,
    string? EmergencyContact = null,
    string? Notes = null);

public sealed record TuitionCourseSubjectDto(
    Guid SubjectId,
    string SubjectName,
    string? SubjectCode);

public sealed record TuitionCourseDto(
    Guid Id,
    string CourseCode,
    string CourseName,
    Guid CategoryId,
    string CategoryName,
    Guid LevelId,
    string LevelName,
    Guid? ClassId,
    string? ClassName,
    string? Description,
    decimal DefaultMonthlyFee,
    bool Status,
    IReadOnlyList<TuitionCourseSubjectDto> Subjects);

public sealed record SaveCourseRequest(
    string CourseCode,
    string CourseName,
    Guid CategoryId,
    Guid LevelId,
    Guid? ClassId,
    string? Description,
    decimal DefaultMonthlyFee,
    IReadOnlyList<Guid> SubjectIds);

public sealed record TuitionTeacherDto(
    Guid Id,
    string TeacherCode,
    string FullName,
    string PhoneNumber,
    string? Email,
    string? Qualification,
    string? Specialization,
    DateOnly JoiningDate,
    bool Status);

public sealed record SaveTeacherRequest(
    string TeacherCode,
    string FullName,
    string PhoneNumber,
    string? Email,
    string? Qualification,
    string? Specialization,
    DateOnly JoiningDate);

public sealed record TuitionBatchSubjectInput(Guid SubjectId, Guid? TeacherId);

public sealed record TuitionBatchSubjectDto(
    Guid SubjectId,
    string SubjectName,
    Guid? TeacherId,
    string? TeacherName);

public sealed record TuitionBatchDto(
    Guid Id,
    string BatchCode,
    string BatchName,
    Guid CourseId,
    string CourseName,
    Guid AcademicYearId,
    string AcademicYearName,
    Guid BatchTypeId,
    string BatchTypeName,
    Guid? PrimaryTeacherId,
    string? PrimaryTeacherName,
    Guid BranchId,
    string BranchName,
    DateOnly StartDate,
    DateOnly? EndDate,
    string? ScheduleSummary,
    int MaxCapacity,
    int ActiveEnrollmentCount,
    bool Status,
    IReadOnlyList<TuitionBatchSubjectDto> Subjects);

public sealed record SaveBatchRequest(
    string BatchCode,
    string BatchName,
    Guid CourseId,
    Guid AcademicYearId,
    Guid BatchTypeId,
    Guid? PrimaryTeacherId,
    Guid BranchId,
    DateOnly StartDate,
    DateOnly? EndDate,
    string? ScheduleSummary,
    int MaxCapacity,
    IReadOnlyList<TuitionBatchSubjectInput>? Subjects);

public sealed record TuitionEnrollmentDto(
    Guid Id,
    Guid StudentId,
    string AdmissionNumber,
    string StudentName,
    Guid CourseId,
    string CourseName,
    Guid BatchId,
    string BatchName,
    Guid? FeePlanId,
    DateOnly EnrollmentDate,
    DateOnly StartDate,
    DateOnly? EndDate,
    TuitionEnrollmentStatus EnrollmentStatus);

public sealed record CreateEnrollmentRequest(
    Guid StudentId,
    Guid CourseId,
    Guid BatchId,
    Guid? FeePlanId,
    DateOnly? EnrollmentDate,
    DateOnly? StartDate,
    DateOnly? EndDate);

public sealed record ChangeEnrollmentStatusRequest(
    TuitionEnrollmentStatus Status,
    DateOnly? EndDate);
