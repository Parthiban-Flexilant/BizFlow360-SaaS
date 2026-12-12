using System.Net.Mail;
using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities.Tuition;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Tuition;

public sealed class TuitionPhase1Service : ITuitionPhase1Service
{
    private readonly ITuitionPhase1Repository _repository;
    private readonly ITuitionMasterSeeder _seeder;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentOrganizationService _currentOrgService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public TuitionPhase1Service(
        ITuitionPhase1Repository repository,
        ITuitionMasterSeeder seeder,
        IUnitOfWork unitOfWork,
        ICurrentOrganizationService currentOrgService,
        IDateTimeProvider dateTimeProvider)
    {
        _repository = repository;
        _seeder = seeder;
        _unitOfWork = unitOfWork;
        _currentOrgService = currentOrgService;
        _dateTimeProvider = dateTimeProvider;
    }

    private Guid RequireOrganizationId() => _currentOrgService.GetCurrentOrganizationId();

    public async Task<IReadOnlyList<TuitionBranchDto>> GetBranchesAsync(CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var branches = await _repository.GetActiveBranchesAsync(orgId, cancellationToken);
        return branches.Select(b => new TuitionBranchDto(b.Id, b.Name, b.BranchCode, b.IsMainBranch)).ToList();
    }

    public async Task SeedDefaultMastersAsync(CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        await _seeder.SeedDefaultsForOrganizationAsync(orgId, cancellationToken);
    }

    // ─── Master Data CRUD + Soft Delete / Restore ────────────────────────────

    public async Task<IReadOnlyList<TuitionMasterDto>> GetMastersAsync(
        string masterType,
        bool includeInactive = false,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var key = NormalizeMasterKey(masterType);

        return key switch
        {
            "course-categories" => (await _repository.GetMastersAsync<TuitionCourseCategory>(orgId, includeInactive, search, cancellationToken)).Select(MapMaster).ToList(),
            "course-levels" => (await _repository.GetMastersAsync<TuitionCourseLevel>(orgId, includeInactive, search, cancellationToken)).Select(MapMaster).ToList(),
            "classes" => (await _repository.GetMastersAsync<TuitionClassGrade>(orgId, includeInactive, search, cancellationToken)).Select(MapMaster).ToList(),
            "academic-years" => (await _repository.GetMastersAsync<TuitionAcademicYear>(orgId, includeInactive, search, cancellationToken)).Select(MapAcademicYear).ToList(),
            "batch-types" => (await _repository.GetMastersAsync<TuitionBatchType>(orgId, includeInactive, search, cancellationToken)).Select(MapMaster).ToList(),
            "fee-types" => (await _repository.GetMastersAsync<TuitionFeeType>(orgId, includeInactive, search, cancellationToken)).Select(MapMaster).ToList(),
            "payment-methods" => (await _repository.GetMastersAsync<TuitionPaymentMethod>(orgId, includeInactive, search, cancellationToken)).Select(MapMaster).ToList(),
            "exam-types" => (await _repository.GetMastersAsync<TuitionExamType>(orgId, includeInactive, search, cancellationToken)).Select(MapMaster).ToList(),
            "grade-scales" => (await _repository.GetMastersAsync<TuitionGradeScale>(orgId, includeInactive, search, cancellationToken)).Select(MapGradeScale).ToList(),
            "guardian-relationships" => (await _repository.GetMastersAsync<TuitionGuardianRelationship>(orgId, includeInactive, search, cancellationToken)).Select(MapMaster).ToList(),
            "student-types" => (await _repository.GetMastersAsync<TuitionStudentType>(orgId, includeInactive, search, cancellationToken)).Select(MapStudentType).ToList(),
            "attendance-statuses" => (await _repository.GetMastersAsync<TuitionAttendanceStatus>(orgId, includeInactive, search, cancellationToken)).Select(MapAttendanceStatus).ToList(),
            "subjects" => (await _repository.GetMastersAsync<TuitionSubject>(orgId, includeInactive, search, cancellationToken)).Select(MapMaster).ToList(),
            _ => throw UnknownMasterType(masterType)
        };
    }

    public async Task<TuitionMasterDto> CreateMasterAsync(
        string masterType,
        SaveTuitionMasterRequest request,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        ValidateMasterRequest(request);
        var key = NormalizeMasterKey(masterType);

        return key switch
        {
            "course-categories" => await CreateSimpleMasterAsync(orgId, () => TuitionCourseCategory.Create(orgId, request.Name, request.Code, request.DisplayOrder), cancellationToken),
            "course-levels" => await CreateSimpleMasterAsync(orgId, () => TuitionCourseLevel.Create(orgId, request.Name, request.Code, request.DisplayOrder), cancellationToken),
            "classes" => await CreateSimpleMasterAsync(orgId, () => TuitionClassGrade.Create(orgId, request.Name, request.Code, request.DisplayOrder), cancellationToken),
            "batch-types" => await CreateSimpleMasterAsync(orgId, () => TuitionBatchType.Create(orgId, request.Name, request.Code, request.DisplayOrder), cancellationToken),
            "fee-types" => await CreateSimpleMasterAsync(orgId, () => TuitionFeeType.Create(orgId, request.Name, request.Code, request.DisplayOrder), cancellationToken),
            "payment-methods" => await CreateSimpleMasterAsync(orgId, () => TuitionPaymentMethod.Create(orgId, request.Name, request.Code, request.DisplayOrder), cancellationToken),
            "exam-types" => await CreateSimpleMasterAsync(orgId, () => TuitionExamType.Create(orgId, request.Name, request.Code, request.DisplayOrder), cancellationToken),
            "guardian-relationships" => await CreateSimpleMasterAsync(orgId, () => TuitionGuardianRelationship.Create(orgId, request.Name, request.Code, request.DisplayOrder), cancellationToken),
            "subjects" => await CreateSimpleMasterAsync(orgId, () => TuitionSubject.Create(orgId, request.Name, request.Code, request.DisplayOrder), cancellationToken),
            "academic-years" => await CreateAcademicYearAsync(orgId, request, cancellationToken),
            "grade-scales" => await CreateGradeScaleAsync(orgId, request, cancellationToken),
            "student-types" => await CreateStudentTypeAsync(orgId, request, cancellationToken),
            "attendance-statuses" => await CreateAttendanceStatusAsync(orgId, request, cancellationToken),
            _ => throw UnknownMasterType(masterType)
        };
    }

    public async Task<TuitionMasterDto> UpdateMasterAsync(
        string masterType,
        Guid id,
        SaveTuitionMasterRequest request,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        ValidateMasterRequest(request);
        var key = NormalizeMasterKey(masterType);

        return key switch
        {
            "course-categories" => await UpdateSimpleMasterAsync<TuitionCourseCategory>(orgId, id, request, cancellationToken),
            "course-levels" => await UpdateSimpleMasterAsync<TuitionCourseLevel>(orgId, id, request, cancellationToken),
            "classes" => await UpdateSimpleMasterAsync<TuitionClassGrade>(orgId, id, request, cancellationToken),
            "batch-types" => await UpdateSimpleMasterAsync<TuitionBatchType>(orgId, id, request, cancellationToken),
            "fee-types" => await UpdateSimpleMasterAsync<TuitionFeeType>(orgId, id, request, cancellationToken),
            "payment-methods" => await UpdateSimpleMasterAsync<TuitionPaymentMethod>(orgId, id, request, cancellationToken),
            "exam-types" => await UpdateSimpleMasterAsync<TuitionExamType>(orgId, id, request, cancellationToken),
            "guardian-relationships" => await UpdateSimpleMasterAsync<TuitionGuardianRelationship>(orgId, id, request, cancellationToken),
            "subjects" => await UpdateSimpleMasterAsync<TuitionSubject>(orgId, id, request, cancellationToken),
            "academic-years" => await UpdateAcademicYearAsync(orgId, id, request, cancellationToken),
            "grade-scales" => await UpdateGradeScaleAsync(orgId, id, request, cancellationToken),
            "student-types" => await UpdateStudentTypeAsync(orgId, id, request, cancellationToken),
            "attendance-statuses" => await UpdateAttendanceStatusAsync(orgId, id, request, cancellationToken),
            _ => throw UnknownMasterType(masterType)
        };
    }

    public async Task SoftDeleteMasterAsync(string masterType, Guid id, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var key = NormalizeMasterKey(masterType);

        if (key == "subjects" && await _repository.SubjectHasActiveDependenciesAsync(orgId, id, cancellationToken))
        {
            throw new BusinessRuleException("MasterInUse", "Subject is assigned to active courses or batches and cannot be deactivated.");
        }

        switch (key)
        {
            case "course-categories": await DeactivateMasterAsync<TuitionCourseCategory>(orgId, id, cancellationToken); break;
            case "course-levels": await DeactivateMasterAsync<TuitionCourseLevel>(orgId, id, cancellationToken); break;
            case "classes": await DeactivateMasterAsync<TuitionClassGrade>(orgId, id, cancellationToken); break;
            case "academic-years": await DeactivateMasterAsync<TuitionAcademicYear>(orgId, id, cancellationToken); break;
            case "batch-types": await DeactivateMasterAsync<TuitionBatchType>(orgId, id, cancellationToken); break;
            case "fee-types": await DeactivateMasterAsync<TuitionFeeType>(orgId, id, cancellationToken); break;
            case "payment-methods": await DeactivateMasterAsync<TuitionPaymentMethod>(orgId, id, cancellationToken); break;
            case "exam-types": await DeactivateMasterAsync<TuitionExamType>(orgId, id, cancellationToken); break;
            case "grade-scales": await DeactivateMasterAsync<TuitionGradeScale>(orgId, id, cancellationToken); break;
            case "guardian-relationships": await DeactivateMasterAsync<TuitionGuardianRelationship>(orgId, id, cancellationToken); break;
            case "student-types": await DeactivateMasterAsync<TuitionStudentType>(orgId, id, cancellationToken); break;
            case "attendance-statuses": await DeactivateMasterAsync<TuitionAttendanceStatus>(orgId, id, cancellationToken); break;
            case "subjects": await DeactivateMasterAsync<TuitionSubject>(orgId, id, cancellationToken); break;
            default: throw UnknownMasterType(masterType);
        }
    }

    public async Task<TuitionMasterDto> RestoreMasterAsync(string masterType, Guid id, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var key = NormalizeMasterKey(masterType);

        return key switch
        {
            "course-categories" => MapMaster(await RestoreMasterEntityAsync<TuitionCourseCategory>(orgId, id, cancellationToken)),
            "course-levels" => MapMaster(await RestoreMasterEntityAsync<TuitionCourseLevel>(orgId, id, cancellationToken)),
            "classes" => MapMaster(await RestoreMasterEntityAsync<TuitionClassGrade>(orgId, id, cancellationToken)),
            "academic-years" => MapAcademicYear(await RestoreMasterEntityAsync<TuitionAcademicYear>(orgId, id, cancellationToken)),
            "batch-types" => MapMaster(await RestoreMasterEntityAsync<TuitionBatchType>(orgId, id, cancellationToken)),
            "fee-types" => MapMaster(await RestoreMasterEntityAsync<TuitionFeeType>(orgId, id, cancellationToken)),
            "payment-methods" => MapMaster(await RestoreMasterEntityAsync<TuitionPaymentMethod>(orgId, id, cancellationToken)),
            "exam-types" => MapMaster(await RestoreMasterEntityAsync<TuitionExamType>(orgId, id, cancellationToken)),
            "grade-scales" => MapGradeScale(await RestoreMasterEntityAsync<TuitionGradeScale>(orgId, id, cancellationToken)),
            "guardian-relationships" => MapMaster(await RestoreMasterEntityAsync<TuitionGuardianRelationship>(orgId, id, cancellationToken)),
            "student-types" => MapStudentType(await RestoreMasterEntityAsync<TuitionStudentType>(orgId, id, cancellationToken)),
            "attendance-statuses" => MapAttendanceStatus(await RestoreMasterEntityAsync<TuitionAttendanceStatus>(orgId, id, cancellationToken)),
            "subjects" => MapMaster(await RestoreMasterEntityAsync<TuitionSubject>(orgId, id, cancellationToken)),
            _ => throw UnknownMasterType(masterType)
        };
    }

    // ─── Students & Guardians ────────────────────────────────────────────────

    public async Task<TuitionPagedResult<TuitionStudentSummaryDto>> GetStudentsAsync(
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
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var (items, total) = await _repository.GetStudentsAsync(orgId, includeInactive, search, studentTypeId, classId, page, pageSize, courseId, batchId, academicYearId, sortBy, cancellationToken);
        return new TuitionPagedResult<TuitionStudentSummaryDto>(items.Select(MapStudentSummary).ToList(), total, page, pageSize);
    }

    public async Task<TuitionStudentDetailDto> GetStudentByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var student = await _repository.GetStudentByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionStudent), id);
        return MapStudentDetail(student);
    }

    public async Task<TuitionStudentDetailDto> CreateStudentAsync(CreateStudentRequest request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        ValidateStudentFields(request.StudentName, request.PhoneNumber, request.Email, request.Address, request.SchoolOrCollegeName);

        var studentType = await RequireActiveMasterAsync<TuitionStudentType>(orgId, request.StudentTypeId, "StudentType", cancellationToken);

        if (request.ClassId.HasValue)
        {
            await RequireActiveMasterAsync<TuitionClassGrade>(orgId, request.ClassId.Value, "ClassGrade", cancellationToken);
        }

        if (studentType.RequiresGuardian && request.PrimaryGuardian is null)
        {
            throw new BusinessRuleException("GuardianRequired", $"Students of type '{studentType.Name}' must have at least one guardian.");
        }

        var admissionNo = string.IsNullOrWhiteSpace(request.AdmissionNumber)
            ? $"ADM-{_dateTimeProvider.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}"
            : request.AdmissionNumber.Trim().ToUpperInvariant();

        if (admissionNo.Length > 40)
            throw new ValidationException(new Dictionary<string, string[]> { [nameof(request.AdmissionNumber)] = ["Admission number cannot exceed 40 characters."] });

        if (await _repository.StudentAdmissionNumberExistsAsync(orgId, admissionNo, null, cancellationToken))
            throw new BusinessRuleException("DuplicateAdmissionNumber", $"Admission number '{admissionNo}' already exists.");

        var admissionDate = request.AdmissionDate ?? DateOnly.FromDateTime(_dateTimeProvider.UtcNow);
        var student = TuitionStudent.Create(
            orgId,
            admissionNo,
            request.StudentName,
            request.DateOfBirth,
            request.Gender,
            request.PhoneNumber,
            request.Email,
            request.Address,
            studentType.Id,
            request.SchoolOrCollegeName,
            request.ClassId,
            admissionDate,
            request.AlternatePhone,
            request.EmergencyContact,
            request.Notes);

        await _repository.AddStudentAsync(student, cancellationToken);

        if (request.PrimaryGuardian is not null)
        {
            await LinkGuardianInternalAsync(orgId, student.Id, request.PrimaryGuardian, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetStudentByIdAsync(student.Id, cancellationToken);
    }

    public async Task<TuitionStudentDetailDto> UpdateStudentAsync(Guid id, UpdateStudentRequest request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        ValidateStudentFields(request.StudentName, request.PhoneNumber, request.Email, request.Address, request.SchoolOrCollegeName);

        var student = await _repository.GetStudentByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionStudent), id);

        var studentType = await RequireActiveMasterAsync<TuitionStudentType>(orgId, request.StudentTypeId, "StudentType", cancellationToken);
        if (request.ClassId.HasValue)
        {
            await RequireActiveMasterAsync<TuitionClassGrade>(orgId, request.ClassId.Value, "ClassGrade", cancellationToken);
        }

        if (studentType.RequiresGuardian && !student.StudentGuardians.Any(sg => sg.Status))
        {
            throw new BusinessRuleException("GuardianRequired", $"Students of type '{studentType.Name}' must have at least one active guardian.");
        }

        student.Update(
            request.StudentName,
            request.DateOfBirth,
            request.Gender,
            request.PhoneNumber,
            request.Email,
            request.Address,
            studentType.Id,
            request.SchoolOrCollegeName,
            request.ClassId,
            request.AdmissionDate,
            request.AlternatePhone,
            request.EmergencyContact,
            request.Notes);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetStudentByIdAsync(student.Id, cancellationToken);
    }

    public async Task SoftDeleteStudentAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var student = await _repository.GetStudentByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionStudent), id);

        if (await _repository.StudentHasActiveEnrollmentsAsync(orgId, id, cancellationToken))
        {
            throw new BusinessRuleException("StudentHasActiveEnrollments", "Complete or drop active enrollments before deactivating this student.");
        }

        student.Deactivate();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<TuitionStudentDetailDto> RestoreStudentAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var student = await _repository.GetStudentByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionStudent), id);

        student.Restore();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetStudentByIdAsync(student.Id, cancellationToken);
    }

    public async Task<TuitionStudentDetailDto> AttachGuardianToStudentAsync(Guid studentId, AttachGuardianInput request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var student = await _repository.GetStudentByIdAsync(orgId, studentId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionStudent), studentId);

        if (!student.Status)
            throw new BusinessRuleException("InactiveStudent", "Cannot modify guardians of an inactive student.");

        var existingLink = request.ExistingGuardianId.HasValue
            ? student.StudentGuardians.FirstOrDefault(sg => sg.GuardianId == request.ExistingGuardianId.Value)
            : null;

        if (existingLink is not null)
        {
            await RequireActiveMasterAsync<TuitionGuardianRelationship>(orgId, request.RelationshipId, "GuardianRelationship", cancellationToken);
            existingLink.UpdateFlags(request.RelationshipId, request.IsPrimaryContact, request.IsEmergencyContact);
        }
        else
        {
            await LinkGuardianInternalAsync(orgId, studentId, request, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetStudentByIdAsync(studentId, cancellationToken);
    }

    public async Task<TuitionStudentDetailDto> DetachGuardianFromStudentAsync(Guid studentId, Guid guardianId, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var student = await _repository.GetStudentByIdAsync(orgId, studentId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionStudent), studentId);

        var link = student.StudentGuardians.FirstOrDefault(sg => sg.GuardianId == guardianId && sg.Status)
            ?? throw new NotFoundException(nameof(TuitionStudentGuardian), guardianId);

        var activeCount = student.StudentGuardians.Count(sg => sg.Status);
        if (student.StudentType.RequiresGuardian && activeCount <= 1)
        {
            throw new BusinessRuleException("GuardianRequired", "School students must retain at least one active guardian.");
        }

        link.Deactivate();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetStudentByIdAsync(studentId, cancellationToken);
    }

    public async Task<TuitionPagedResult<TuitionGuardianDto>> GetGuardiansAsync(bool includeInactive, string? search, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var (items, total) = await _repository.GetGuardiansAsync(orgId, includeInactive, search, page, pageSize, cancellationToken);
        return new TuitionPagedResult<TuitionGuardianDto>(items.Select(MapGuardian).ToList(), total, page, pageSize);
    }

    public async Task<TuitionGuardianDto> CreateGuardianAsync(SaveGuardianRequest request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        ValidateGuardianFields(request);

        var guardian = TuitionGuardian.Create(orgId, request.FullName, request.PhoneNumber, request.AlternatePhone, request.Email, request.Address, request.Occupation);
        await _repository.AddGuardianAsync(guardian, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapGuardian(guardian);
    }

    public async Task<TuitionGuardianDto> UpdateGuardianAsync(Guid id, SaveGuardianRequest request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        ValidateGuardianFields(request);

        var guardian = await _repository.GetGuardianByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionGuardian), id);

        guardian.Update(request.FullName, request.PhoneNumber, request.AlternatePhone, request.Email, request.Address, request.Occupation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapGuardian(guardian);
    }

    public async Task SoftDeleteGuardianAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var guardian = await _repository.GetGuardianByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionGuardian), id);

        if (await _repository.GuardianHasActiveStudentsAsync(orgId, id, cancellationToken))
        {
            throw new BusinessRuleException("GuardianInUse", "Guardian is linked to active students and cannot be deactivated.");
        }

        guardian.Deactivate();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<TuitionGuardianDto> RestoreGuardianAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var guardian = await _repository.GetGuardianByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionGuardian), id);

        guardian.Restore();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapGuardian(guardian);
    }

    // ─── Courses, Teachers, Batches & Enrollments ────────────────────────────

    public async Task<TuitionPagedResult<TuitionCourseDto>> GetCoursesAsync(bool includeInactive, string? search, Guid? categoryId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var (items, total) = await _repository.GetCoursesAsync(orgId, includeInactive, search, categoryId, page, pageSize, cancellationToken);
        return new TuitionPagedResult<TuitionCourseDto>(items.Select(MapCourse).ToList(), total, page, pageSize);
    }

    public async Task<TuitionCourseDto> CreateCourseAsync(SaveCourseRequest request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        ValidateCourseFields(request);

        if (await _repository.CourseCodeExistsAsync(orgId, request.CourseCode, null, cancellationToken))
            throw new BusinessRuleException("DuplicateCourseCode", $"Course code '{request.CourseCode.Trim().ToUpperInvariant()}' already exists.");

        await RequireActiveMasterAsync<TuitionCourseCategory>(orgId, request.CategoryId, "CourseCategory", cancellationToken);
        await RequireActiveMasterAsync<TuitionCourseLevel>(orgId, request.LevelId, "CourseLevel", cancellationToken);
        if (request.ClassId.HasValue)
            await RequireActiveMasterAsync<TuitionClassGrade>(orgId, request.ClassId.Value, "ClassGrade", cancellationToken);

        foreach (var subjectId in (request.SubjectIds ?? []).Distinct())
        {
            await RequireActiveMasterAsync<TuitionSubject>(orgId, subjectId, "Subject", cancellationToken);
        }

        var course = TuitionCourse.Create(
            orgId,
            request.CourseCode,
            request.CourseName,
            request.CategoryId,
            request.LevelId,
            request.ClassId,
            request.Description,
            request.DefaultMonthlyFee,
            request.SubjectIds);

        await _repository.AddCourseAsync(course, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _repository.GetCourseByIdAsync(orgId, course.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionCourse), course.Id);
        return MapCourse(saved);
    }

    public async Task<TuitionCourseDto> UpdateCourseAsync(Guid id, SaveCourseRequest request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        ValidateCourseFields(request);

        var course = await _repository.GetCourseByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionCourse), id);

        if (await _repository.CourseCodeExistsAsync(orgId, request.CourseCode, id, cancellationToken))
            throw new BusinessRuleException("DuplicateCourseCode", $"Course code '{request.CourseCode.Trim().ToUpperInvariant()}' already exists.");

        await RequireActiveMasterAsync<TuitionCourseCategory>(orgId, request.CategoryId, "CourseCategory", cancellationToken);
        await RequireActiveMasterAsync<TuitionCourseLevel>(orgId, request.LevelId, "CourseLevel", cancellationToken);
        if (request.ClassId.HasValue)
            await RequireActiveMasterAsync<TuitionClassGrade>(orgId, request.ClassId.Value, "ClassGrade", cancellationToken);

        foreach (var subjectId in (request.SubjectIds ?? []).Distinct())
        {
            await RequireActiveMasterAsync<TuitionSubject>(orgId, subjectId, "Subject", cancellationToken);
        }

        course.Update(
            request.CourseCode,
            request.CourseName,
            request.CategoryId,
            request.LevelId,
            request.ClassId,
            request.Description,
            request.DefaultMonthlyFee,
            request.SubjectIds ?? []);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var updated = await _repository.GetCourseByIdAsync(orgId, course.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionCourse), course.Id);
        return MapCourse(updated);
    }

    public async Task SoftDeleteCourseAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var course = await _repository.GetCourseByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionCourse), id);

        if (await _repository.CourseHasActiveDependenciesAsync(orgId, id, cancellationToken))
            throw new BusinessRuleException("CourseInUse", "Course has active batches or enrollments and cannot be deactivated.");

        course.Deactivate();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<TuitionCourseDto> RestoreCourseAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var course = await _repository.GetCourseByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionCourse), id);

        course.Restore();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapCourse(course);
    }

    public async Task<TuitionPagedResult<TuitionTeacherDto>> GetTeachersAsync(bool includeInactive, string? search, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var (items, total) = await _repository.GetTeachersAsync(orgId, includeInactive, search, page, pageSize, cancellationToken);
        return new TuitionPagedResult<TuitionTeacherDto>(items.Select(MapTeacher).ToList(), total, page, pageSize);
    }

    public async Task<TuitionTeacherDto> CreateTeacherAsync(SaveTeacherRequest request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        ValidateTeacherFields(request);

        if (await _repository.TeacherCodeExistsAsync(orgId, request.TeacherCode, null, cancellationToken))
            throw new BusinessRuleException("DuplicateTeacherCode", $"Teacher code '{request.TeacherCode.Trim().ToUpperInvariant()}' already exists.");

        var teacher = TuitionTeacher.Create(
            orgId,
            request.TeacherCode,
            request.FullName,
            request.PhoneNumber,
            request.Email,
            request.Qualification,
            request.Specialization,
            request.JoiningDate);

        await _repository.AddTeacherAsync(teacher, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapTeacher(teacher);
    }

    public async Task<TuitionTeacherDto> UpdateTeacherAsync(Guid id, SaveTeacherRequest request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        ValidateTeacherFields(request);

        var teacher = await _repository.GetTeacherByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionTeacher), id);

        if (await _repository.TeacherCodeExistsAsync(orgId, request.TeacherCode, id, cancellationToken))
            throw new BusinessRuleException("DuplicateTeacherCode", $"Teacher code '{request.TeacherCode.Trim().ToUpperInvariant()}' already exists.");

        teacher.Update(
            request.TeacherCode,
            request.FullName,
            request.PhoneNumber,
            request.Email,
            request.Qualification,
            request.Specialization,
            request.JoiningDate);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapTeacher(teacher);
    }

    public async Task SoftDeleteTeacherAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var teacher = await _repository.GetTeacherByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionTeacher), id);

        if (await _repository.TeacherHasActiveBatchesAsync(orgId, id, cancellationToken))
            throw new BusinessRuleException("TeacherAssignedToActiveBatches", "Reassign active batches before deactivating this teacher.");

        teacher.Deactivate();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<TuitionTeacherDto> RestoreTeacherAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var teacher = await _repository.GetTeacherByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionTeacher), id);

        teacher.Restore();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapTeacher(teacher);
    }

    public async Task<TuitionPagedResult<TuitionBatchDto>> GetBatchesAsync(
        bool includeInactive,
        string? search,
        Guid? courseId,
        Guid? academicYearId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var (items, total) = await _repository.GetBatchesAsync(orgId, includeInactive, search, courseId, academicYearId, page, pageSize, cancellationToken);
        return new TuitionPagedResult<TuitionBatchDto>(items.Select(MapBatch).ToList(), total, page, pageSize);
    }

    public async Task<TuitionBatchDto> CreateBatchAsync(SaveBatchRequest request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        ValidateBatchFields(request);

        if (await _repository.BatchCodeExistsAsync(orgId, request.BatchCode, null, cancellationToken))
            throw new BusinessRuleException("DuplicateBatchCode", $"Batch code '{request.BatchCode.Trim().ToUpperInvariant()}' already exists.");

        await ValidateBatchReferencesAsync(orgId, request, cancellationToken);

        var batch = TuitionBatch.Create(
            orgId,
            request.BatchCode,
            request.BatchName,
            request.CourseId,
            request.AcademicYearId,
            request.BatchTypeId,
            request.PrimaryTeacherId,
            request.BranchId,
            request.StartDate,
            request.EndDate,
            request.ScheduleSummary,
            request.MaxCapacity,
            (request.Subjects ?? []).Select(s => (s.SubjectId, s.TeacherId)));

        await _repository.AddBatchAsync(batch, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _repository.GetBatchByIdAsync(orgId, batch.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionBatch), batch.Id);
        return MapBatch(saved);
    }

    public async Task<TuitionBatchDto> UpdateBatchAsync(Guid id, SaveBatchRequest request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        ValidateBatchFields(request);

        var batch = await _repository.GetBatchByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionBatch), id);

        if (await _repository.BatchCodeExistsAsync(orgId, request.BatchCode, id, cancellationToken))
            throw new BusinessRuleException("DuplicateBatchCode", $"Batch code '{request.BatchCode.Trim().ToUpperInvariant()}' already exists.");

        await ValidateBatchReferencesAsync(orgId, request, cancellationToken);

        batch.Update(
            request.BatchCode,
            request.BatchName,
            request.CourseId,
            request.AcademicYearId,
            request.BatchTypeId,
            request.PrimaryTeacherId,
            request.BranchId,
            request.StartDate,
            request.EndDate,
            request.ScheduleSummary,
            request.MaxCapacity,
            (request.Subjects ?? []).Select(s => (s.SubjectId, s.TeacherId)));

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var updated = await _repository.GetBatchByIdAsync(orgId, batch.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionBatch), batch.Id);
        return MapBatch(updated);
    }

    public async Task SoftDeleteBatchAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var batch = await _repository.GetBatchByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionBatch), id);

        if (await _repository.GetActiveEnrollmentCountForBatchAsync(orgId, id, cancellationToken) > 0)
            throw new BusinessRuleException("BatchHasActiveEnrollments", "Drop or complete active enrollments before deactivating this batch.");

        batch.Deactivate();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<TuitionBatchDto> RestoreBatchAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var batch = await _repository.GetBatchByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionBatch), id);

        batch.Restore();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapBatch(batch);
    }

    public async Task<TuitionPagedResult<TuitionEnrollmentDto>> GetEnrollmentsAsync(
        Guid? studentId,
        Guid? courseId,
        Guid? batchId,
        int? enrollmentStatus,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var (items, total) = await _repository.GetEnrollmentsAsync(orgId, studentId, courseId, batchId, enrollmentStatus, page, pageSize, cancellationToken);
        return new TuitionPagedResult<TuitionEnrollmentDto>(items.Select(MapEnrollment).ToList(), total, page, pageSize);
    }

    public async Task<TuitionEnrollmentDto> CreateEnrollmentAsync(CreateEnrollmentRequest request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();

        var student = await _repository.GetStudentByIdAsync(orgId, request.StudentId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionStudent), request.StudentId);
        if (!student.Status)
            throw new BusinessRuleException("InactiveStudent", "Cannot enroll an inactive student.");

        var course = await _repository.GetCourseByIdAsync(orgId, request.CourseId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionCourse), request.CourseId);
        if (!course.Status)
            throw new BusinessRuleException("InactiveCourse", "Cannot enroll in an inactive course.");

        var batch = await _repository.GetBatchByIdAsync(orgId, request.BatchId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionBatch), request.BatchId);
        if (!batch.Status)
            throw new BusinessRuleException("InactiveBatch", "Cannot enroll in an inactive batch.");

        if (batch.CourseId != course.Id)
            throw new BusinessRuleException("CourseBatchMismatch", "Selected batch does not belong to the selected course.");

        if (await _repository.ActiveEnrollmentExistsAsync(orgId, student.Id, course.Id, batch.Id, cancellationToken))
            throw new BusinessRuleException("DuplicateActiveEnrollment", "Student already has an active enrollment for this course and batch.");

        var activeCount = await _repository.GetActiveEnrollmentCountForBatchAsync(orgId, batch.Id, cancellationToken);
        if (activeCount >= batch.MaxCapacity)
            throw new BusinessRuleException("BatchCapacityReached", $"Batch '{batch.BatchName}' has reached its maximum capacity ({batch.MaxCapacity}).");

        var today = DateOnly.FromDateTime(_dateTimeProvider.UtcNow);
        var enrollment = TuitionEnrollment.Create(
            orgId,
            student.Id,
            course.Id,
            batch.Id,
            request.FeePlanId,
            request.EnrollmentDate ?? today,
            request.StartDate ?? today,
            request.EndDate);

        await _repository.AddEnrollmentAsync(enrollment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _repository.GetEnrollmentByIdAsync(orgId, enrollment.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionEnrollment), enrollment.Id);
        return MapEnrollment(saved);
    }

    public async Task<TuitionEnrollmentDto> ChangeEnrollmentStatusAsync(Guid id, ChangeEnrollmentStatusRequest request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        if (!Enum.IsDefined(request.Status))
            throw new ValidationException(new Dictionary<string, string[]> { [nameof(request.Status)] = ["Invalid enrollment status."] });

        var enrollment = await _repository.GetEnrollmentByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionEnrollment), id);

        if (request.Status == TuitionEnrollmentStatus.Active &&
            await _repository.ActiveEnrollmentExistsAsync(orgId, enrollment.StudentId, enrollment.CourseId, enrollment.BatchId, cancellationToken))
        {
            throw new BusinessRuleException("DuplicateActiveEnrollment", "An active enrollment already exists for this student, course, and batch.");
        }

        enrollment.ChangeStatus(request.Status, request.EndDate);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var updated = await _repository.GetEnrollmentByIdAsync(orgId, enrollment.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionEnrollment), enrollment.Id);
        return MapEnrollment(updated);
    }

    // ─── Internal Helpers ────────────────────────────────────────────────────

    private async Task<TuitionMasterDto> CreateSimpleMasterAsync<T>(Guid orgId, Func<T> factory, CancellationToken cancellationToken) where T : TuitionMasterEntity
    {
        var entity = factory();
        if (await _repository.MasterNameExistsAsync<T>(orgId, entity.Name, null, cancellationToken))
            throw new BusinessRuleException("DuplicateMasterRecord", $"'{entity.Name}' already exists.");

        await _repository.AddMasterAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapMaster(entity);
    }

    private async Task<TuitionMasterDto> UpdateSimpleMasterAsync<T>(Guid orgId, Guid id, SaveTuitionMasterRequest request, CancellationToken cancellationToken) where T : TuitionMasterEntity
    {
        var entity = await _repository.GetMasterByIdAsync<T>(orgId, id, cancellationToken)
            ?? throw new NotFoundException(typeof(T).Name, id);

        if (await _repository.MasterNameExistsAsync<T>(orgId, request.Name, id, cancellationToken))
            throw new BusinessRuleException("DuplicateMasterRecord", $"'{request.Name.Trim()}' already exists.");

        entity.UpdateBase(request.Name, request.Code, request.DisplayOrder);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapMaster(entity);
    }

    private async Task<TuitionMasterDto> CreateAcademicYearAsync(Guid orgId, SaveTuitionMasterRequest request, CancellationToken cancellationToken)
    {
        if (!request.StartDate.HasValue || !request.EndDate.HasValue)
            throw new ValidationException(new Dictionary<string, string[]> { ["AcademicYear"] = ["StartDate and EndDate are required."] });

        if (await _repository.MasterNameExistsAsync<TuitionAcademicYear>(orgId, request.Name, null, cancellationToken))
            throw new BusinessRuleException("DuplicateMasterRecord", $"'{request.Name.Trim()}' already exists.");

        var entity = TuitionAcademicYear.Create(orgId, request.Name, request.StartDate.Value, request.EndDate.Value, request.IsCurrent ?? false, request.Code, request.DisplayOrder);
        await _repository.AddMasterAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapAcademicYear(entity);
    }

    private async Task<TuitionMasterDto> UpdateAcademicYearAsync(Guid orgId, Guid id, SaveTuitionMasterRequest request, CancellationToken cancellationToken)
    {
        if (!request.StartDate.HasValue || !request.EndDate.HasValue)
            throw new ValidationException(new Dictionary<string, string[]> { ["AcademicYear"] = ["StartDate and EndDate are required."] });

        var entity = await _repository.GetMasterByIdAsync<TuitionAcademicYear>(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionAcademicYear), id);

        if (await _repository.MasterNameExistsAsync<TuitionAcademicYear>(orgId, request.Name, id, cancellationToken))
            throw new BusinessRuleException("DuplicateMasterRecord", $"'{request.Name.Trim()}' already exists.");

        entity.Update(request.Name, request.StartDate.Value, request.EndDate.Value, request.IsCurrent ?? false, request.Code, request.DisplayOrder);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapAcademicYear(entity);
    }

    private async Task<TuitionMasterDto> CreateGradeScaleAsync(Guid orgId, SaveTuitionMasterRequest request, CancellationToken cancellationToken)
    {
        if (await _repository.MasterNameExistsAsync<TuitionGradeScale>(orgId, request.Name, null, cancellationToken))
            throw new BusinessRuleException("DuplicateMasterRecord", $"'{request.Name.Trim()}' already exists.");

        var entity = TuitionGradeScale.Create(orgId, request.Name, request.MinPercentage ?? 0m, request.MaxPercentage ?? 100m, request.Code, request.DisplayOrder);
        await _repository.AddMasterAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapGradeScale(entity);
    }

    private async Task<TuitionMasterDto> UpdateGradeScaleAsync(Guid orgId, Guid id, SaveTuitionMasterRequest request, CancellationToken cancellationToken)
    {
        var entity = await _repository.GetMasterByIdAsync<TuitionGradeScale>(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionGradeScale), id);

        if (await _repository.MasterNameExistsAsync<TuitionGradeScale>(orgId, request.Name, id, cancellationToken))
            throw new BusinessRuleException("DuplicateMasterRecord", $"'{request.Name.Trim()}' already exists.");

        entity.Update(request.Name, request.MinPercentage ?? 0m, request.MaxPercentage ?? 100m, request.Code, request.DisplayOrder);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapGradeScale(entity);
    }

    private async Task<TuitionMasterDto> CreateStudentTypeAsync(Guid orgId, SaveTuitionMasterRequest request, CancellationToken cancellationToken)
    {
        if (await _repository.MasterNameExistsAsync<TuitionStudentType>(orgId, request.Name, null, cancellationToken))
            throw new BusinessRuleException("DuplicateMasterRecord", $"'{request.Name.Trim()}' already exists.");

        var entity = TuitionStudentType.Create(orgId, request.Name, request.RequiresGuardian ?? false, request.Code, request.DisplayOrder);
        await _repository.AddMasterAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapStudentType(entity);
    }

    private async Task<TuitionMasterDto> UpdateStudentTypeAsync(Guid orgId, Guid id, SaveTuitionMasterRequest request, CancellationToken cancellationToken)
    {
        var entity = await _repository.GetMasterByIdAsync<TuitionStudentType>(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionStudentType), id);

        if (await _repository.MasterNameExistsAsync<TuitionStudentType>(orgId, request.Name, id, cancellationToken))
            throw new BusinessRuleException("DuplicateMasterRecord", $"'{request.Name.Trim()}' already exists.");

        entity.Update(request.Name, request.RequiresGuardian ?? false, request.Code, request.DisplayOrder);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapStudentType(entity);
    }

    private async Task<TuitionMasterDto> CreateAttendanceStatusAsync(Guid orgId, SaveTuitionMasterRequest request, CancellationToken cancellationToken)
    {
        if (await _repository.MasterNameExistsAsync<TuitionAttendanceStatus>(orgId, request.Name, null, cancellationToken))
            throw new BusinessRuleException("DuplicateMasterRecord", $"'{request.Name.Trim()}' already exists.");

        var entity = TuitionAttendanceStatus.Create(orgId, request.Name, request.CountsAsPresent ?? true, request.Code, request.DisplayOrder);
        await _repository.AddMasterAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapAttendanceStatus(entity);
    }

    private async Task<TuitionMasterDto> UpdateAttendanceStatusAsync(Guid orgId, Guid id, SaveTuitionMasterRequest request, CancellationToken cancellationToken)
    {
        var entity = await _repository.GetMasterByIdAsync<TuitionAttendanceStatus>(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionAttendanceStatus), id);

        if (await _repository.MasterNameExistsAsync<TuitionAttendanceStatus>(orgId, request.Name, id, cancellationToken))
            throw new BusinessRuleException("DuplicateMasterRecord", $"'{request.Name.Trim()}' already exists.");

        entity.Update(request.Name, request.CountsAsPresent ?? true, request.Code, request.DisplayOrder);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapAttendanceStatus(entity);
    }

    private async Task DeactivateMasterAsync<T>(Guid orgId, Guid id, CancellationToken cancellationToken) where T : TuitionMasterEntity
    {
        var entity = await _repository.GetMasterByIdAsync<T>(orgId, id, cancellationToken)
            ?? throw new NotFoundException(typeof(T).Name, id);

        entity.Deactivate();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<T> RestoreMasterEntityAsync<T>(Guid orgId, Guid id, CancellationToken cancellationToken) where T : TuitionMasterEntity
    {
        var entity = await _repository.GetMasterByIdAsync<T>(orgId, id, cancellationToken)
            ?? throw new NotFoundException(typeof(T).Name, id);

        if (await _repository.MasterNameExistsAsync<T>(orgId, entity.Name, entity.Id, cancellationToken))
            throw new BusinessRuleException("DuplicateMasterRecord", $"An active record named '{entity.Name}' already exists.");

        entity.Restore();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return entity;
    }

    private async Task<T> RequireActiveMasterAsync<T>(Guid orgId, Guid id, string label, CancellationToken cancellationToken) where T : TuitionMasterEntity
    {
        var entity = await _repository.GetMasterByIdAsync<T>(orgId, id, cancellationToken)
            ?? throw new NotFoundException(label, id);

        if (!entity.Status)
            throw new BusinessRuleException("InactiveMasterSelected", $"Selected {label} '{entity.Name}' is inactive and cannot be used.");

        return entity;
    }

    private async Task LinkGuardianInternalAsync(Guid orgId, Guid studentId, AttachGuardianInput input, CancellationToken cancellationToken)
    {
        await RequireActiveMasterAsync<TuitionGuardianRelationship>(orgId, input.RelationshipId, "GuardianRelationship", cancellationToken);

        Guid guardianId;
        if (input.ExistingGuardianId.HasValue && input.ExistingGuardianId.Value != Guid.Empty)
        {
            var existing = await _repository.GetGuardianByIdAsync(orgId, input.ExistingGuardianId.Value, cancellationToken)
                ?? throw new NotFoundException(nameof(TuitionGuardian), input.ExistingGuardianId.Value);
            if (!existing.Status)
                throw new BusinessRuleException("InactiveGuardian", $"Selected guardian '{existing.FullName}' is inactive.");
            guardianId = existing.Id;
        }
        else if (input.NewGuardian is not null)
        {
            ValidateGuardianFields(input.NewGuardian);
            var created = TuitionGuardian.Create(
                orgId,
                input.NewGuardian.FullName,
                input.NewGuardian.PhoneNumber,
                input.NewGuardian.AlternatePhone,
                input.NewGuardian.Email,
                input.NewGuardian.Address,
                input.NewGuardian.Occupation);
            await _repository.AddGuardianAsync(created, cancellationToken);
            guardianId = created.Id;
        }
        else
        {
            throw new ValidationException(new Dictionary<string, string[]> { ["Guardian"] = ["Provide an existing guardian ID or new guardian details."] });
        }

        var link = TuitionStudentGuardian.Create(orgId, studentId, guardianId, input.RelationshipId, input.IsPrimaryContact, input.IsEmergencyContact);
        await _repository.AddStudentGuardianAsync(link, cancellationToken);
    }

    private async Task ValidateBatchReferencesAsync(Guid orgId, SaveBatchRequest request, CancellationToken cancellationToken)
    {
        var course = await _repository.GetCourseByIdAsync(orgId, request.CourseId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionCourse), request.CourseId);
        if (!course.Status)
            throw new BusinessRuleException("InactiveCourse", $"Course '{course.CourseName}' is inactive.");

        await RequireActiveMasterAsync<TuitionAcademicYear>(orgId, request.AcademicYearId, "AcademicYear", cancellationToken);
        await RequireActiveMasterAsync<TuitionBatchType>(orgId, request.BatchTypeId, "BatchType", cancellationToken);

        var branch = await _repository.GetActiveBranchAsync(orgId, request.BranchId, cancellationToken)
            ?? throw new NotFoundException("Branch", request.BranchId);

        if (request.PrimaryTeacherId.HasValue)
        {
            var teacher = await _repository.GetTeacherByIdAsync(orgId, request.PrimaryTeacherId.Value, cancellationToken)
                ?? throw new NotFoundException(nameof(TuitionTeacher), request.PrimaryTeacherId.Value);
            if (!teacher.Status)
                throw new BusinessRuleException("InactiveTeacher", $"Teacher '{teacher.FullName}' is inactive.");
        }

        foreach (var entry in request.Subjects ?? [])
        {
            await RequireActiveMasterAsync<TuitionSubject>(orgId, entry.SubjectId, "Subject", cancellationToken);
            if (entry.TeacherId.HasValue)
            {
                var subTeacher = await _repository.GetTeacherByIdAsync(orgId, entry.TeacherId.Value, cancellationToken)
                    ?? throw new NotFoundException(nameof(TuitionTeacher), entry.TeacherId.Value);
                if (!subTeacher.Status)
                    throw new BusinessRuleException("InactiveTeacher", $"Teacher '{subTeacher.FullName}' is inactive.");
            }
        }
    }

    private static string NormalizeMasterKey(string masterType) => masterType.Trim().ToLowerInvariant();

    private static ValidationException UnknownMasterType(string masterType) =>
        new(new Dictionary<string, string[]> { ["masterType"] = [$"Unsupported master type '{masterType}'."] });

    private static void ValidateMasterRequest(SaveTuitionMasterRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.Name))
            errors["Name"] = ["Name is required."];
        else if (request.Name.Trim().Length > 120)
            errors["Name"] = ["Name cannot exceed 120 characters."];

        if (!string.IsNullOrWhiteSpace(request.Code) && request.Code.Trim().Length > 40)
            errors["Code"] = ["Code cannot exceed 40 characters."];

        if (errors.Count > 0) throw new ValidationException(errors);
    }

    private static void ValidateStudentFields(string name, string phone, string? email, string? address, string? schoolOrCollege)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(name))
            errors["StudentName"] = ["Student name is required."];
        else if (name.Trim().Length > 150)
            errors["StudentName"] = ["Student name cannot exceed 150 characters."];

        if (string.IsNullOrWhiteSpace(phone))
            errors["PhoneNumber"] = ["Phone number is required."];
        else if (phone.Trim().Length > 30)
            errors["PhoneNumber"] = ["Phone number cannot exceed 30 characters."];

        if (!string.IsNullOrWhiteSpace(email))
        {
            if (email.Trim().Length > 256)
                errors["Email"] = ["Email cannot exceed 256 characters."];
            else if (!MailAddress.TryCreate(email.Trim(), out _))
                errors["Email"] = ["Invalid email format."];
        }

        if (!string.IsNullOrWhiteSpace(address) && address.Trim().Length > 350)
            errors["Address"] = ["Address cannot exceed 350 characters."];

        if (!string.IsNullOrWhiteSpace(schoolOrCollege) && schoolOrCollege.Trim().Length > 200)
            errors["SchoolOrCollegeName"] = ["School or college name cannot exceed 200 characters."];

        if (errors.Count > 0) throw new ValidationException(errors);
    }

    private static void ValidateGuardianFields(SaveGuardianRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.FullName))
            errors["FullName"] = ["Guardian full name is required."];
        else if (request.FullName.Trim().Length > 150)
            errors["FullName"] = ["Guardian name cannot exceed 150 characters."];

        if (string.IsNullOrWhiteSpace(request.PhoneNumber))
            errors["PhoneNumber"] = ["Guardian phone number is required."];
        else if (request.PhoneNumber.Trim().Length > 30)
            errors["PhoneNumber"] = ["Phone number cannot exceed 30 characters."];

        if (!string.IsNullOrWhiteSpace(request.Email) && !MailAddress.TryCreate(request.Email.Trim(), out _))
            errors["Email"] = ["Invalid email format."];

        if (errors.Count > 0) throw new ValidationException(errors);
    }

    private static void ValidateCourseFields(SaveCourseRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.CourseCode))
            errors["CourseCode"] = ["Course code is required."];
        else if (request.CourseCode.Trim().Length > 40)
            errors["CourseCode"] = ["Course code cannot exceed 40 characters."];

        if (string.IsNullOrWhiteSpace(request.CourseName))
            errors["CourseName"] = ["Course name is required."];
        else if (request.CourseName.Trim().Length > 150)
            errors["CourseName"] = ["Course name cannot exceed 150 characters."];

        if (request.DefaultMonthlyFee < 0m)
            errors["DefaultMonthlyFee"] = ["Default monthly fee cannot be negative."];

        if (errors.Count > 0) throw new ValidationException(errors);
    }

    private static void ValidateTeacherFields(SaveTeacherRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.TeacherCode))
            errors["TeacherCode"] = ["Teacher code is required."];
        if (string.IsNullOrWhiteSpace(request.FullName))
            errors["FullName"] = ["Teacher name is required."];
        if (string.IsNullOrWhiteSpace(request.PhoneNumber))
            errors["PhoneNumber"] = ["Phone number is required."];
        if (!string.IsNullOrWhiteSpace(request.Email) && !MailAddress.TryCreate(request.Email.Trim(), out _))
            errors["Email"] = ["Invalid email format."];

        if (errors.Count > 0) throw new ValidationException(errors);
    }

    private static void ValidateBatchFields(SaveBatchRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.BatchCode))
            errors["BatchCode"] = ["Batch code is required."];
        if (string.IsNullOrWhiteSpace(request.BatchName))
            errors["BatchName"] = ["Batch name is required."];
        if (request.MaxCapacity <= 0)
            errors["MaxCapacity"] = ["Max capacity must be greater than zero."];

        if (errors.Count > 0) throw new ValidationException(errors);
    }

    // ─── DTO Mappers ─────────────────────────────────────────────────────────

    private static TuitionMasterDto MapMaster(TuitionMasterEntity e) =>
        new(e.Id, e.Name, e.Code, e.DisplayOrder, e.Status);

    private static TuitionMasterDto MapAcademicYear(TuitionAcademicYear e) =>
        new(e.Id, e.Name, e.Code, e.DisplayOrder, e.Status, StartDate: e.StartDate, EndDate: e.EndDate, IsCurrent: e.IsCurrent);

    private static TuitionMasterDto MapGradeScale(TuitionGradeScale e) =>
        new(e.Id, e.Name, e.Code, e.DisplayOrder, e.Status, MinPercentage: e.MinPercentage, MaxPercentage: e.MaxPercentage);

    private static TuitionMasterDto MapStudentType(TuitionStudentType e) =>
        new(e.Id, e.Name, e.Code, e.DisplayOrder, e.Status, RequiresGuardian: e.RequiresGuardian);

    private static TuitionMasterDto MapAttendanceStatus(TuitionAttendanceStatus e) =>
        new(e.Id, e.Name, e.Code, e.DisplayOrder, e.Status, CountsAsPresent: e.CountsAsPresent);

    private static TuitionGuardianDto MapGuardian(TuitionGuardian g) =>
        new(g.Id, g.FullName, g.PhoneNumber, g.AlternatePhone, g.Email, g.Address, g.Occupation, g.Status, g.CreatedAtUtc);

    private static TuitionStudentSummaryDto MapStudentSummary(TuitionStudent s) =>
        new(
            s.Id,
            s.AdmissionNumber,
            s.StudentName,
            s.DateOfBirth,
            s.Gender,
            s.PhoneNumber,
            s.AlternatePhone,
            s.EmergencyContact,
            s.Email,
            s.StudentTypeId,
            s.StudentType?.Name ?? string.Empty,
            s.StudentType?.RequiresGuardian ?? false,
            s.ClassId,
            s.ClassGrade?.Name,
            s.SchoolOrCollegeName,
            s.AdmissionDate,
            s.Notes,
            s.Status,
            s.CreatedAtUtc);

    private static TuitionStudentDetailDto MapStudentDetail(TuitionStudent s) =>
        new(
            s.Id,
            s.AdmissionNumber,
            s.StudentName,
            s.DateOfBirth,
            s.Gender,
            s.PhoneNumber,
            s.AlternatePhone,
            s.EmergencyContact,
            s.Email,
            s.Address,
            s.Notes,
            s.StudentTypeId,
            s.StudentType?.Name ?? string.Empty,
            s.StudentType?.RequiresGuardian ?? false,
            s.ClassId,
            s.ClassGrade?.Name,
            s.SchoolOrCollegeName,
            s.AdmissionDate,
            s.Status,
            s.CreatedAtUtc,
            s.StudentGuardians
                .Where(sg => sg.Status && sg.Guardian is not null)
                .Select(sg => new TuitionStudentGuardianDto(
                    sg.Id,
                    sg.GuardianId,
                    sg.Guardian.FullName,
                    sg.Guardian.PhoneNumber,
                    sg.RelationshipId,
                    sg.Relationship?.Name ?? string.Empty,
                    sg.IsPrimaryContact,
                    sg.IsEmergencyContact))
                .ToList(),
            s.Enrollments
                .OrderByDescending(e => e.EnrollmentDate)
                .Select(MapEnrollment)
                .ToList());

    private static TuitionCourseDto MapCourse(TuitionCourse c) =>
        new(
            c.Id,
            c.CourseCode,
            c.CourseName,
            c.CategoryId,
            c.Category?.Name ?? string.Empty,
            c.LevelId,
            c.Level?.Name ?? string.Empty,
            c.ClassId,
            c.ClassGrade?.Name,
            c.Description,
            c.DefaultMonthlyFee,
            c.Status,
            c.CourseSubjects
                .Select(cs => new TuitionCourseSubjectDto(cs.SubjectId, cs.Subject?.Name ?? string.Empty, cs.Subject?.Code))
                .OrderBy(cs => cs.SubjectName)
                .ToList());

    private static TuitionTeacherDto MapTeacher(TuitionTeacher t) =>
        new(t.Id, t.TeacherCode, t.FullName, t.PhoneNumber, t.Email, t.Qualification, t.Specialization, t.JoiningDate, t.Status);

    private static TuitionBatchDto MapBatch(TuitionBatch b) =>
        new(
            b.Id,
            b.BatchCode,
            b.BatchName,
            b.CourseId,
            b.Course?.CourseName ?? string.Empty,
            b.AcademicYearId,
            b.AcademicYear?.Name ?? string.Empty,
            b.BatchTypeId,
            b.BatchType?.Name ?? string.Empty,
            b.PrimaryTeacherId,
            b.PrimaryTeacher?.FullName,
            b.BranchId,
            b.Branch?.Name ?? string.Empty,
            b.StartDate,
            b.EndDate,
            b.ScheduleSummary,
            b.MaxCapacity,
            b.Enrollments.Count(e => e.EnrollmentStatus == TuitionEnrollmentStatus.Active),
            b.Status,
            b.BatchSubjects
                .Select(bs => new TuitionBatchSubjectDto(bs.SubjectId, bs.Subject?.Name ?? string.Empty, bs.TeacherId, bs.Teacher?.FullName))
                .OrderBy(bs => bs.SubjectName)
                .ToList());

    private static TuitionEnrollmentDto MapEnrollment(TuitionEnrollment e) =>
        new(
            e.Id,
            e.StudentId,
            e.Student?.AdmissionNumber ?? string.Empty,
            e.Student?.StudentName ?? string.Empty,
            e.CourseId,
            e.Course?.CourseName ?? string.Empty,
            e.BatchId,
            e.Batch?.BatchName ?? string.Empty,
            e.FeePlanId,
            e.EnrollmentDate,
            e.StartDate,
            e.EndDate,
            e.EnrollmentStatus);
}
