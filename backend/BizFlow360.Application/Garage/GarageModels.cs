using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Garage;

public sealed record GaragePagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed record GarageBranchDto(
    Guid Id,
    string Name,
    string BranchCode,
    bool IsMainBranch);

public sealed record GarageCustomerDto(
    Guid Id,
    string Name,
    string Phone,
    string? Email,
    string? Address,
    string? Notes,
    DateTime CreatedAtUtc,
    IReadOnlyList<GarageVehicleDto>? Vehicles = null);

public sealed record CreateCustomerRequest(
    string Name,
    string Phone,
    string? Email,
    string? Address,
    string? Notes);

public sealed record UpdateCustomerRequest(
    string Name,
    string Phone,
    string? Email,
    string? Address,
    string? Notes);

public sealed record GarageVehicleDto(
    Guid Id,
    Guid CustomerId,
    string RegistrationNumber,
    string Make,
    string Model,
    int? Year,
    string? FuelType,
    DateTime CreatedAtUtc);

public sealed record CreateVehicleRequest(
    Guid CustomerId,
    string RegistrationNumber,
    string Make,
    string Model,
    int? Year,
    string? FuelType);

public sealed record UpdateVehicleRequest(
    string RegistrationNumber,
    string Make,
    string Model,
    int? Year,
    string? FuelType);

public sealed record GarageJobCardItemInput(
    GarageJobCardItemType ItemType,
    string Description,
    decimal Quantity,
    decimal UnitPrice);

public sealed record GarageJobCardItemDto(
    Guid Id,
    GarageJobCardItemType ItemType,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public sealed record GarageJobCardStatusHistoryDto(
    Guid Id,
    GarageJobCardStatus? FromStatus,
    GarageJobCardStatus ToStatus,
    string? Note,
    string ChangedByUserId,
    DateTime ChangedAtUtc);

public sealed record GaragePaymentDto(
    Guid Id,
    decimal Amount,
    GaragePaymentMethod Method,
    string? Reference,
    DateTime PaidAtUtc,
    string RecordedByUserId);

public sealed record GarageJobCardSummaryDto(
    Guid Id,
    Guid BranchId,
    string BranchName,
    Guid CustomerId,
    string CustomerName,
    string CustomerPhone,
    Guid VehicleId,
    string VehicleRegistrationNumber,
    string VehicleDisplay,
    string JobNumber,
    string Complaint,
    string? TechnicianName,
    DateTime? ExpectedDeliveryUtc,
    GarageJobCardStatus Status,
    decimal LabourTotal,
    decimal PartsTotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal GrandTotal,
    string? InvoiceNumber,
    DateTime? InvoicedAtUtc,
    decimal PaidAmount,
    decimal BalanceAmount,
    DateTime CreatedAtUtc);

public sealed record GarageJobCardDetailDto(
    Guid Id,
    Guid BranchId,
    string BranchName,
    Guid CustomerId,
    string CustomerName,
    string CustomerPhone,
    Guid VehicleId,
    string VehicleRegistrationNumber,
    string VehicleDisplay,
    string JobNumber,
    string Complaint,
    string? Diagnosis,
    string? TechnicianName,
    DateTime? ExpectedDeliveryUtc,
    GarageJobCardStatus Status,
    decimal LabourTotal,
    decimal PartsTotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal GrandTotal,
    string? InvoiceNumber,
    DateTime? InvoicedAtUtc,
    decimal PaidAmount,
    decimal BalanceAmount,
    DateTime CreatedAtUtc,
    IReadOnlyList<GarageJobCardItemDto> Items,
    IReadOnlyList<GarageJobCardStatusHistoryDto> StatusHistory,
    IReadOnlyList<GaragePaymentDto> Payments);

public sealed record CreateJobCardRequest(
    Guid? BranchId,
    Guid CustomerId,
    Guid VehicleId,
    string Complaint,
    string? Diagnosis,
    string? TechnicianName,
    DateTime? ExpectedDeliveryUtc,
    IReadOnlyList<GarageJobCardItemInput>? Items);

public sealed record UpdateJobCardRequest(
    string Complaint,
    string? Diagnosis,
    string? TechnicianName,
    DateTime? ExpectedDeliveryUtc,
    IReadOnlyList<GarageJobCardItemInput> Items);

public sealed record TransitionJobCardStatusRequest(
    GarageJobCardStatus Status,
    string? Note);

public sealed record GenerateInvoiceRequest(
    decimal DiscountAmount,
    decimal TaxAmount);

public sealed record RecordPaymentRequest(
    decimal Amount,
    GaragePaymentMethod Method,
    string? Reference);
