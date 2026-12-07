using BizFlow360.Domain.Common;

namespace BizFlow360.Domain.Entities.Garage;

public sealed class GarageCustomer : AuditableEntity, IOrganizationScoped
{
    private readonly List<GarageVehicle> _vehicles = [];
    private readonly List<GarageJobCard> _jobCards = [];

    private GarageCustomer() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public string Name { get; private set; } = default!;
    public string Phone { get; private set; } = default!;
    public string? Email { get; private set; }
    public string? Address { get; private set; }
    public string? Notes { get; private set; }

    public IReadOnlyCollection<GarageVehicle> Vehicles => _vehicles.AsReadOnly();
    public IReadOnlyCollection<GarageJobCard> JobCards => _jobCards.AsReadOnly();

    public static GarageCustomer Create(
        Guid organizationId,
        string name,
        string phone,
        string? email = null,
        string? address = null,
        string? notes = null)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(phone);

        return new GarageCustomer
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Name = name.Trim(),
            Phone = phone.Trim(),
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant(),
            Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim(),
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
        };
    }

    public void Update(
        string name,
        string phone,
        string? email = null,
        string? address = null,
        string? notes = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(phone);

        Name = name.Trim();
        Phone = phone.Trim();
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        SetUpdatedAt();
    }
}
