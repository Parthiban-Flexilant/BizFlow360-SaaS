using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Entities.Tuition;
using BizFlow360.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Infrastructure.Persistence.Repositories;

/// <summary>
/// Organization-isolated Tuition Centre repository (Phase 1).
/// Every query explicitly filters by OrganizationId in addition to EF Core Global Query Filters.
/// </summary>
public sealed class TuitionPhase1Repository : ITuitionPhase1Repository
{
    private readonly ApplicationDbContext _db;

    public TuitionPhase1Repository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Branch>> GetActiveBranchesAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        return await _db.Branches
            .AsNoTracking()
            .Where(b => b.OrganizationId == organizationId && b.Status == BranchStatus.Active)
            .OrderByDescending(b => b.IsMainBranch)
            .ThenBy(b => b.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Branch?> GetActiveBranchAsync(Guid organizationId, Guid branchId, CancellationToken cancellationToken = default)
    {
        return await _db.Branches
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.OrganizationId == organizationId && b.Id == branchId && b.Status == BranchStatus.Active, cancellationToken);
    }

    public async Task<IReadOnlyList<T>> GetMastersAsync<T>(
        Guid organizationId,
        bool includeInactive,
        string? search,
        CancellationToken cancellationToken = default) where T : TuitionMasterEntity
    {
        var query = _db.Set<T>()
            .AsNoTracking()
            .Where(e => e.OrganizationId == organizationId);

        if (!includeInactive)
            query = query.Where(e => e.Status);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(e => e.Name.Contains(term) || (e.Code != null && e.Code.Contains(term)));
        }

        return await query
            .OrderBy(e => e.DisplayOrder)
            .ThenBy(e => e.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<T?> GetMasterByIdAsync<T>(
        Guid organizationId,
        Guid id,
        CancellationToken cancellationToken = default) where T : TuitionMasterEntity
    {
        return await _db.Set<T>()
            .FirstOrDefaultAsync(e => e.OrganizationId == organizationId && e.Id == id, cancellationToken);
    }

    public async Task<bool> MasterNameExistsAsync<T>(
        Guid organizationId,
        string name,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default) where T : TuitionMasterEntity
    {
        var normalized = name.Trim().ToLowerInvariant();
        return await _db.Set<T>()
            .AsNoTracking()
            .AnyAsync(e =>
                e.OrganizationId == organizationId &&
                e.Name.ToLower() == normalized &&
                (!excludeId.HasValue || e.Id != excludeId.Value),
                cancellationToken);
    }

    public async Task AddMasterAsync<T>(T entity, CancellationToken cancellationToken = default) where T : TuitionMasterEntity
    {
        await _db.Set<T>().AddAsync(entity, cancellationToken);
    }

    public async Task<(IReadOnlyList<TuitionStudent> Items, int TotalCount)> GetStudentsAsync(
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
        CancellationToken cancellationToken = default)
    {
        var query = _db.TuitionStudents
            .AsNoTracking()
            .Where(s => s.OrganizationId == organizationId);

        if (!includeInactive)
            query = query.Where(s => s.Status);

        if (studentTypeId.HasValue)
            query = query.Where(s => s.StudentTypeId == studentTypeId.Value);

        if (classId.HasValue)
            query = query.Where(s => s.ClassId == classId.Value);

        if (courseId.HasValue)
            query = query.Where(s => s.Enrollments.Any(e => e.CourseId == courseId.Value && e.EnrollmentStatus == Domain.Enums.TuitionEnrollmentStatus.Active));

        if (batchId.HasValue)
            query = query.Where(s => s.Enrollments.Any(e => e.BatchId == batchId.Value && e.EnrollmentStatus == Domain.Enums.TuitionEnrollmentStatus.Active));

        if (academicYearId.HasValue)
            query = query.Where(s => s.Enrollments.Any(e => e.Batch != null && e.Batch.AcademicYearId == academicYearId.Value && e.EnrollmentStatus == Domain.Enums.TuitionEnrollmentStatus.Active));

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(s =>
                s.StudentName.Contains(term) ||
                s.AdmissionNumber.Contains(term) ||
                s.PhoneNumber.Contains(term) ||
                (s.Email != null && s.Email.Contains(term)));
        }

        var ordered = sortBy?.ToLowerInvariant() switch
        {
            "name_asc" => query.OrderBy(s => s.StudentName),
            "name_desc" => query.OrderByDescending(s => s.StudentName),
            "admission_asc" => query.OrderBy(s => s.AdmissionNumber),
            _ => query.OrderByDescending(s => s.CreatedAtUtc)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(s => s.StudentType)
            .Include(s => s.ClassGrade)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<TuitionStudent?> GetStudentByIdAsync(Guid organizationId, Guid studentId, CancellationToken cancellationToken = default)
    {
        return await _db.TuitionStudents
            .Where(s => s.OrganizationId == organizationId && s.Id == studentId)
            .Include(s => s.StudentType)
            .Include(s => s.ClassGrade)
            .Include(s => s.StudentGuardians.Where(sg => sg.Status))
                .ThenInclude(sg => sg.Guardian)
            .Include(s => s.StudentGuardians.Where(sg => sg.Status))
                .ThenInclude(sg => sg.Relationship)
            .Include(s => s.Enrollments)
                .ThenInclude(e => e.Course)
            .Include(s => s.Enrollments)
                .ThenInclude(e => e.Batch)
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> StudentAdmissionNumberExistsAsync(Guid organizationId, string admissionNumber, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalized = admissionNumber.Trim().ToUpperInvariant();
        return await _db.TuitionStudents
            .AsNoTracking()
            .AnyAsync(s =>
                s.OrganizationId == organizationId &&
                s.AdmissionNumber == normalized &&
                (!excludeId.HasValue || s.Id != excludeId.Value),
                cancellationToken);
    }

    public async Task AddStudentAsync(TuitionStudent student, CancellationToken cancellationToken = default) =>
        await _db.TuitionStudents.AddAsync(student, cancellationToken);

    public async Task<(IReadOnlyList<TuitionGuardian> Items, int TotalCount)> GetGuardiansAsync(
        Guid organizationId,
        bool includeInactive,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.TuitionGuardians
            .AsNoTracking()
            .Where(g => g.OrganizationId == organizationId);

        if (!includeInactive)
            query = query.Where(g => g.Status);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(g =>
                g.FullName.Contains(term) ||
                g.PhoneNumber.Contains(term) ||
                (g.Email != null && g.Email.Contains(term)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(g => g.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<TuitionGuardian?> GetGuardianByIdAsync(Guid organizationId, Guid guardianId, CancellationToken cancellationToken = default)
    {
        return await _db.TuitionGuardians
            .FirstOrDefaultAsync(g => g.OrganizationId == organizationId && g.Id == guardianId, cancellationToken);
    }

    public async Task AddGuardianAsync(TuitionGuardian guardian, CancellationToken cancellationToken = default) =>
        await _db.TuitionGuardians.AddAsync(guardian, cancellationToken);

    public async Task AddStudentGuardianAsync(TuitionStudentGuardian link, CancellationToken cancellationToken = default) =>
        await _db.TuitionStudentGuardians.AddAsync(link, cancellationToken);

    public async Task<bool> GuardianHasActiveStudentsAsync(Guid organizationId, Guid guardianId, CancellationToken cancellationToken = default)
    {
        return await _db.TuitionStudentGuardians
            .AsNoTracking()
            .AnyAsync(sg =>
                sg.OrganizationId == organizationId &&
                sg.GuardianId == guardianId &&
                sg.Status &&
                sg.Student.Status,
                cancellationToken);
    }

    public async Task<(IReadOnlyList<TuitionCourse> Items, int TotalCount)> GetCoursesAsync(
        Guid organizationId,
        bool includeInactive,
        string? search,
        Guid? categoryId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.TuitionCourses
            .AsNoTracking()
            .Where(c => c.OrganizationId == organizationId);

        if (!includeInactive)
            query = query.Where(c => c.Status);

        if (categoryId.HasValue)
            query = query.Where(c => c.CategoryId == categoryId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c => c.CourseName.Contains(term) || c.CourseCode.Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(c => c.CourseName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(c => c.Category)
            .Include(c => c.Level)
            .Include(c => c.ClassGrade)
            .Include(c => c.CourseSubjects)
                .ThenInclude(cs => cs.Subject)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<TuitionCourse?> GetCourseByIdAsync(Guid organizationId, Guid courseId, CancellationToken cancellationToken = default)
    {
        return await _db.TuitionCourses
            .Where(c => c.OrganizationId == organizationId && c.Id == courseId)
            .Include(c => c.Category)
            .Include(c => c.Level)
            .Include(c => c.ClassGrade)
            .Include(c => c.CourseSubjects)
                .ThenInclude(cs => cs.Subject)
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> CourseCodeExistsAsync(Guid organizationId, string courseCode, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalized = courseCode.Trim().ToUpperInvariant();
        return await _db.TuitionCourses
            .AsNoTracking()
            .AnyAsync(c =>
                c.OrganizationId == organizationId &&
                c.CourseCode == normalized &&
                (!excludeId.HasValue || c.Id != excludeId.Value),
                cancellationToken);
    }

    public async Task AddCourseAsync(TuitionCourse course, CancellationToken cancellationToken = default) =>
        await _db.TuitionCourses.AddAsync(course, cancellationToken);

    public async Task<bool> CourseHasActiveDependenciesAsync(Guid organizationId, Guid courseId, CancellationToken cancellationToken = default)
    {
        return await _db.TuitionBatches
            .AsNoTracking()
            .AnyAsync(b => b.OrganizationId == organizationId && b.CourseId == courseId && b.Status, cancellationToken)
            || await _db.TuitionEnrollments
                .AsNoTracking()
                .AnyAsync(e => e.OrganizationId == organizationId && e.CourseId == courseId && e.EnrollmentStatus == TuitionEnrollmentStatus.Active, cancellationToken);
    }

    public async Task<(IReadOnlyList<TuitionTeacher> Items, int TotalCount)> GetTeachersAsync(
        Guid organizationId,
        bool includeInactive,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.TuitionTeachers
            .AsNoTracking()
            .Where(t => t.OrganizationId == organizationId);

        if (!includeInactive)
            query = query.Where(t => t.Status);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(t =>
                t.FullName.Contains(term) ||
                t.TeacherCode.Contains(term) ||
                t.PhoneNumber.Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(t => t.FullName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<TuitionTeacher?> GetTeacherByIdAsync(Guid organizationId, Guid teacherId, CancellationToken cancellationToken = default) =>
        await _db.TuitionTeachers.FirstOrDefaultAsync(t => t.OrganizationId == organizationId && t.Id == teacherId, cancellationToken);

    public async Task<bool> TeacherCodeExistsAsync(Guid organizationId, string teacherCode, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalized = teacherCode.Trim().ToUpperInvariant();
        return await _db.TuitionTeachers
            .AsNoTracking()
            .AnyAsync(t =>
                t.OrganizationId == organizationId &&
                t.TeacherCode == normalized &&
                (!excludeId.HasValue || t.Id != excludeId.Value),
                cancellationToken);
    }

    public async Task AddTeacherAsync(TuitionTeacher teacher, CancellationToken cancellationToken = default) =>
        await _db.TuitionTeachers.AddAsync(teacher, cancellationToken);

    public async Task<bool> TeacherHasActiveBatchesAsync(Guid organizationId, Guid teacherId, CancellationToken cancellationToken = default) =>
        await _db.TuitionBatches
            .AsNoTracking()
            .AnyAsync(b => b.OrganizationId == organizationId && b.PrimaryTeacherId == teacherId && b.Status, cancellationToken);

    public async Task<(IReadOnlyList<TuitionBatch> Items, int TotalCount)> GetBatchesAsync(
        Guid organizationId,
        bool includeInactive,
        string? search,
        Guid? courseId,
        Guid? academicYearId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.TuitionBatches
            .AsNoTracking()
            .Where(b => b.OrganizationId == organizationId);

        if (!includeInactive)
            query = query.Where(b => b.Status);

        if (courseId.HasValue)
            query = query.Where(b => b.CourseId == courseId.Value);

        if (academicYearId.HasValue)
            query = query.Where(b => b.AcademicYearId == academicYearId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(b => b.BatchName.Contains(term) || b.BatchCode.Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(b => b.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(b => b.Course)
            .Include(b => b.AcademicYear)
            .Include(b => b.BatchType)
            .Include(b => b.PrimaryTeacher)
            .Include(b => b.Branch)
            .Include(b => b.BatchSubjects)
                .ThenInclude(bs => bs.Subject)
            .Include(b => b.BatchSubjects)
                .ThenInclude(bs => bs.Teacher)
            .Include(b => b.Enrollments.Where(e => e.EnrollmentStatus == TuitionEnrollmentStatus.Active))
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<TuitionBatch?> GetBatchByIdAsync(Guid organizationId, Guid batchId, CancellationToken cancellationToken = default)
    {
        return await _db.TuitionBatches
            .Where(b => b.OrganizationId == organizationId && b.Id == batchId)
            .Include(b => b.Course)
            .Include(b => b.AcademicYear)
            .Include(b => b.BatchType)
            .Include(b => b.PrimaryTeacher)
            .Include(b => b.Branch)
            .Include(b => b.BatchSubjects)
                .ThenInclude(bs => bs.Subject)
            .Include(b => b.BatchSubjects)
                .ThenInclude(bs => bs.Teacher)
            .Include(b => b.Enrollments.Where(e => e.EnrollmentStatus == TuitionEnrollmentStatus.Active))
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> BatchCodeExistsAsync(Guid organizationId, string batchCode, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalized = batchCode.Trim().ToUpperInvariant();
        return await _db.TuitionBatches
            .AsNoTracking()
            .AnyAsync(b =>
                b.OrganizationId == organizationId &&
                b.BatchCode == normalized &&
                (!excludeId.HasValue || b.Id != excludeId.Value),
                cancellationToken);
    }

    public async Task AddBatchAsync(TuitionBatch batch, CancellationToken cancellationToken = default) =>
        await _db.TuitionBatches.AddAsync(batch, cancellationToken);

    public async Task<int> GetActiveEnrollmentCountForBatchAsync(Guid organizationId, Guid batchId, CancellationToken cancellationToken = default) =>
        await _db.TuitionEnrollments
            .AsNoTracking()
            .CountAsync(e =>
                e.OrganizationId == organizationId &&
                e.BatchId == batchId &&
                e.EnrollmentStatus == TuitionEnrollmentStatus.Active,
                cancellationToken);

    public async Task<(IReadOnlyList<TuitionEnrollment> Items, int TotalCount)> GetEnrollmentsAsync(
        Guid organizationId,
        Guid? studentId,
        Guid? courseId,
        Guid? batchId,
        int? enrollmentStatus,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.TuitionEnrollments
            .AsNoTracking()
            .Where(e => e.OrganizationId == organizationId);

        if (studentId.HasValue)
            query = query.Where(e => e.StudentId == studentId.Value);
        if (courseId.HasValue)
            query = query.Where(e => e.CourseId == courseId.Value);
        if (batchId.HasValue)
            query = query.Where(e => e.BatchId == batchId.Value);
        if (enrollmentStatus.HasValue)
            query = query.Where(e => (int)e.EnrollmentStatus == enrollmentStatus.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(e => e.EnrollmentDate)
            .ThenByDescending(e => e.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(e => e.Student)
            .Include(e => e.Course)
            .Include(e => e.Batch)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<TuitionEnrollment?> GetEnrollmentByIdAsync(Guid organizationId, Guid enrollmentId, CancellationToken cancellationToken = default) =>
        await _db.TuitionEnrollments
            .Where(e => e.OrganizationId == organizationId && e.Id == enrollmentId)
            .Include(e => e.Student)
            .Include(e => e.Course)
            .Include(e => e.Batch)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> ActiveEnrollmentExistsAsync(
        Guid organizationId,
        Guid studentId,
        Guid courseId,
        Guid batchId,
        CancellationToken cancellationToken = default) =>
        await _db.TuitionEnrollments
            .AsNoTracking()
            .AnyAsync(e =>
                e.OrganizationId == organizationId &&
                e.StudentId == studentId &&
                e.CourseId == courseId &&
                e.BatchId == batchId &&
                e.EnrollmentStatus == TuitionEnrollmentStatus.Active,
                cancellationToken);

    public async Task AddEnrollmentAsync(TuitionEnrollment enrollment, CancellationToken cancellationToken = default) =>
        await _db.TuitionEnrollments.AddAsync(enrollment, cancellationToken);

    public async Task<bool> StudentHasActiveEnrollmentsAsync(Guid organizationId, Guid studentId, CancellationToken cancellationToken = default) =>
        await _db.TuitionEnrollments
            .AsNoTracking()
            .AnyAsync(e =>
                e.OrganizationId == organizationId &&
                e.StudentId == studentId &&
                e.EnrollmentStatus == TuitionEnrollmentStatus.Active,
                cancellationToken);

    public async Task<bool> SubjectHasActiveDependenciesAsync(Guid organizationId, Guid subjectId, CancellationToken cancellationToken = default) =>
        await _db.TuitionCourseSubjects
            .AsNoTracking()
            .AnyAsync(cs => cs.OrganizationId == organizationId && cs.SubjectId == subjectId && cs.Course.Status, cancellationToken)
        || await _db.TuitionBatchSubjects
            .AsNoTracking()
            .AnyAsync(bs => bs.OrganizationId == organizationId && bs.SubjectId == subjectId && bs.Batch.Status, cancellationToken);
}
