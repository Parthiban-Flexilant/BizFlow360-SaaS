using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities.Tuition;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Infrastructure.Persistence;

/// <summary>
/// Controlled, idempotent per-organization seeder for Tuition Centre master lookup tables.
/// Inserts missing default rows by Name without overwriting existing or user-modified records.
/// </summary>
public sealed class TuitionMasterSeeder : ITuitionMasterSeeder
{
    private readonly ApplicationDbContext _db;

    public TuitionMasterSeeder(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task SeedDefaultsForOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        if (organizationId == Guid.Empty) return;

        await SeedSimpleAsync(
            organizationId,
            [
                ("School", "SCH", 1),
                ("Competitive", "CMP", 2),
            ],
            name => TuitionCourseCategory.Create(organizationId, name.Name, name.Code, name.Order),
            cancellationToken);

        await SeedSimpleAsync(
            organizationId,
            [
                ("Foundation", "FND", 1),
                ("Beginner", "BEG", 2),
                ("Intermediate", "INT", 3),
                ("Advanced", "ADV", 4),
            ],
            x => TuitionCourseLevel.Create(organizationId, x.Name, x.Code, x.Order),
            cancellationToken);

        await SeedSimpleAsync(
            organizationId,
            Enumerable.Range(1, 12)
                .Select(n => ($"Class {n}", $"CLS{n}", n))
                .Append(("Competitive / Dropper", "COMP", 13))
                .ToArray(),
            x => TuitionClassGrade.Create(organizationId, x.Name, x.Code, x.Order),
            cancellationToken);

        await SeedAcademicYearsAsync(organizationId, cancellationToken);

        await SeedSimpleAsync(
            organizationId,
            [
                ("Regular", "REG", 1),
                ("Weekend", "WKD", 2),
                ("Crash Course", "CRS", 3),
                ("Morning", "MRN", 4),
                ("Evening", "EVN", 5),
                ("Online", "ONL", 6),
            ],
            x => TuitionBatchType.Create(organizationId, x.Name, x.Code, x.Order),
            cancellationToken);

        await SeedSimpleAsync(
            organizationId,
            [
                ("Monthly", "MON", 1),
                ("Term", "TRM", 2),
                ("One-Time", "ONE", 3),
                ("Admission", "ADM", 4),
                ("Material", "MAT", 5),
                ("Custom", "CUS", 6),
            ],
            x => TuitionFeeType.Create(organizationId, x.Name, x.Code, x.Order),
            cancellationToken);

        await SeedSimpleAsync(
            organizationId,
            [
                ("Cash", "CASH", 1),
                ("UPI", "UPI", 2),
                ("Card", "CARD", 3),
                ("Bank Transfer", "BANK", 4),
                ("Cheque", "CHQ", 5),
            ],
            x => TuitionPaymentMethod.Create(organizationId, x.Name, x.Code, x.Order),
            cancellationToken);

        await SeedSimpleAsync(
            organizationId,
            [
                ("Unit Test", "UNIT", 1),
                ("Monthly Test", "MNTH", 2),
                ("Mock Exam", "MOCK", 3),
                ("Mid-Term", "MID", 4),
                ("Final Exam", "FIN", 5),
            ],
            x => TuitionExamType.Create(organizationId, x.Name, x.Code, x.Order),
            cancellationToken);

        await SeedGradeScalesAsync(organizationId, cancellationToken);

        await SeedSimpleAsync(
            organizationId,
            [
                ("Father", "FTH", 1),
                ("Mother", "MTH", 2),
                ("Guardian", "GRD", 3),
                ("Sibling", "SIB", 4),
                ("Spouse", "SPS", 5),
            ],
            x => TuitionGuardianRelationship.Create(organizationId, x.Name, x.Code, x.Order),
            cancellationToken);

        await SeedStudentTypesAsync(organizationId, cancellationToken);
        await SeedAttendanceStatusesAsync(organizationId, cancellationToken);

        await SeedSimpleAsync(
            organizationId,
            [
                ("Tamil", "TAM", 1),
                ("English", "ENG", 2),
                ("Mathematics", "MAT", 3),
                ("Physics", "PHY", 4),
                ("Chemistry", "CHE", 5),
                ("Biology", "BIO", 6),
                ("History", "HIS", 7),
                ("Geography", "GEO", 8),
                ("General Studies", "GS", 9),
                ("Aptitude", "APT", 10),
            ],
            x => TuitionSubject.Create(organizationId, x.Name, x.Code, x.Order),
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedSimpleAsync<T>(
        Guid organizationId,
        (string Name, string Code, int Order)[] items,
        Func<(string Name, string Code, int Order), T> factory,
        CancellationToken cancellationToken) where T : TuitionMasterEntity
    {
        var existingNames = await _db.Set<T>()
            .AsNoTracking()
            .Where(e => e.OrganizationId == organizationId)
            .Select(e => e.Name.ToLower())
            .ToListAsync(cancellationToken);

        var existingSet = new HashSet<string>(existingNames, StringComparer.OrdinalIgnoreCase);

        foreach (var item in items)
        {
            if (!existingSet.Contains(item.Name))
            {
                await _db.Set<T>().AddAsync(factory(item), cancellationToken);
            }
        }
    }

    private async Task SeedAcademicYearsAsync(Guid organizationId, CancellationToken cancellationToken)
    {
        var existing = await _db.TuitionAcademicYears
            .AsNoTracking()
            .Where(e => e.OrganizationId == organizationId)
            .Select(e => e.Name)
            .ToListAsync(cancellationToken);

        var set = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);
        var defaults = new[]
        {
            ("2025-2026", new DateOnly(2025, 6, 1), new DateOnly(2026, 5, 31), false, "AY2526", 1),
            ("2026-2027", new DateOnly(2026, 6, 1), new DateOnly(2027, 5, 31), true, "AY2627", 2),
        };

        foreach (var (name, start, end, isCurrent, code, order) in defaults)
        {
            if (!set.Contains(name))
            {
                await _db.TuitionAcademicYears.AddAsync(
                    TuitionAcademicYear.Create(organizationId, name, start, end, isCurrent, code, order),
                    cancellationToken);
            }
        }
    }

    private async Task SeedGradeScalesAsync(Guid organizationId, CancellationToken cancellationToken)
    {
        var existing = await _db.TuitionGradeScales
            .AsNoTracking()
            .Where(e => e.OrganizationId == organizationId)
            .Select(e => e.Name)
            .ToListAsync(cancellationToken);

        var set = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);
        var defaults = new[]
        {
            ("A+", 90m, 100m, "AP", 1),
            ("A", 80m, 89.99m, "A", 2),
            ("B", 65m, 79.99m, "B", 3),
            ("C", 50m, 64.99m, "C", 4),
            ("Pass", 35m, 49.99m, "P", 5),
            ("Fail", 0m, 34.99m, "F", 6),
        };

        foreach (var (name, min, max, code, order) in defaults)
        {
            if (!set.Contains(name))
            {
                await _db.TuitionGradeScales.AddAsync(
                    TuitionGradeScale.Create(organizationId, name, min, max, code, order),
                    cancellationToken);
            }
        }
    }

    private async Task SeedStudentTypesAsync(Guid organizationId, CancellationToken cancellationToken)
    {
        var existing = await _db.TuitionStudentTypes
            .AsNoTracking()
            .Where(e => e.OrganizationId == organizationId)
            .Select(e => e.Name)
            .ToListAsync(cancellationToken);

        var set = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);
        var defaults = new[]
        {
            ("School", true, "SCH", 1),
            ("Competitive", false, "CMP", 2),
        };

        foreach (var (name, reqGuardian, code, order) in defaults)
        {
            if (!set.Contains(name))
            {
                await _db.TuitionStudentTypes.AddAsync(
                    TuitionStudentType.Create(organizationId, name, reqGuardian, code, order),
                    cancellationToken);
            }
        }
    }

    private async Task SeedAttendanceStatusesAsync(Guid organizationId, CancellationToken cancellationToken)
    {
        var existing = await _db.TuitionAttendanceStatuses
            .AsNoTracking()
            .Where(e => e.OrganizationId == organizationId)
            .Select(e => e.Name)
            .ToListAsync(cancellationToken);

        var set = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);
        var defaults = new[]
        {
            ("Present", true, "P", 1),
            ("Absent", false, "A", 2),
            ("Late", true, "L", 3),
            ("Leave", false, "LV", 4),
        };

        foreach (var (name, countsAsPresent, code, order) in defaults)
        {
            if (!set.Contains(name))
            {
                await _db.TuitionAttendanceStatuses.AddAsync(
                    TuitionAttendanceStatus.Create(organizationId, name, countsAsPresent, code, order),
                    cancellationToken);
            }
        }
    }
}
