using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities.Appointments;
using BizFlow360.Domain.Entities.Crm;
using BizFlow360.Domain.Entities.Inventory;
using BizFlow360.Domain.Entities.Sales;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Operations;

public sealed record SalesCustomerDto(Guid Id, string Name, string Code, string? Phone, string? Email, decimal CreditLimit, decimal OutstandingBalance);
public sealed record CreateSalesCustomerRequest(string Name, string Code, string? Phone, string? Email, string? Address, string? TaxNumber, decimal CreditLimit);

public sealed record SaleLineInput(Guid ProductId, decimal Quantity, decimal UnitPrice, decimal DiscountAmount, decimal TaxRate);
public sealed record CreateSaleInvoiceRequest(Guid BranchId, Guid WarehouseId, Guid CustomerId, DateOnly InvoiceDate, DateOnly DueDate, bool IsPosSale, decimal ImmediatePaymentAmount, string? PaymentMethod, IReadOnlyList<SaleLineInput> Items);
public sealed record SalesInvoiceDto(Guid Id, Guid CustomerId, string InvoiceNumber, DateOnly InvoiceDate, DateOnly DueDate, string Status, decimal Subtotal, decimal DiscountTotal, decimal TaxTotal, decimal GrandTotal, decimal PaidAmount);
public sealed record RecordSalesPaymentRequest(DateOnly PaymentDate, decimal Amount, string PaymentMethod, string? ReferenceNo);

public sealed record CrmLeadDto(Guid Id, string LeadNumber, string Name, string? Company, string? Phone, string? Email, string Source, string Stage, decimal EstimatedValue, Guid? ConvertedCustomerId);
public sealed record CreateCrmLeadRequest(string Name, string? Company, string? Phone, string? Email, string Source, decimal EstimatedValue, string? Notes);
public sealed record MoveLeadStageRequest(CrmLeadStage Stage, string? LostReason);

public sealed record ServiceCatalogDto(Guid Id, string Name, string Code, int DurationMinutes, decimal Price);
public sealed record CreateServiceCatalogRequest(string Name, string Code, int DurationMinutes, decimal Price);
public sealed record AppointmentBookingDto(Guid Id, Guid BranchId, Guid ServiceId, string BookingNumber, string CustomerName, string? CustomerPhone, string? StaffUserId, DateTime StartAtUtc, DateTime EndAtUtc, string Status);
public sealed record CreateBookingRequest(Guid BranchId, Guid ServiceId, Guid? CustomerId, string CustomerName, string? CustomerPhone, string? StaffUserId, DateTime StartAtUtc, string? Notes);
public sealed record RescheduleBookingRequest(DateTime NewStartAtUtc);

public interface ISalesCrmBookingService
{
    Task<IReadOnlyList<SalesCustomerDto>> GetCustomersAsync(string? search, CancellationToken ct = default);
    Task<SalesCustomerDto> CreateCustomerAsync(CreateSalesCustomerRequest req, CancellationToken ct = default);
    Task<IReadOnlyList<SalesInvoiceDto>> GetInvoicesAsync(CancellationToken ct = default);
    Task<SalesInvoiceDto> CreateInvoiceAsync(CreateSaleInvoiceRequest req, CancellationToken ct = default);
    Task<SalesInvoiceDto> RecordPaymentAsync(Guid invoiceId, RecordSalesPaymentRequest req, CancellationToken ct = default);

    Task<IReadOnlyList<CrmLeadDto>> GetLeadsAsync(string? stage, CancellationToken ct = default);
    Task<CrmLeadDto> CreateLeadAsync(CreateCrmLeadRequest req, CancellationToken ct = default);
    Task<CrmLeadDto> MoveLeadStageAsync(Guid leadId, MoveLeadStageRequest req, CancellationToken ct = default);
    Task<SalesCustomerDto> ConvertLeadToCustomerAsync(Guid leadId, CancellationToken ct = default);

    Task<IReadOnlyList<ServiceCatalogDto>> GetServicesAsync(CancellationToken ct = default);
    Task<ServiceCatalogDto> CreateServiceAsync(CreateServiceCatalogRequest req, CancellationToken ct = default);
    Task<IReadOnlyList<AppointmentBookingDto>> GetBookingsAsync(CancellationToken ct = default);
    Task<AppointmentBookingDto> CreateBookingAsync(CreateBookingRequest req, CancellationToken ct = default);
    Task<AppointmentBookingDto> RescheduleBookingAsync(Guid bookingId, RescheduleBookingRequest req, CancellationToken ct = default);
    Task<AppointmentBookingDto> UpdateBookingStatusAsync(Guid bookingId, AppointmentStatus status, CancellationToken ct = default);
}

public sealed class SalesCrmBookingService : ISalesCrmBookingService
{
    private readonly ISalesCrmBookingRepository _repo;
    private readonly IInventoryPurchaseRepository _invRepo;
    private readonly ICoreSaasRepository _coreRepo;
    private readonly ICurrentOrganizationService _org;
    private readonly IUnitOfWork _uow;

    public SalesCrmBookingService(
        ISalesCrmBookingRepository repo,
        IInventoryPurchaseRepository invRepo,
        ICoreSaasRepository coreRepo,
        ICurrentOrganizationService org,
        IUnitOfWork uow)
    {
        _repo = repo;
        _invRepo = invRepo;
        _coreRepo = coreRepo;
        _org = org;
        _uow = uow;
    }

    public async Task<IReadOnlyList<SalesCustomerDto>> GetCustomersAsync(string? search, CancellationToken ct = default)
        => (await _repo.GetCustomersAsync(_org.GetCurrentOrganizationId(), search, ct))
            .Select(c => new SalesCustomerDto(c.Id, c.Name, c.Code, c.Phone, c.Email, c.CreditLimit, c.OutstandingBalance)).ToList();

    public async Task<SalesCustomerDto> CreateCustomerAsync(CreateSalesCustomerRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var cust = SalesCustomer.Create(orgId, req.Name, req.Code, req.Phone, req.Email, req.Address, req.TaxNumber, req.CreditLimit);
        await _repo.AddCustomerAsync(cust, ct);
        await _uow.SaveChangesAsync(ct);
        return new(cust.Id, cust.Name, cust.Code, cust.Phone, cust.Email, cust.CreditLimit, cust.OutstandingBalance);
    }

    public async Task<IReadOnlyList<SalesInvoiceDto>> GetInvoicesAsync(CancellationToken ct = default)
        => (await _repo.GetInvoicesAsync(_org.GetCurrentOrganizationId(), ct)).Select(MapInv).ToList();

    public async Task<SalesInvoiceDto> CreateInvoiceAsync(CreateSaleInvoiceRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        _ = await _coreRepo.GetBranchByIdAsync(orgId, req.BranchId, ct) ?? throw new NotFoundException("Branch", req.BranchId);
        var wh = await _invRepo.GetWarehouseByIdAsync(orgId, req.WarehouseId, ct) ?? throw new NotFoundException(nameof(Warehouse), req.WarehouseId);
        var cust = await _repo.GetCustomerByIdAsync(orgId, req.CustomerId, ct) ?? throw new NotFoundException(nameof(SalesCustomer), req.CustomerId);
        if (req.Items.Count == 0) throw new BusinessRuleException("EmptySale", "At least one line item is required.");

        var orderNo = $"SO-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var order = SalesOrder.Create(orgId, req.BranchId, req.WarehouseId, cust.Id, orderNo, req.InvoiceDate, req.IsPosSale);
        order.MarkInvoiced();

        var invNo = $"SINV-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var inv = SalesInvoice.Create(orgId, req.BranchId, req.WarehouseId, cust.Id, order.Id, invNo, req.InvoiceDate, req.DueDate);

        foreach (var line in req.Items)
        {
            var prod = await _invRepo.GetProductByIdAsync(orgId, line.ProductId, ct) ?? throw new NotFoundException(nameof(InventoryProduct), line.ProductId);
            order.AddItem(prod.Id, line.Quantity, line.UnitPrice, line.DiscountAmount, line.TaxRate);
            inv.AddItem(prod.Id, line.Quantity, line.UnitPrice, line.DiscountAmount, line.TaxRate);

            // Deduct inventory atomically
            var stock = await _invRepo.GetStockAsync(orgId, wh.Id, prod.Id, ct);
            if (stock is null)
            {
                stock = WarehouseStock.Create(orgId, wh.Id, prod.Id);
                await _invRepo.AddStockAsync(stock, ct);
            }
            var after = stock.ApplyDelta(-line.Quantity, wh.AllowNegativeStock);
            await _invRepo.AddStockLedgerAsync(StockLedgerEntry.Create(orgId, wh.Id, prod.Id, StockTransactionType.Sale, -line.Quantity, after, prod.CostPrice, "SalesInvoice", invNo), ct);
        }

        await _repo.AddOrderAsync(order, ct);
        await _repo.AddInvoiceAsync(inv, ct);
        cust.AdjustBalance(inv.GrandTotal);

        if (req.ImmediatePaymentAmount > 0)
        {
            inv.RecordPayment(req.ImmediatePaymentAmount);
            cust.AdjustBalance(-req.ImmediatePaymentAmount);
            var payNo = $"RCPT-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
            await _repo.AddPaymentAsync(SalesPayment.Create(orgId, cust.Id, inv.Id, payNo, req.InvoiceDate, req.ImmediatePaymentAmount, req.PaymentMethod ?? "Cash", null), ct);
        }

        await _uow.SaveChangesAsync(ct);
        return MapInv(inv);
    }

    public async Task<SalesInvoiceDto> RecordPaymentAsync(Guid invoiceId, RecordSalesPaymentRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var inv = await _repo.GetInvoiceByIdAsync(orgId, invoiceId, ct) ?? throw new NotFoundException(nameof(SalesInvoice), invoiceId);
        var cust = await _repo.GetCustomerByIdAsync(orgId, inv.CustomerId, ct) ?? throw new NotFoundException(nameof(SalesCustomer), inv.CustomerId);

        inv.RecordPayment(req.Amount);
        cust.AdjustBalance(-req.Amount);
        var payNo = $"RCPT-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        await _repo.AddPaymentAsync(SalesPayment.Create(orgId, cust.Id, inv.Id, payNo, req.PaymentDate, req.Amount, req.PaymentMethod, req.ReferenceNo), ct);
        await _uow.SaveChangesAsync(ct);
        return MapInv(inv);
    }

    public async Task<IReadOnlyList<CrmLeadDto>> GetLeadsAsync(string? stage, CancellationToken ct = default)
        => (await _repo.GetLeadsAsync(_org.GetCurrentOrganizationId(), stage, ct)).Select(MapLead).ToList();

    public async Task<CrmLeadDto> CreateLeadAsync(CreateCrmLeadRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var leadNo = $"LD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}";
        var lead = CrmLead.Create(orgId, leadNo, req.Name, req.Company, req.Phone, req.Email, req.Source, req.EstimatedValue, req.Notes);
        await _repo.AddLeadAsync(lead, ct);
        await _uow.SaveChangesAsync(ct);
        return MapLead(lead);
    }

    public async Task<CrmLeadDto> MoveLeadStageAsync(Guid leadId, MoveLeadStageRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var lead = await _repo.GetLeadByIdAsync(orgId, leadId, ct) ?? throw new NotFoundException(nameof(CrmLead), leadId);
        lead.MoveStage(req.Stage, req.LostReason);
        await _uow.SaveChangesAsync(ct);
        return MapLead(lead);
    }

    public async Task<SalesCustomerDto> ConvertLeadToCustomerAsync(Guid leadId, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var lead = await _repo.GetLeadByIdAsync(orgId, leadId, ct) ?? throw new NotFoundException(nameof(CrmLead), leadId);
        if (lead.ConvertedCustomerId.HasValue)
            throw new BusinessRuleException("AlreadyConverted", "This lead has already been converted to a customer.");

        var code = $"CUST-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var customer = SalesCustomer.Create(orgId, lead.Name, code, lead.Phone, lead.Email, null, null, 0);
        await _repo.AddCustomerAsync(customer, ct);
        lead.MarkConverted(customer.Id);
        await _uow.SaveChangesAsync(ct);
        return new(customer.Id, customer.Name, customer.Code, customer.Phone, customer.Email, customer.CreditLimit, customer.OutstandingBalance);
    }

    public async Task<IReadOnlyList<ServiceCatalogDto>> GetServicesAsync(CancellationToken ct = default)
        => (await _repo.GetServicesAsync(_org.GetCurrentOrganizationId(), ct))
            .Select(s => new ServiceCatalogDto(s.Id, s.Name, s.Code, s.DurationMinutes, s.Price)).ToList();

    public async Task<ServiceCatalogDto> CreateServiceAsync(CreateServiceCatalogRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var svc = ServiceCatalogItem.Create(orgId, req.Name, req.Code, req.DurationMinutes, req.Price);
        await _repo.AddServiceAsync(svc, ct);
        await _uow.SaveChangesAsync(ct);
        return new(svc.Id, svc.Name, svc.Code, svc.DurationMinutes, svc.Price);
    }

    public async Task<IReadOnlyList<AppointmentBookingDto>> GetBookingsAsync(CancellationToken ct = default)
        => (await _repo.GetBookingsAsync(_org.GetCurrentOrganizationId(), ct)).Select(MapBooking).ToList();

    public async Task<AppointmentBookingDto> CreateBookingAsync(CreateBookingRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        _ = await _coreRepo.GetBranchByIdAsync(orgId, req.BranchId, ct) ?? throw new NotFoundException("Branch", req.BranchId);
        var svc = await _repo.GetServiceByIdAsync(orgId, req.ServiceId, ct) ?? throw new NotFoundException(nameof(ServiceCatalogItem), req.ServiceId);
        var endUtc = req.StartAtUtc.AddMinutes(svc.DurationMinutes);

        if (!string.IsNullOrWhiteSpace(req.StaffUserId) &&
            await _repo.HasBookingConflictAsync(orgId, req.StaffUserId.Trim(), req.StartAtUtc, endUtc, null, ct))
        {
            throw new BusinessRuleException("BookingConflict", "Selected staff member already has an overlapping appointment.");
        }

        var bookNo = $"APT-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}";
        var booking = AppointmentBooking.Create(orgId, req.BranchId, svc.Id, req.CustomerId, bookNo, req.CustomerName, req.CustomerPhone, req.StaffUserId, req.StartAtUtc, endUtc, req.Notes);
        await _repo.AddBookingAsync(booking, ct);
        await _uow.SaveChangesAsync(ct);
        return MapBooking(booking);
    }

    public async Task<AppointmentBookingDto> RescheduleBookingAsync(Guid bookingId, RescheduleBookingRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var booking = await _repo.GetBookingByIdAsync(orgId, bookingId, ct) ?? throw new NotFoundException(nameof(AppointmentBooking), bookingId);
        var duration = booking.EndAtUtc - booking.StartAtUtc;
        var newEnd = req.NewStartAtUtc.Add(duration);

        if (!string.IsNullOrWhiteSpace(booking.StaffUserId) &&
            await _repo.HasBookingConflictAsync(orgId, booking.StaffUserId, req.NewStartAtUtc, newEnd, booking.Id, ct))
        {
            throw new BusinessRuleException("BookingConflict", "Selected staff member already has an overlapping appointment.");
        }

        booking.Reschedule(req.NewStartAtUtc, newEnd);
        await _uow.SaveChangesAsync(ct);
        return MapBooking(booking);
    }

    public async Task<AppointmentBookingDto> UpdateBookingStatusAsync(Guid bookingId, AppointmentStatus status, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var booking = await _repo.GetBookingByIdAsync(orgId, bookingId, ct) ?? throw new NotFoundException(nameof(AppointmentBooking), bookingId);
        booking.UpdateStatus(status);
        await _uow.SaveChangesAsync(ct);
        return MapBooking(booking);
    }

    private static SalesInvoiceDto MapInv(SalesInvoice i) =>
        new(i.Id, i.CustomerId, i.InvoiceNumber, i.InvoiceDate, i.DueDate, i.Status.ToString(), i.Subtotal, i.DiscountTotal, i.TaxTotal, i.GrandTotal, i.PaidAmount);

    private static CrmLeadDto MapLead(CrmLead l) =>
        new(l.Id, l.LeadNumber, l.Name, l.Company, l.Phone, l.Email, l.Source, l.Stage.ToString(), l.EstimatedValue, l.ConvertedCustomerId);

    private static AppointmentBookingDto MapBooking(AppointmentBooking b) =>
        new(b.Id, b.BranchId, b.ServiceId, b.BookingNumber, b.CustomerName, b.CustomerPhone, b.StaffUserId, b.StartAtUtc, b.EndAtUtc, b.Status.ToString());
}
