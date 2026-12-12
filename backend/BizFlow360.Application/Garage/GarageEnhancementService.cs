using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities.Garage;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Garage;

public sealed record GarageServicePackageDto(
    Guid Id, string Code, string Name, string Category, string? Description,
    decimal DefaultLabourAmount, decimal DefaultPartsAmount, decimal EstimatedHours, bool IsActive);

public sealed record CreateGarageServicePackageRequest(
    string Code, string Name, string Category, string? Description,
    decimal DefaultLabourAmount, decimal DefaultPartsAmount, decimal EstimatedHours);

public sealed record GarageInspectionItemInput(string CheckPoint, string Rating, string? Notes);

public sealed record CreateGarageInspectionRequest(
    Guid JobCardId, string InspectorName, int? OdometerKm, string FuelLevel,
    string OverallCondition, string? SummaryNotes, IReadOnlyList<GarageInspectionItemInput> Items);

public sealed record GarageInspectionItemDto(Guid Id, string CheckPoint, string Rating, string? Notes);

public sealed record GarageVehicleInspectionDto(
    Guid Id, Guid JobCardId, string InspectorName, int? OdometerKm, string FuelLevel,
    string OverallCondition, string? SummaryNotes, DateTime InspectedAtUtc, IReadOnlyList<GarageInspectionItemDto> Items);

public sealed record CreateGarageEstimateRequest(
    Guid JobCardId, decimal EstimatedLabour, decimal EstimatedParts, decimal TaxAmount,
    DateTime? ValidUntilUtc, string? Notes);

public sealed record GarageEstimateDto(
    Guid Id, string EstimateNumber, Guid JobCardId, decimal EstimatedLabour, decimal EstimatedParts,
    decimal TaxAmount, decimal TotalAmount, string Status, DateTime? ValidUntilUtc, DateTime? RespondedAtUtc, string? Notes);

public sealed record CreateGarageReminderRequest(
    Guid CustomerId, Guid VehicleId, string ReminderType, DateTime DueDateUtc, int? DueOdometerKm, string? Notes);

public sealed record GarageServiceReminderDto(
    Guid Id, Guid CustomerId, Guid VehicleId, string ReminderType, DateTime DueDateUtc,
    int? DueOdometerKm, string Status, string? Notes);

public sealed record TechnicianWorkloadDto(string TechnicianName, int OpenJobs, int CompletedJobs, decimal TotalBilled);

public sealed record GarageProDashboardDto(
    int OpenJobs, int InProgressJobs, int WaitingForPartsJobs, int CompletedJobs,
    decimal TotalRevenue, int PendingEstimates, int DueReminders,
    IReadOnlyList<TechnicianWorkloadDto> TechnicianWorkload);

public interface IGarageEnhancementService
{
    Task<IReadOnlyList<GarageServicePackageDto>> GetServicePackagesAsync(bool includeInactive, CancellationToken ct = default);
    Task<GarageServicePackageDto> CreateServicePackageAsync(CreateGarageServicePackageRequest req, CancellationToken ct = default);
    Task<GarageServicePackageDto> SetServicePackageStatusAsync(Guid id, bool active, CancellationToken ct = default);

    Task<IReadOnlyList<GarageVehicleInspectionDto>> GetInspectionsAsync(Guid? jobCardId, CancellationToken ct = default);
    Task<GarageVehicleInspectionDto> CreateInspectionAsync(CreateGarageInspectionRequest req, CancellationToken ct = default);

    Task<IReadOnlyList<GarageEstimateDto>> GetEstimatesAsync(Guid? jobCardId, CancellationToken ct = default);
    Task<GarageEstimateDto> CreateEstimateAsync(CreateGarageEstimateRequest req, CancellationToken ct = default);
    Task<GarageEstimateDto> UpdateEstimateStatusAsync(Guid id, string status, CancellationToken ct = default);

    Task<IReadOnlyList<GarageServiceReminderDto>> GetServiceRemindersAsync(string? status, CancellationToken ct = default);
    Task<GarageServiceReminderDto> CreateServiceReminderAsync(CreateGarageReminderRequest req, CancellationToken ct = default);
    Task<GarageServiceReminderDto> UpdateReminderStatusAsync(Guid id, string status, CancellationToken ct = default);

    Task<GarageProDashboardDto> GetWorkshopDashboardAsync(CancellationToken ct = default);
}

public sealed class GarageEnhancementService : IGarageEnhancementService
{
    private readonly IGarageEnhancementRepository _repo;
    private readonly ICurrentOrganizationService _orgService;
    private readonly IUnitOfWork _uow;

    public GarageEnhancementService(IGarageEnhancementRepository repo, ICurrentOrganizationService orgService, IUnitOfWork uow)
    {
        _repo = repo;
        _orgService = orgService;
        _uow = uow;
    }

    public async Task<IReadOnlyList<GarageServicePackageDto>> GetServicePackagesAsync(bool includeInactive, CancellationToken ct = default)
    {
        var orgId = _orgService.GetCurrentOrganizationId();
        var list = await _repo.GetServicePackagesAsync(orgId, includeInactive, ct);
        return list.Select(p => new GarageServicePackageDto(
            p.Id, p.Code, p.Name, p.Category, p.Description, p.DefaultLabourAmount, p.DefaultPartsAmount, p.EstimatedHours, p.IsActive)).ToList();
    }

    public async Task<GarageServicePackageDto> CreateServicePackageAsync(CreateGarageServicePackageRequest req, CancellationToken ct = default)
    {
        var orgId = _orgService.GetCurrentOrganizationId();
        if (string.IsNullOrWhiteSpace(req.Code)) throw new BusinessRuleException("PackageCodeRequired", "Service package code is required.");
        if (string.IsNullOrWhiteSpace(req.Name)) throw new BusinessRuleException("PackageNameRequired", "Service package name is required.");
        if (await _repo.ServicePackageCodeExistsAsync(orgId, req.Code, ct))
            throw new BusinessRuleException("DuplicatePackageCode", $"Package code '{req.Code.Trim().ToUpperInvariant()}' already exists.");

        var pkg = GarageServicePackage.Create(orgId, req.Code, req.Name, req.Category, req.Description, req.DefaultLabourAmount, req.DefaultPartsAmount, req.EstimatedHours);
        await _repo.AddServicePackageAsync(pkg, ct);
        await _uow.SaveChangesAsync(ct);
        return new GarageServicePackageDto(pkg.Id, pkg.Code, pkg.Name, pkg.Category, pkg.Description, pkg.DefaultLabourAmount, pkg.DefaultPartsAmount, pkg.EstimatedHours, pkg.IsActive);
    }

    public async Task<GarageServicePackageDto> SetServicePackageStatusAsync(Guid id, bool active, CancellationToken ct = default)
    {
        var orgId = _orgService.GetCurrentOrganizationId();
        var pkg = await _repo.GetServicePackageByIdAsync(orgId, id, ct) ?? throw new NotFoundException(nameof(GarageServicePackage), id);
        pkg.SetActive(active);
        await _uow.SaveChangesAsync(ct);
        return new GarageServicePackageDto(pkg.Id, pkg.Code, pkg.Name, pkg.Category, pkg.Description, pkg.DefaultLabourAmount, pkg.DefaultPartsAmount, pkg.EstimatedHours, pkg.IsActive);
    }

    public async Task<IReadOnlyList<GarageVehicleInspectionDto>> GetInspectionsAsync(Guid? jobCardId, CancellationToken ct = default)
    {
        var orgId = _orgService.GetCurrentOrganizationId();
        var list = await _repo.GetInspectionsAsync(orgId, jobCardId, ct);
        return list.Select(i => new GarageVehicleInspectionDto(
            i.Id, i.JobCardId, i.InspectorName, i.OdometerKm, i.FuelLevel, i.OverallCondition, i.SummaryNotes, i.InspectedAtUtc,
            i.Items.Select(x => new GarageInspectionItemDto(x.Id, x.CheckPoint, x.Rating, x.Notes)).ToList())).ToList();
    }

    public async Task<GarageVehicleInspectionDto> CreateInspectionAsync(CreateGarageInspectionRequest req, CancellationToken ct = default)
    {
        var orgId = _orgService.GetCurrentOrganizationId();
        var jobCard = await _repo.GetJobCardAsync(orgId, req.JobCardId, ct) ?? throw new NotFoundException(nameof(GarageJobCard), req.JobCardId);
        if (string.IsNullOrWhiteSpace(req.InspectorName)) throw new BusinessRuleException("InspectorRequired", "Inspector name is required.");

        var insp = GarageVehicleInspection.Create(orgId, jobCard.Id, req.InspectorName, req.OdometerKm, req.FuelLevel, req.OverallCondition, req.SummaryNotes);
        foreach (var item in req.Items ?? Array.Empty<GarageInspectionItemInput>())
        {
            if (!string.IsNullOrWhiteSpace(item.CheckPoint))
                insp.Items.Add(GarageInspectionItem.Create(orgId, insp.Id, item.CheckPoint, item.Rating, item.Notes));
        }

        await _repo.AddInspectionAsync(insp, ct);
        await _uow.SaveChangesAsync(ct);
        return new GarageVehicleInspectionDto(
            insp.Id, insp.JobCardId, insp.InspectorName, insp.OdometerKm, insp.FuelLevel, insp.OverallCondition, insp.SummaryNotes, insp.InspectedAtUtc,
            insp.Items.Select(x => new GarageInspectionItemDto(x.Id, x.CheckPoint, x.Rating, x.Notes)).ToList());
    }

    public async Task<IReadOnlyList<GarageEstimateDto>> GetEstimatesAsync(Guid? jobCardId, CancellationToken ct = default)
    {
        var orgId = _orgService.GetCurrentOrganizationId();
        var list = await _repo.GetEstimatesAsync(orgId, jobCardId, ct);
        return list.Select(e => new GarageEstimateDto(
            e.Id, e.EstimateNumber, e.JobCardId, e.EstimatedLabour, e.EstimatedParts, e.TaxAmount, e.TotalAmount, e.Status, e.ValidUntilUtc, e.RespondedAtUtc, e.Notes)).ToList();
    }

    public async Task<GarageEstimateDto> CreateEstimateAsync(CreateGarageEstimateRequest req, CancellationToken ct = default)
    {
        var orgId = _orgService.GetCurrentOrganizationId();
        var jobCard = await _repo.GetJobCardAsync(orgId, req.JobCardId, ct) ?? throw new NotFoundException(nameof(GarageJobCard), req.JobCardId);
        var estNo = $"EST-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
        var est = GarageEstimate.Create(orgId, estNo, jobCard.Id, req.EstimatedLabour, req.EstimatedParts, req.TaxAmount, req.ValidUntilUtc, req.Notes);
        await _repo.AddEstimateAsync(est, ct);
        await _uow.SaveChangesAsync(ct);
        return new GarageEstimateDto(est.Id, est.EstimateNumber, est.JobCardId, est.EstimatedLabour, est.EstimatedParts, est.TaxAmount, est.TotalAmount, est.Status, est.ValidUntilUtc, est.RespondedAtUtc, est.Notes);
    }

    public async Task<GarageEstimateDto> UpdateEstimateStatusAsync(Guid id, string status, CancellationToken ct = default)
    {
        var orgId = _orgService.GetCurrentOrganizationId();
        if (status is not ("Sent" or "Approved" or "Declined"))
            throw new BusinessRuleException("InvalidEstimateStatus", "Status must be Sent, Approved, or Declined.");
        var est = await _repo.GetEstimateByIdAsync(orgId, id, ct) ?? throw new NotFoundException(nameof(GarageEstimate), id);
        est.UpdateStatus(status);
        await _uow.SaveChangesAsync(ct);
        return new GarageEstimateDto(est.Id, est.EstimateNumber, est.JobCardId, est.EstimatedLabour, est.EstimatedParts, est.TaxAmount, est.TotalAmount, est.Status, est.ValidUntilUtc, est.RespondedAtUtc, est.Notes);
    }

    public async Task<IReadOnlyList<GarageServiceReminderDto>> GetServiceRemindersAsync(string? status, CancellationToken ct = default)
    {
        var orgId = _orgService.GetCurrentOrganizationId();
        var list = await _repo.GetServiceRemindersAsync(orgId, status, ct);
        return list.Select(r => new GarageServiceReminderDto(r.Id, r.CustomerId, r.VehicleId, r.ReminderType, r.DueDateUtc, r.DueOdometerKm, r.Status, r.Notes)).ToList();
    }

    public async Task<GarageServiceReminderDto> CreateServiceReminderAsync(CreateGarageReminderRequest req, CancellationToken ct = default)
    {
        var orgId = _orgService.GetCurrentOrganizationId();
        var customer = await _repo.GetCustomerAsync(orgId, req.CustomerId, ct) ?? throw new NotFoundException(nameof(GarageCustomer), req.CustomerId);
        var vehicle = await _repo.GetVehicleAsync(orgId, req.VehicleId, ct) ?? throw new NotFoundException(nameof(GarageVehicle), req.VehicleId);
        if (vehicle.CustomerId != customer.Id)
            throw new BusinessRuleException("VehicleCustomerMismatch", "Vehicle does not belong to the selected customer.");

        var reminder = GarageServiceReminder.Create(orgId, customer.Id, vehicle.Id, req.ReminderType, req.DueDateUtc, req.DueOdometerKm, req.Notes);
        await _repo.AddServiceReminderAsync(reminder, ct);
        await _uow.SaveChangesAsync(ct);
        return new GarageServiceReminderDto(reminder.Id, reminder.CustomerId, reminder.VehicleId, reminder.ReminderType, reminder.DueDateUtc, reminder.DueOdometerKm, reminder.Status, reminder.Notes);
    }

    public async Task<GarageServiceReminderDto> UpdateReminderStatusAsync(Guid id, string status, CancellationToken ct = default)
    {
        var orgId = _orgService.GetCurrentOrganizationId();
        if (status is not ("Pending" or "Sent" or "Completed" or "Dismissed"))
            throw new BusinessRuleException("InvalidReminderStatus", "Status must be Pending, Sent, Completed, or Dismissed.");
        var reminder = await _repo.GetServiceReminderByIdAsync(orgId, id, ct) ?? throw new NotFoundException(nameof(GarageServiceReminder), id);
        reminder.SetStatus(status);
        await _uow.SaveChangesAsync(ct);
        return new GarageServiceReminderDto(reminder.Id, reminder.CustomerId, reminder.VehicleId, reminder.ReminderType, reminder.DueDateUtc, reminder.DueOdometerKm, reminder.Status, reminder.Notes);
    }

    public async Task<GarageProDashboardDto> GetWorkshopDashboardAsync(CancellationToken ct = default)
    {
        var orgId = _orgService.GetCurrentOrganizationId();
        var jobs = await _repo.GetAllJobCardsForDashboardAsync(orgId, ct);
        var estimates = await _repo.GetEstimatesAsync(orgId, null, ct);
        var reminders = await _repo.GetServiceRemindersAsync(orgId, "Pending", ct);

        var techWorkload = jobs
            .Where(j => !string.IsNullOrWhiteSpace(j.TechnicianName))
            .GroupBy(j => j.TechnicianName!.Trim())
            .Select(g => new TechnicianWorkloadDto(
                g.Key,
                g.Count(x => x.Status is GarageJobCardStatus.Open or GarageJobCardStatus.InProgress or GarageJobCardStatus.WaitingForParts),
                g.Count(x => x.Status is GarageJobCardStatus.Completed or GarageJobCardStatus.Delivered),
                g.Sum(x => x.GrandTotal)))
            .OrderByDescending(t => t.OpenJobs)
            .ToList();

        return new GarageProDashboardDto(
            jobs.Count(j => j.Status == GarageJobCardStatus.Open),
            jobs.Count(j => j.Status == GarageJobCardStatus.InProgress),
            jobs.Count(j => j.Status == GarageJobCardStatus.WaitingForParts),
            jobs.Count(j => j.Status is GarageJobCardStatus.Completed or GarageJobCardStatus.Delivered),
            jobs.Where(j => j.Status != GarageJobCardStatus.Cancelled).Sum(j => j.GrandTotal),
            estimates.Count(e => e.Status is "Draft" or "Sent"),
            reminders.Count(r => r.DueDateUtc <= DateTime.UtcNow.AddDays(7)),
            techWorkload);
    }
}