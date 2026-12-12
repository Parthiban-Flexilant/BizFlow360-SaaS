using BizFlow360.Domain.Entities.Garage;

namespace BizFlow360.Application.Common.Interfaces;

public interface IGarageEnhancementRepository
{
    Task<IReadOnlyList<GarageServicePackage>> GetServicePackagesAsync(Guid organizationId, bool includeInactive, CancellationToken ct = default);
    Task<GarageServicePackage?> GetServicePackageByIdAsync(Guid organizationId, Guid id, CancellationToken ct = default);
    Task<bool> ServicePackageCodeExistsAsync(Guid organizationId, string code, CancellationToken ct = default);
    Task AddServicePackageAsync(GarageServicePackage pkg, CancellationToken ct = default);

    Task<IReadOnlyList<GarageVehicleInspection>> GetInspectionsAsync(Guid organizationId, Guid? jobCardId, CancellationToken ct = default);
    Task AddInspectionAsync(GarageVehicleInspection inspection, CancellationToken ct = default);

    Task<IReadOnlyList<GarageEstimate>> GetEstimatesAsync(Guid organizationId, Guid? jobCardId, CancellationToken ct = default);
    Task<GarageEstimate?> GetEstimateByIdAsync(Guid organizationId, Guid id, CancellationToken ct = default);
    Task AddEstimateAsync(GarageEstimate estimate, CancellationToken ct = default);

    Task<IReadOnlyList<GarageServiceReminder>> GetServiceRemindersAsync(Guid organizationId, string? status, CancellationToken ct = default);
    Task<GarageServiceReminder?> GetServiceReminderByIdAsync(Guid organizationId, Guid id, CancellationToken ct = default);
    Task AddServiceReminderAsync(GarageServiceReminder reminder, CancellationToken ct = default);

    Task<GarageJobCard?> GetJobCardAsync(Guid organizationId, Guid jobCardId, CancellationToken ct = default);
    Task<GarageCustomer?> GetCustomerAsync(Guid organizationId, Guid customerId, CancellationToken ct = default);
    Task<GarageVehicle?> GetVehicleAsync(Guid organizationId, Guid vehicleId, CancellationToken ct = default);
    Task<IReadOnlyList<GarageJobCard>> GetAllJobCardsForDashboardAsync(Guid organizationId, CancellationToken ct = default);
}