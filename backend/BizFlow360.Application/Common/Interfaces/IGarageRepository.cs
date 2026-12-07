using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Entities.Garage;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Common.Interfaces;

public interface IGarageRepository
{
    Task<IReadOnlyList<Branch>> GetBranchesAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<Branch?> GetBranchAsync(Guid organizationId, Guid branchId, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<GarageCustomer> Items, int TotalCount)> GetCustomersAsync(
        Guid organizationId,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<GarageCustomer?> GetCustomerByIdAsync(Guid organizationId, Guid customerId, CancellationToken cancellationToken = default);
    Task AddCustomerAsync(GarageCustomer customer, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GarageVehicle>> GetVehiclesByCustomerAsync(Guid organizationId, Guid customerId, CancellationToken cancellationToken = default);
    Task<GarageVehicle?> GetVehicleByIdAsync(Guid organizationId, Guid vehicleId, CancellationToken cancellationToken = default);
    Task<bool> VehicleRegistrationExistsAsync(Guid organizationId, string normalizedRegistration, Guid? excludeVehicleId = null, CancellationToken cancellationToken = default);
    Task AddVehicleAsync(GarageVehicle vehicle, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<GarageJobCard> Items, int TotalCount)> GetJobCardsAsync(
        Guid organizationId,
        GarageJobCardStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GarageJobCard>> GetJobCardsByVehicleAsync(Guid organizationId, Guid vehicleId, CancellationToken cancellationToken = default);
    Task<GarageJobCard?> GetJobCardByIdAsync(Guid organizationId, Guid jobCardId, CancellationToken cancellationToken = default);
    Task AddJobCardAsync(GarageJobCard jobCard, CancellationToken cancellationToken = default);
}
