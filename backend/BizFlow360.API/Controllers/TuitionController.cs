using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Tuition;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

[ApiController]
[Route("api/tuition")]
[Authorize(Policy = "RequireOrganization")]
[Produces("application/json")]
public sealed class TuitionController : ControllerBase
{
    private readonly ITuitionPhase1Service _service;

    public TuitionController(ITuitionPhase1Service service)
    {
        _service = service;
    }

    // ─── Branches & Master Seeding ───────────────────────────────────────────

    [HttpGet("branches")]
    public async Task<IActionResult> GetBranches(CancellationToken cancellationToken) =>
        Ok(ApiResponse<IReadOnlyList<TuitionBranchDto>>.Ok(await _service.GetBranchesAsync(cancellationToken)));

    [HttpPost("masters/seed-defaults")]
    public async Task<IActionResult> SeedDefaults(CancellationToken cancellationToken)
    {
        await _service.SeedDefaultMastersAsync(cancellationToken);
        return Ok(ApiResponse.Ok("Default tuition master data seeded."));
    }

    // ─── Master Data Endpoints ───────────────────────────────────────────────

    [HttpGet("masters/{masterType}")]
    public async Task<IActionResult> GetMasters(
        string masterType,
        [FromQuery] bool includeInactive = false,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default) =>
        Ok(ApiResponse<IReadOnlyList<TuitionMasterDto>>.Ok(
            await _service.GetMastersAsync(masterType, includeInactive, search, cancellationToken)));

    [HttpPost("masters/{masterType}")]
    public async Task<IActionResult> CreateMaster(
        string masterType,
        [FromBody] SaveTuitionMasterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _service.CreateMasterAsync(masterType, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<TuitionMasterDto>.Ok(result, "Master record created."));
    }

    [HttpPut("masters/{masterType}/{id:guid}")]
    public async Task<IActionResult> UpdateMaster(
        string masterType,
        Guid id,
        [FromBody] SaveTuitionMasterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _service.UpdateMasterAsync(masterType, id, request, cancellationToken);
        return Ok(ApiResponse<TuitionMasterDto>.Ok(result, "Master record updated."));
    }

    [HttpDelete("masters/{masterType}/{id:guid}")]
    public async Task<IActionResult> SoftDeleteMaster(string masterType, Guid id, CancellationToken cancellationToken)
    {
        await _service.SoftDeleteMasterAsync(masterType, id, cancellationToken);
        return Ok(ApiResponse.Ok("Master record deactivated."));
    }

    [HttpPost("masters/{masterType}/{id:guid}/restore")]
    public async Task<IActionResult> RestoreMaster(string masterType, Guid id, CancellationToken cancellationToken)
    {
        var result = await _service.RestoreMasterAsync(masterType, id, cancellationToken);
        return Ok(ApiResponse<TuitionMasterDto>.Ok(result, "Master record restored."));
    }

    // Convenience route aliases requested in specification
    [HttpGet("subjects")]
    public Task<IActionResult> GetSubjects([FromQuery] bool includeInactive = false, [FromQuery] string? search = null, CancellationToken ct = default) =>
        GetMasters("subjects", includeInactive, search, ct);

    [HttpGet("course-categories")]
    public Task<IActionResult> GetCourseCategories([FromQuery] bool includeInactive = false, [FromQuery] string? search = null, CancellationToken ct = default) =>
        GetMasters("course-categories", includeInactive, search, ct);

    [HttpGet("classes")]
    public Task<IActionResult> GetClasses([FromQuery] bool includeInactive = false, [FromQuery] string? search = null, CancellationToken ct = default) =>
        GetMasters("classes", includeInactive, search, ct);

    [HttpGet("academic-years")]
    public Task<IActionResult> GetAcademicYears([FromQuery] bool includeInactive = false, [FromQuery] string? search = null, CancellationToken ct = default) =>
        GetMasters("academic-years", includeInactive, search, ct);

    // ─── Students & Guardians ────────────────────────────────────────────────

    [HttpGet("students")]
    public async Task<IActionResult> GetStudents(
        [FromQuery] bool includeInactive = false,
        [FromQuery] string? search = null,
        [FromQuery] Guid? studentTypeId = null,
        [FromQuery] Guid? classId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] Guid? courseId = null,
        [FromQuery] Guid? batchId = null,
        [FromQuery] Guid? academicYearId = null,
        [FromQuery] string? sortBy = null,
        CancellationToken cancellationToken = default) =>
        Ok(ApiResponse<TuitionPagedResult<TuitionStudentSummaryDto>>.Ok(
            await _service.GetStudentsAsync(includeInactive, search, studentTypeId, classId, page, pageSize, courseId, batchId, academicYearId, sortBy, cancellationToken)));

    [HttpGet("students/{id:guid}")]
    public async Task<IActionResult> GetStudentById(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionStudentDetailDto>.Ok(await _service.GetStudentByIdAsync(id, cancellationToken)));

    [HttpPost("students")]
    public async Task<IActionResult> CreateStudent([FromBody] CreateStudentRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.CreateStudentAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetStudentById), new { id = result.Id }, ApiResponse<TuitionStudentDetailDto>.Ok(result, "Student created."));
    }

    [HttpPut("students/{id:guid}")]
    public async Task<IActionResult> UpdateStudent(Guid id, [FromBody] UpdateStudentRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.UpdateStudentAsync(id, request, cancellationToken);
        return Ok(ApiResponse<TuitionStudentDetailDto>.Ok(result, "Student updated."));
    }

    [HttpDelete("students/{id:guid}")]
    public async Task<IActionResult> SoftDeleteStudent(Guid id, CancellationToken cancellationToken)
    {
        await _service.SoftDeleteStudentAsync(id, cancellationToken);
        return Ok(ApiResponse.Ok("Student deactivated."));
    }

    [HttpPost("students/{id:guid}/restore")]
    public async Task<IActionResult> RestoreStudent(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionStudentDetailDto>.Ok(await _service.RestoreStudentAsync(id, cancellationToken), "Student restored."));

    [HttpPost("students/{id:guid}/guardians")]
    public async Task<IActionResult> AttachGuardian(Guid id, [FromBody] AttachGuardianInput request, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionStudentDetailDto>.Ok(await _service.AttachGuardianToStudentAsync(id, request, cancellationToken), "Guardian linked."));

    [HttpDelete("students/{id:guid}/guardians/{guardianId:guid}")]
    public async Task<IActionResult> DetachGuardian(Guid id, Guid guardianId, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionStudentDetailDto>.Ok(await _service.DetachGuardianFromStudentAsync(id, guardianId, cancellationToken), "Guardian unlinked."));

    [HttpGet("guardians")]
    public async Task<IActionResult> GetGuardians(
        [FromQuery] bool includeInactive = false,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(ApiResponse<TuitionPagedResult<TuitionGuardianDto>>.Ok(
            await _service.GetGuardiansAsync(includeInactive, search, page, pageSize, cancellationToken)));

    [HttpPost("guardians")]
    public async Task<IActionResult> CreateGuardian([FromBody] SaveGuardianRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.CreateGuardianAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<TuitionGuardianDto>.Ok(result, "Guardian created."));
    }

    [HttpPut("guardians/{id:guid}")]
    public async Task<IActionResult> UpdateGuardian(Guid id, [FromBody] SaveGuardianRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionGuardianDto>.Ok(await _service.UpdateGuardianAsync(id, request, cancellationToken), "Guardian updated."));

    [HttpDelete("guardians/{id:guid}")]
    public async Task<IActionResult> SoftDeleteGuardian(Guid id, CancellationToken cancellationToken)
    {
        await _service.SoftDeleteGuardianAsync(id, cancellationToken);
        return Ok(ApiResponse.Ok("Guardian deactivated."));
    }

    [HttpPost("guardians/{id:guid}/restore")]
    public async Task<IActionResult> RestoreGuardian(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionGuardianDto>.Ok(await _service.RestoreGuardianAsync(id, cancellationToken), "Guardian restored."));

    // ─── Courses, Teachers, Batches & Enrollments ────────────────────────────

    [HttpGet("courses")]
    public async Task<IActionResult> GetCourses(
        [FromQuery] bool includeInactive = false,
        [FromQuery] string? search = null,
        [FromQuery] Guid? categoryId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(ApiResponse<TuitionPagedResult<TuitionCourseDto>>.Ok(
            await _service.GetCoursesAsync(includeInactive, search, categoryId, page, pageSize, cancellationToken)));

    [HttpPost("courses")]
    public async Task<IActionResult> CreateCourse([FromBody] SaveCourseRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.CreateCourseAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<TuitionCourseDto>.Ok(result, "Course created."));
    }

    [HttpPut("courses/{id:guid}")]
    public async Task<IActionResult> UpdateCourse(Guid id, [FromBody] SaveCourseRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionCourseDto>.Ok(await _service.UpdateCourseAsync(id, request, cancellationToken), "Course updated."));

    [HttpDelete("courses/{id:guid}")]
    public async Task<IActionResult> SoftDeleteCourse(Guid id, CancellationToken cancellationToken)
    {
        await _service.SoftDeleteCourseAsync(id, cancellationToken);
        return Ok(ApiResponse.Ok("Course deactivated."));
    }

    [HttpPost("courses/{id:guid}/restore")]
    public async Task<IActionResult> RestoreCourse(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionCourseDto>.Ok(await _service.RestoreCourseAsync(id, cancellationToken), "Course restored."));

    [HttpGet("teachers")]
    public async Task<IActionResult> GetTeachers(
        [FromQuery] bool includeInactive = false,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(ApiResponse<TuitionPagedResult<TuitionTeacherDto>>.Ok(
            await _service.GetTeachersAsync(includeInactive, search, page, pageSize, cancellationToken)));

    [HttpPost("teachers")]
    public async Task<IActionResult> CreateTeacher([FromBody] SaveTeacherRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.CreateTeacherAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<TuitionTeacherDto>.Ok(result, "Teacher created."));
    }

    [HttpPut("teachers/{id:guid}")]
    public async Task<IActionResult> UpdateTeacher(Guid id, [FromBody] SaveTeacherRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionTeacherDto>.Ok(await _service.UpdateTeacherAsync(id, request, cancellationToken), "Teacher updated."));

    [HttpDelete("teachers/{id:guid}")]
    public async Task<IActionResult> SoftDeleteTeacher(Guid id, CancellationToken cancellationToken)
    {
        await _service.SoftDeleteTeacherAsync(id, cancellationToken);
        return Ok(ApiResponse.Ok("Teacher deactivated."));
    }

    [HttpPost("teachers/{id:guid}/restore")]
    public async Task<IActionResult> RestoreTeacher(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionTeacherDto>.Ok(await _service.RestoreTeacherAsync(id, cancellationToken), "Teacher restored."));

    [HttpGet("batches")]
    public async Task<IActionResult> GetBatches(
        [FromQuery] bool includeInactive = false,
        [FromQuery] string? search = null,
        [FromQuery] Guid? courseId = null,
        [FromQuery] Guid? academicYearId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(ApiResponse<TuitionPagedResult<TuitionBatchDto>>.Ok(
            await _service.GetBatchesAsync(includeInactive, search, courseId, academicYearId, page, pageSize, cancellationToken)));

    [HttpPost("batches")]
    public async Task<IActionResult> CreateBatch([FromBody] SaveBatchRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.CreateBatchAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<TuitionBatchDto>.Ok(result, "Batch created."));
    }

    [HttpPut("batches/{id:guid}")]
    public async Task<IActionResult> UpdateBatch(Guid id, [FromBody] SaveBatchRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionBatchDto>.Ok(await _service.UpdateBatchAsync(id, request, cancellationToken), "Batch updated."));

    [HttpDelete("batches/{id:guid}")]
    public async Task<IActionResult> SoftDeleteBatch(Guid id, CancellationToken cancellationToken)
    {
        await _service.SoftDeleteBatchAsync(id, cancellationToken);
        return Ok(ApiResponse.Ok("Batch deactivated."));
    }

    [HttpPost("batches/{id:guid}/restore")]
    public async Task<IActionResult> RestoreBatch(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionBatchDto>.Ok(await _service.RestoreBatchAsync(id, cancellationToken), "Batch restored."));

    [HttpGet("enrollments")]
    public async Task<IActionResult> GetEnrollments(
        [FromQuery] Guid? studentId = null,
        [FromQuery] Guid? courseId = null,
        [FromQuery] Guid? batchId = null,
        [FromQuery] int? enrollmentStatus = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(ApiResponse<TuitionPagedResult<TuitionEnrollmentDto>>.Ok(
            await _service.GetEnrollmentsAsync(studentId, courseId, batchId, enrollmentStatus, page, pageSize, cancellationToken)));

    [HttpPost("enrollments")]
    public async Task<IActionResult> CreateEnrollment([FromBody] CreateEnrollmentRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.CreateEnrollmentAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<TuitionEnrollmentDto>.Ok(result, "Enrollment created."));
    }

    [HttpPatch("enrollments/{id:guid}/status")]
    public async Task<IActionResult> ChangeEnrollmentStatus(Guid id, [FromBody] ChangeEnrollmentStatusRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionEnrollmentDto>.Ok(await _service.ChangeEnrollmentStatusAsync(id, request, cancellationToken), "Enrollment status updated."));
}
