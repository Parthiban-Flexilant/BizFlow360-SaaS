using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities.Garage;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Garage;

public sealed class GarageService : IGarageService
{
    private readonly IGarageRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentOrganizationService _currentOrgService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public GarageService(
        IGarageRepository repository,
        IUnitOfWork unitOfWork,
        ICurrentOrganizationService currentOrgService,
        IDateTimeProvider dateTimeProvider)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _currentOrgService = currentOrgService;
        _dateTimeProvider = dateTimeProvider;
    }

    private Guid RequireOrganizationId()
    {
        return _currentOrgService.GetCurrentOrganizationId();
    }

    public async Task<IReadOnlyList<GarageBranchDto>> GetBranchesAsync(CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var branches = await _repository.GetBranchesAsync(orgId, cancellationToken);
        return branches.Select(b => new GarageBranchDto(b.Id, b.Name, b.BranchCode, b.IsMainBranch)).ToList();
    }

    public async Task<GaragePagedResult<GarageCustomerDto>> GetCustomersAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var (items, totalCount) = await _repository.GetCustomersAsync(orgId, search, page, pageSize, cancellationToken);
        var dtos = items.Select(c => MapCustomer(c, includeVehicles: true)).ToList();
        return new GaragePagedResult<GarageCustomerDto>(dtos, totalCount, page, pageSize);
    }

    public async Task<GarageCustomerDto> GetCustomerByIdAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var customer = await _repository.GetCustomerByIdAsync(orgId, customerId, cancellationToken)
            ?? throw new NotFoundException(nameof(GarageCustomer), customerId);

        return MapCustomer(customer, includeVehicles: true);
    }

    public async Task<GarageCustomerDto> CreateCustomerAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        ValidateCustomerFields(request.Name, request.Phone);

        var customer = GarageCustomer.Create(
            orgId,
            request.Name,
            request.Phone,
            request.Email,
            request.Address,
            request.Notes);

        await _repository.AddCustomerAsync(customer, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapCustomer(customer, includeVehicles: true);
    }

    public async Task<GarageCustomerDto> UpdateCustomerAsync(
        Guid customerId,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        ValidateCustomerFields(request.Name, request.Phone);

        var customer = await _repository.GetCustomerByIdAsync(orgId, customerId, cancellationToken)
            ?? throw new NotFoundException(nameof(GarageCustomer), customerId);

        customer.Update(request.Name, request.Phone, request.Email, request.Address, request.Notes);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapCustomer(customer, includeVehicles: true);
    }

    public async Task<IReadOnlyList<GarageVehicleDto>> GetVehiclesByCustomerAsync(
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var customer = await _repository.GetCustomerByIdAsync(orgId, customerId, cancellationToken)
            ?? throw new NotFoundException(nameof(GarageCustomer), customerId);

        var vehicles = await _repository.GetVehiclesByCustomerAsync(orgId, customer.Id, cancellationToken);
        return vehicles.Select(MapVehicle).ToList();
    }

    public async Task<GarageVehicleDto> CreateVehicleAsync(
        CreateVehicleRequest request,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        ValidateVehicleFields(request.RegistrationNumber, request.Make, request.Model, request.Year);

        var customer = await _repository.GetCustomerByIdAsync(orgId, request.CustomerId, cancellationToken)
            ?? throw new NotFoundException(nameof(GarageCustomer), request.CustomerId);

        var normalizedReg = GarageVehicle.NormalizeRegistration(request.RegistrationNumber);
        if (await _repository.VehicleRegistrationExistsAsync(orgId, normalizedReg, null, cancellationToken))
        {
            throw new BusinessRuleException(
                "DuplicateVehicleRegistration",
                $"A vehicle with registration '{normalizedReg}' already exists in this organization.");
        }

        var vehicle = GarageVehicle.Create(
            orgId,
            customer.Id,
            normalizedReg,
            request.Make,
            request.Model,
            request.Year,
            request.FuelType);

        await _repository.AddVehicleAsync(vehicle, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapVehicle(vehicle);
    }

    public async Task<GarageVehicleDto> UpdateVehicleAsync(
        Guid vehicleId,
        UpdateVehicleRequest request,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        ValidateVehicleFields(request.RegistrationNumber, request.Make, request.Model, request.Year);

        var vehicle = await _repository.GetVehicleByIdAsync(orgId, vehicleId, cancellationToken)
            ?? throw new NotFoundException(nameof(GarageVehicle), vehicleId);

        var normalizedReg = GarageVehicle.NormalizeRegistration(request.RegistrationNumber);
        if (await _repository.VehicleRegistrationExistsAsync(orgId, normalizedReg, vehicle.Id, cancellationToken))
        {
            throw new BusinessRuleException(
                "DuplicateVehicleRegistration",
                $"A vehicle with registration '{normalizedReg}' already exists in this organization.");
        }

        vehicle.Update(normalizedReg, request.Make, request.Model, request.Year, request.FuelType);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapVehicle(vehicle);
    }

    public async Task<IReadOnlyList<GarageJobCardSummaryDto>> GetVehicleHistoryAsync(
        Guid vehicleId,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var vehicle = await _repository.GetVehicleByIdAsync(orgId, vehicleId, cancellationToken)
            ?? throw new NotFoundException(nameof(GarageVehicle), vehicleId);

        var jobCards = await _repository.GetJobCardsByVehicleAsync(orgId, vehicle.Id, cancellationToken);
        return jobCards.Select(MapJobCardSummary).ToList();
    }

    public async Task<GaragePagedResult<GarageJobCardSummaryDto>> GetJobCardsAsync(
        GarageJobCardStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var (items, totalCount) = await _repository.GetJobCardsAsync(orgId, status, search, page, pageSize, cancellationToken);
        var dtos = items.Select(MapJobCardSummary).ToList();
        return new GaragePagedResult<GarageJobCardSummaryDto>(dtos, totalCount, page, pageSize);
    }

    public async Task<GarageJobCardDetailDto> GetJobCardByIdAsync(
        Guid jobCardId,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var jobCard = await _repository.GetJobCardByIdAsync(orgId, jobCardId, cancellationToken)
            ?? throw new NotFoundException(nameof(GarageJobCard), jobCardId);

        return MapJobCardDetail(jobCard);
    }

    public async Task<GarageJobCardDetailDto> CreateJobCardAsync(
        CreateJobCardRequest request,
        string currentUserId,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        ValidateJobCardFields(request.Complaint, request.Items);

        // Validate BranchId against current organization (or select main/first active branch if omitted)
        Guid branchId;
        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
        {
            var branch = await _repository.GetBranchAsync(orgId, request.BranchId.Value, cancellationToken)
                ?? throw new NotFoundException("Branch", request.BranchId.Value);
            branchId = branch.Id;
        }
        else
        {
            var branches = await _repository.GetBranchesAsync(orgId, cancellationToken);
            if (branches.Count == 0)
            {
                throw new BusinessRuleException("BranchRequired", "No active branch exists for this organization.");
            }
            branchId = branches[0].Id;
        }

        var customer = await _repository.GetCustomerByIdAsync(orgId, request.CustomerId, cancellationToken)
            ?? throw new NotFoundException(nameof(GarageCustomer), request.CustomerId);

        var vehicle = await _repository.GetVehicleByIdAsync(orgId, request.VehicleId, cancellationToken)
            ?? throw new NotFoundException(nameof(GarageVehicle), request.VehicleId);

        if (vehicle.CustomerId != customer.Id)
        {
            throw new BusinessRuleException(
                "VehicleOwnershipMismatch",
                "Selected vehicle does not belong to the selected customer.");
        }

        var utcNow = _dateTimeProvider.UtcNow;
        var jobNumber = GenerateUniqueNumber("JOB", utcNow);
        var items = (request.Items ?? [])
            .Select(i => (i.ItemType, i.Description, i.Quantity, i.UnitPrice));

        var jobCard = GarageJobCard.Create(
            orgId,
            branchId,
            customer.Id,
            vehicle.Id,
            jobNumber,
            request.Complaint,
            request.Diagnosis,
            request.TechnicianName,
            request.ExpectedDeliveryUtc,
            currentUserId,
            utcNow,
            items);

        await _repository.AddJobCardAsync(jobCard, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _repository.GetJobCardByIdAsync(orgId, jobCard.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(GarageJobCard), jobCard.Id);
        return MapJobCardDetail(saved);
    }

    public async Task<GarageJobCardDetailDto> UpdateJobCardAsync(
        Guid jobCardId,
        UpdateJobCardRequest request,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        ValidateJobCardFields(request.Complaint, request.Items);

        var jobCard = await _repository.GetJobCardByIdAsync(orgId, jobCardId, cancellationToken)
            ?? throw new NotFoundException(nameof(GarageJobCard), jobCardId);

        var items = request.Items.Select(i => (i.ItemType, i.Description, i.Quantity, i.UnitPrice));
        jobCard.UpdateDetails(
            request.Complaint,
            request.Diagnosis,
            request.TechnicianName,
            request.ExpectedDeliveryUtc,
            items);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var updated = await _repository.GetJobCardByIdAsync(orgId, jobCard.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(GarageJobCard), jobCard.Id);
        return MapJobCardDetail(updated);
    }

    public async Task<GarageJobCardDetailDto> TransitionStatusAsync(
        Guid jobCardId,
        TransitionJobCardStatusRequest request,
        string currentUserId,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        if (!Enum.IsDefined(request.Status))
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                [nameof(request.Status)] = ["Invalid job card status."]
            });
        }

        var jobCard = await _repository.GetJobCardByIdAsync(orgId, jobCardId, cancellationToken)
            ?? throw new NotFoundException(nameof(GarageJobCard), jobCardId);

        jobCard.TransitionStatus(request.Status, currentUserId, _dateTimeProvider.UtcNow, request.Note);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var updated = await _repository.GetJobCardByIdAsync(orgId, jobCard.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(GarageJobCard), jobCard.Id);
        return MapJobCardDetail(updated);
    }

    public async Task<GarageJobCardDetailDto> GenerateInvoiceAsync(
        Guid jobCardId,
        GenerateInvoiceRequest request,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var jobCard = await _repository.GetJobCardByIdAsync(orgId, jobCardId, cancellationToken)
            ?? throw new NotFoundException(nameof(GarageJobCard), jobCardId);

        var utcNow = _dateTimeProvider.UtcNow;
        var invoiceNumber = GenerateUniqueNumber("INV", utcNow);
        jobCard.GenerateInvoice(invoiceNumber, request.DiscountAmount, request.TaxAmount, utcNow);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var updated = await _repository.GetJobCardByIdAsync(orgId, jobCard.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(GarageJobCard), jobCard.Id);
        return MapJobCardDetail(updated);
    }

    public async Task<GarageJobCardDetailDto> RecordPaymentAsync(
        Guid jobCardId,
        RecordPaymentRequest request,
        string currentUserId,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        if (!Enum.IsDefined(request.Method))
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                [nameof(request.Method)] = ["Invalid payment method."]
            });
        }

        var jobCard = await _repository.GetJobCardByIdAsync(orgId, jobCardId, cancellationToken)
            ?? throw new NotFoundException(nameof(GarageJobCard), jobCardId);

        jobCard.RecordPayment(
            request.Amount,
            request.Method,
            request.Reference,
            currentUserId,
            _dateTimeProvider.UtcNow);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var updated = await _repository.GetJobCardByIdAsync(orgId, jobCard.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(GarageJobCard), jobCard.Id);
        return MapJobCardDetail(updated);
    }

    private static string GenerateUniqueNumber(string prefix, DateTime utcNow)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        return $"{prefix}-{utcNow:yyyyMMdd}-{suffix}";
    }

    private static void ValidateCustomerFields(string name, string phone)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(name))
            errors["Name"] = ["Customer name is required."];
        if (string.IsNullOrWhiteSpace(phone))
            errors["Phone"] = ["Customer phone is required."];

        if (errors.Count > 0)
            throw new ValidationException(errors);
    }

    private static void ValidateVehicleFields(string registrationNumber, string make, string model, int? year)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(registrationNumber))
            errors["RegistrationNumber"] = ["Registration number is required."];
        if (string.IsNullOrWhiteSpace(make))
            errors["Make"] = ["Vehicle make is required."];
        if (string.IsNullOrWhiteSpace(model))
            errors["Model"] = ["Vehicle model is required."];
        if (year.HasValue && (year.Value < 1900 || year.Value > 2100))
            errors["Year"] = ["Vehicle year must be between 1900 and 2100."];

        if (errors.Count > 0)
            throw new ValidationException(errors);
    }

    private static void ValidateJobCardFields(string complaint, IReadOnlyList<GarageJobCardItemInput>? items)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(complaint))
            errors["Complaint"] = ["Customer complaint is required."];

        if (items is not null)
        {
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (!Enum.IsDefined(item.ItemType))
                    errors[$"Items[{i}].ItemType"] = ["Invalid line item type."];
                if (string.IsNullOrWhiteSpace(item.Description))
                    errors[$"Items[{i}].Description"] = ["Line item description is required."];
                if (item.Quantity <= 0m)
                    errors[$"Items[{i}].Quantity"] = ["Quantity must be greater than zero."];
                if (item.UnitPrice < 0m)
                    errors[$"Items[{i}].UnitPrice"] = ["Unit price cannot be negative."];
            }
        }

        if (errors.Count > 0)
            throw new ValidationException(errors);
    }

    private static GarageCustomerDto MapCustomer(GarageCustomer c, bool includeVehicles) =>
        new(
            c.Id,
            c.Name,
            c.Phone,
            c.Email,
            c.Address,
            c.Notes,
            c.CreatedAtUtc,
            includeVehicles ? c.Vehicles.Select(MapVehicle).ToList() : null);

    private static GarageVehicleDto MapVehicle(GarageVehicle v) =>
        new(
            v.Id,
            v.CustomerId,
            v.RegistrationNumber,
            v.Make,
            v.Model,
            v.Year,
            v.FuelType,
            v.CreatedAtUtc);

    private static GarageJobCardSummaryDto MapJobCardSummary(GarageJobCard j) =>
        new(
            j.Id,
            j.BranchId,
            j.Branch?.Name ?? string.Empty,
            j.CustomerId,
            j.Customer?.Name ?? string.Empty,
            j.Customer?.Phone ?? string.Empty,
            j.VehicleId,
            j.Vehicle?.RegistrationNumber ?? string.Empty,
            j.Vehicle is not null ? $"{j.Vehicle.Make} {j.Vehicle.Model}".Trim() : string.Empty,
            j.JobNumber,
            j.Complaint,
            j.TechnicianName,
            j.ExpectedDeliveryUtc,
            j.Status,
            j.LabourTotal,
            j.PartsTotal,
            j.DiscountAmount,
            j.TaxAmount,
            j.GrandTotal,
            j.InvoiceNumber,
            j.InvoicedAtUtc,
            j.PaidAmount,
            j.BalanceAmount,
            j.CreatedAtUtc);

    private static GarageJobCardDetailDto MapJobCardDetail(GarageJobCard j) =>
        new(
            j.Id,
            j.BranchId,
            j.Branch?.Name ?? string.Empty,
            j.CustomerId,
            j.Customer?.Name ?? string.Empty,
            j.Customer?.Phone ?? string.Empty,
            j.VehicleId,
            j.Vehicle?.RegistrationNumber ?? string.Empty,
            j.Vehicle is not null ? $"{j.Vehicle.Make} {j.Vehicle.Model}".Trim() : string.Empty,
            j.JobNumber,
            j.Complaint,
            j.Diagnosis,
            j.TechnicianName,
            j.ExpectedDeliveryUtc,
            j.Status,
            j.LabourTotal,
            j.PartsTotal,
            j.DiscountAmount,
            j.TaxAmount,
            j.GrandTotal,
            j.InvoiceNumber,
            j.InvoicedAtUtc,
            j.PaidAmount,
            j.BalanceAmount,
            j.CreatedAtUtc,
            j.Items.Select(i => new GarageJobCardItemDto(i.Id, i.ItemType, i.Description, i.Quantity, i.UnitPrice, i.LineTotal)).ToList(),
            j.StatusHistory.OrderByDescending(h => h.ChangedAtUtc)
                .Select(h => new GarageJobCardStatusHistoryDto(h.Id, h.FromStatus, h.ToStatus, h.Note, h.ChangedByUserId, h.ChangedAtUtc))
                .ToList(),
            j.Payments.OrderByDescending(p => p.PaidAtUtc)
                .Select(p => new GaragePaymentDto(p.Id, p.Amount, p.Method, p.Reference, p.PaidAtUtc, p.RecordedByUserId))
                .ToList());
}
