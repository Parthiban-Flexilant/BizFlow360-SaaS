using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Garage;

public interface IGarageService
{
    Task<IReadOnlyList<GarageBranchDto>> GetBranchesAsync(CancellationToken cancellationToken = default);

    Task<GaragePagedResult<GarageCustomerDto>> GetCustomersAsync(string? search, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<GarageCustomerDto> GetCustomerByIdAsync(Guid customerId, CancellationToken cancellationToken = default);
    Task<GarageCustomerDto> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default);
    Task<GarageCustomerDto> UpdateCustomerAsync(Guid customerId, UpdateCustomerRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GarageVehicleDto>> GetVehiclesByCustomerAsync(Guid customerId, CancellationToken cancellationToken = default);
    Task<GarageVehicleDto> CreateVehicleAsync(CreateVehicleRequest request, CancellationToken cancellationToken = default);
    Task<GarageVehicleDto> UpdateVehicleAsync(Guid vehicleId, UpdateVehicleRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GarageJobCardSummaryDto>> GetVehicleHistoryAsync(Guid vehicleId, CancellationToken cancellationToken = default);

    Task<GaragePagedResult<GarageJobCardSummaryDto>> GetJobCardsAsync(GarageJobCardStatus? status, string? search, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<GarageJobCardDetailDto> GetJobCardByIdAsync(Guid jobCardId, CancellationToken cancellationToken = default);
    Task<GarageJobCardDetailDto> CreateJobCardAsync(CreateJobCardRequest request, string currentUserId, CancellationToken cancellationToken = default);
    Task<GarageJobCardDetailDto> UpdateJobCardAsync(Guid jobCardId, UpdateJobCardRequest request, CancellationToken cancellationToken = default);
    Task<GarageJobCardDetailDto> TransitionStatusAsync(Guid jobCardId, TransitionJobCardStatusRequest request, string currentUserId, CancellationToken cancellationToken = default);
    Task<GarageJobCardDetailDto> GenerateInvoiceAsync(Guid jobCardId, GenerateInvoiceRequest request, CancellationToken cancellationToken = default);
    Task<GarageJobCardDetailDto> RecordPaymentAsync(Guid jobCardId, RecordPaymentRequest request, string currentUserId, CancellationToken cancellationToken = default);
}
