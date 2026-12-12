using BizFlow360.Domain.Common;

namespace BizFlow360.Domain.Entities.Garage;

public sealed class GarageServicePackage : AuditableEntity, IOrganizationScoped
{
    private GarageServicePackage() { }

    public Guid OrganizationId { get; private set; }
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string Category { get; private set; } = "General";
    public string? Description { get; private set; }
    public decimal DefaultLabourAmount { get; private set; }
    public decimal DefaultPartsAmount { get; private set; }
    public decimal EstimatedHours { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static GarageServicePackage Create(
        Guid organizationId,
        string code,
        string name,
        string category,
        string? description,
        decimal defaultLabourAmount,
        decimal defaultPartsAmount,
        decimal estimatedHours)
    {
        if (organizationId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(organizationId));
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new GarageServicePackage
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Code = code.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            Category = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim(),
            Description = description?.Trim(),
            DefaultLabourAmount = Math.Max(0, decimal.Round(defaultLabourAmount, 2)),
            DefaultPartsAmount = Math.Max(0, decimal.Round(defaultPartsAmount, 2)),
            EstimatedHours = Math.Max(0, decimal.Round(estimatedHours, 2)),
            IsActive = true
        };
    }

    public void SetActive(bool active)
    {
        IsActive = active;
        SetUpdatedAt();
    }
}

public sealed class GarageVehicleInspection : AuditableEntity, IOrganizationScoped
{
    private GarageVehicleInspection() { }

    public Guid OrganizationId { get; private set; }
    public Guid JobCardId { get; private set; }
    public string InspectorName { get; private set; } = default!;
    public int? OdometerKm { get; private set; }
    public string FuelLevel { get; private set; } = "Half";
    public string OverallCondition { get; private set; } = "Good";
    public string? SummaryNotes { get; private set; }
    public DateTime InspectedAtUtc { get; private set; }
    public ICollection<GarageInspectionItem> Items { get; private set; } = new List<GarageInspectionItem>();

    public static GarageVehicleInspection Create(
        Guid organizationId,
        Guid jobCardId,
        string inspectorName,
        int? odometerKm,
        string fuelLevel,
        string overallCondition,
        string? summaryNotes)
    {
        if (organizationId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(organizationId));
        if (jobCardId == Guid.Empty) throw new ArgumentException("JobCardId is required.", nameof(jobCardId));
        ArgumentException.ThrowIfNullOrWhiteSpace(inspectorName);

        return new GarageVehicleInspection
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            JobCardId = jobCardId,
            InspectorName = inspectorName.Trim(),
            OdometerKm = odometerKm,
            FuelLevel = string.IsNullOrWhiteSpace(fuelLevel) ? "Half" : fuelLevel.Trim(),
            OverallCondition = string.IsNullOrWhiteSpace(overallCondition) ? "Good" : overallCondition.Trim(),
            SummaryNotes = summaryNotes?.Trim(),
            InspectedAtUtc = DateTime.UtcNow
        };
    }
}

public sealed class GarageInspectionItem : AuditableEntity, IOrganizationScoped
{
    private GarageInspectionItem() { }

    public Guid OrganizationId { get; private set; }
    public Guid InspectionId { get; private set; }
    public string CheckPoint { get; private set; } = default!;
    public string Rating { get; private set; } = "Pass"; // Pass, Attention, Urgent
    public string? Notes { get; private set; }

    public static GarageInspectionItem Create(Guid organizationId, Guid inspectionId, string checkPoint, string rating, string? notes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(checkPoint);
        return new GarageInspectionItem
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            InspectionId = inspectionId,
            CheckPoint = checkPoint.Trim(),
            Rating = string.IsNullOrWhiteSpace(rating) ? "Pass" : rating.Trim(),
            Notes = notes?.Trim()
        };
    }
}

public sealed class GarageEstimate : AuditableEntity, IOrganizationScoped
{
    private GarageEstimate() { }

    public Guid OrganizationId { get; private set; }
    public string EstimateNumber { get; private set; } = default!;
    public Guid JobCardId { get; private set; }
    public decimal EstimatedLabour { get; private set; }
    public decimal EstimatedParts { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public string Status { get; private set; } = "Draft"; // Draft, Sent, Approved, Declined
    public DateTime? ValidUntilUtc { get; private set; }
    public DateTime? RespondedAtUtc { get; private set; }
    public string? Notes { get; private set; }

    public static GarageEstimate Create(
        Guid organizationId,
        string estimateNumber,
        Guid jobCardId,
        decimal estimatedLabour,
        decimal estimatedParts,
        decimal taxAmount,
        DateTime? validUntilUtc,
        string? notes)
    {
        if (organizationId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(organizationId));
        if (jobCardId == Guid.Empty) throw new ArgumentException("JobCardId is required.", nameof(jobCardId));
        ArgumentException.ThrowIfNullOrWhiteSpace(estimateNumber);

        var labour = Math.Max(0, decimal.Round(estimatedLabour, 2));
        var parts = Math.Max(0, decimal.Round(estimatedParts, 2));
        var tax = Math.Max(0, decimal.Round(taxAmount, 2));
        return new GarageEstimate
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            EstimateNumber = estimateNumber.Trim().ToUpperInvariant(),
            JobCardId = jobCardId,
            EstimatedLabour = labour,
            EstimatedParts = parts,
            TaxAmount = tax,
            TotalAmount = labour + parts + tax,
            Status = "Draft",
            ValidUntilUtc = validUntilUtc,
            Notes = notes?.Trim()
        };
    }

    public void UpdateStatus(string status)
    {
        Status = status.Trim();
        if (Status is "Approved" or "Declined")
            RespondedAtUtc = DateTime.UtcNow;
        SetUpdatedAt();
    }
}

public sealed class GarageServiceReminder : AuditableEntity, IOrganizationScoped
{
    private GarageServiceReminder() { }

    public Guid OrganizationId { get; private set; }
    public Guid CustomerId { get; private set; }
    public Guid VehicleId { get; private set; }
    public string ReminderType { get; private set; } = default!;
    public DateTime DueDateUtc { get; private set; }
    public int? DueOdometerKm { get; private set; }
    public string Status { get; private set; } = "Pending"; // Pending, Sent, Completed, Dismissed
    public string? Notes { get; private set; }

    public static GarageServiceReminder Create(
        Guid organizationId,
        Guid customerId,
        Guid vehicleId,
        string reminderType,
        DateTime dueDateUtc,
        int? dueOdometerKm,
        string? notes)
    {
        if (organizationId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(organizationId));
        if (customerId == Guid.Empty) throw new ArgumentException("CustomerId is required.", nameof(customerId));
        if (vehicleId == Guid.Empty) throw new ArgumentException("VehicleId is required.", nameof(vehicleId));
        ArgumentException.ThrowIfNullOrWhiteSpace(reminderType);

        return new GarageServiceReminder
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            CustomerId = customerId,
            VehicleId = vehicleId,
            ReminderType = reminderType.Trim(),
            DueDateUtc = dueDateUtc.Kind == DateTimeKind.Utc ? dueDateUtc : DateTime.SpecifyKind(dueDateUtc, DateTimeKind.Utc),
            DueOdometerKm = dueOdometerKm,
            Status = "Pending",
            Notes = notes?.Trim()
        };
    }

    public void SetStatus(string status)
    {
        Status = status.Trim();
        SetUpdatedAt();
    }
}