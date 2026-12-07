using BizFlow360.Domain.Common;

namespace BizFlow360.Domain.Entities.Garage;

public sealed class GarageVehicle : AuditableEntity, IOrganizationScoped
{
    private readonly List<GarageJobCard> _jobCards = [];

    private GarageVehicle() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public Guid CustomerId { get; private set; }
    public string RegistrationNumber { get; private set; } = default!;
    public string Make { get; private set; } = default!;
    public string Model { get; private set; } = default!;
    public int? Year { get; private set; }
    public string? FuelType { get; private set; }

    public GarageCustomer Customer { get; private set; } = default!;
    public IReadOnlyCollection<GarageJobCard> JobCards => _jobCards.AsReadOnly();

    public static string NormalizeRegistration(string registrationNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(registrationNumber);
        return registrationNumber.Trim().ToUpperInvariant();
    }

    public static GarageVehicle Create(
        Guid organizationId,
        Guid customerId,
        string registrationNumber,
        string make,
        string model,
        int? year = null,
        string? fuelType = null)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        if (customerId == Guid.Empty)
            throw new BusinessRuleException("CustomerRequired", "CustomerId is required.");

        ArgumentException.ThrowIfNullOrWhiteSpace(make);
        ArgumentException.ThrowIfNullOrWhiteSpace(model);

        return new GarageVehicle
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            CustomerId = customerId,
            RegistrationNumber = NormalizeRegistration(registrationNumber),
            Make = make.Trim(),
            Model = model.Trim(),
            Year = year,
            FuelType = string.IsNullOrWhiteSpace(fuelType) ? null : fuelType.Trim()
        };
    }

    public void Update(
        string registrationNumber,
        string make,
        string model,
        int? year = null,
        string? fuelType = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(make);
        ArgumentException.ThrowIfNullOrWhiteSpace(model);

        RegistrationNumber = NormalizeRegistration(registrationNumber);
        Make = make.Trim();
        Model = model.Trim();
        Year = year;
        FuelType = string.IsNullOrWhiteSpace(fuelType) ? null : fuelType.Trim();
        SetUpdatedAt();
    }
}
