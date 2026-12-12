using BizFlow360.Domain.Common;

namespace BizFlow360.Domain.Entities.Tuition;

public sealed class TuitionExam : AuditableEntity, IOrganizationScoped
{
    private readonly List<TuitionExamResult> _results = [];

    private TuitionExam() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public string ExamName { get; private set; } = default!;
    public Guid ExamTypeId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid BatchId { get; private set; }
    public Guid? SubjectId { get; private set; }
    public DateOnly ExamDate { get; private set; }
    public decimal MaxMarks { get; private set; }
    public decimal PassMarks { get; private set; }
    public bool Status { get; private set; } = true;
    public byte[] RowVersion { get; private set; } = [];

    public TuitionExamType ExamType { get; private set; } = default!;
    public TuitionCourse Course { get; private set; } = default!;
    public TuitionBatch Batch { get; private set; } = default!;
    public TuitionSubject? Subject { get; private set; }
    public IReadOnlyCollection<TuitionExamResult> Results => _results.AsReadOnly();

    public static TuitionExam Create(
        Guid organizationId,
        string examName,
        Guid examTypeId,
        Guid courseId,
        Guid batchId,
        Guid? subjectId,
        DateOnly examDate,
        decimal maxMarks,
        decimal passMarks)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        if (examTypeId == Guid.Empty)
            throw new BusinessRuleException("ExamTypeRequired", "ExamTypeId is required.");
        if (courseId == Guid.Empty)
            throw new BusinessRuleException("CourseRequired", "CourseId is required.");
        if (batchId == Guid.Empty)
            throw new BusinessRuleException("BatchRequired", "BatchId is required.");

        ArgumentException.ThrowIfNullOrWhiteSpace(examName);

        var max = decimal.Round(maxMarks, 2, MidpointRounding.AwayFromZero);
        var pass = decimal.Round(passMarks, 2, MidpointRounding.AwayFromZero);
        if (max <= 0m)
            throw new BusinessRuleException("InvalidMaxMarks", "Maximum marks must be greater than zero.");
        if (pass < 0m || pass > max)
            throw new BusinessRuleException("InvalidPassMarks", "Pass marks must be between 0 and maximum marks.");

        return new TuitionExam
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            ExamName = examName.Trim(),
            ExamTypeId = examTypeId,
            CourseId = courseId,
            BatchId = batchId,
            SubjectId = subjectId,
            ExamDate = examDate,
            MaxMarks = max,
            PassMarks = pass,
            Status = true
        };
    }

    public void Deactivate()
    {
        if (!Status) return;
        Status = false;
        SetUpdatedAt();
    }

    public void Restore()
    {
        if (Status) return;
        Status = true;
        SetUpdatedAt();
    }
}

public sealed class TuitionExamResult : AuditableEntity, IOrganizationScoped
{
    private TuitionExamResult() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public Guid ExamId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid? EnrollmentId { get; private set; }
    public decimal MarksObtained { get; private set; }
    public decimal Percentage { get; private set; }
    public Guid? GradeId { get; private set; }
    public bool IsPassed { get; private set; }
    public string? Remarks { get; private set; }

    public TuitionExam Exam { get; private set; } = default!;
    public TuitionStudent Student { get; private set; } = default!;
    public TuitionGradeScale? GradeScale { get; private set; }

    public static TuitionExamResult Create(
        Guid organizationId,
        TuitionExam exam,
        Guid studentId,
        Guid? enrollmentId,
        decimal marksObtained,
        Guid? gradeId,
        string? remarks)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        if (studentId == Guid.Empty)
            throw new BusinessRuleException("StudentRequired", "StudentId is required.");

        var marks = decimal.Round(marksObtained, 2, MidpointRounding.AwayFromZero);
        if (marks < 0m || marks > exam.MaxMarks)
            throw new BusinessRuleException("InvalidMarksObtained", $"Marks obtained must be between 0 and {exam.MaxMarks:F2}.");

        var pct = decimal.Round(marks / exam.MaxMarks * 100m, 2, MidpointRounding.AwayFromZero);

        return new TuitionExamResult
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            ExamId = exam.Id,
            StudentId = studentId,
            EnrollmentId = enrollmentId,
            MarksObtained = marks,
            Percentage = pct,
            GradeId = gradeId,
            IsPassed = marks >= exam.PassMarks,
            Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim()
        };
    }

    public void UpdateMarks(TuitionExam exam, decimal marksObtained, Guid? gradeId, string? remarks)
    {
        var marks = decimal.Round(marksObtained, 2, MidpointRounding.AwayFromZero);
        if (marks < 0m || marks > exam.MaxMarks)
            throw new BusinessRuleException("InvalidMarksObtained", $"Marks obtained must be between 0 and {exam.MaxMarks:F2}.");

        MarksObtained = marks;
        Percentage = decimal.Round(marks / exam.MaxMarks * 100m, 2, MidpointRounding.AwayFromZero);
        GradeId = gradeId;
        IsPassed = marks >= exam.PassMarks;
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim();
        SetUpdatedAt();
    }
}
