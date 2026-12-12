using BizFlow360.Domain.Entities.Appointments;
using BizFlow360.Domain.Entities.Crm;
using BizFlow360.Domain.Entities.Sales;

namespace BizFlow360.Application.Common.Interfaces;

public interface ISalesCrmBookingRepository
{
    Task<IReadOnlyList<SalesCustomer>> GetCustomersAsync(Guid orgId, string? search, CancellationToken ct = default);
    Task<SalesCustomer?> GetCustomerByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddCustomerAsync(SalesCustomer customer, CancellationToken ct = default);

    Task<IReadOnlyList<SalesOrder>> GetOrdersAsync(Guid orgId, CancellationToken ct = default);
    Task AddOrderAsync(SalesOrder order, CancellationToken ct = default);

    Task<IReadOnlyList<SalesInvoice>> GetInvoicesAsync(Guid orgId, CancellationToken ct = default);
    Task<SalesInvoice?> GetInvoiceByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddInvoiceAsync(SalesInvoice invoice, CancellationToken ct = default);
    Task AddPaymentAsync(SalesPayment payment, CancellationToken ct = default);

    Task<IReadOnlyList<CrmLead>> GetLeadsAsync(Guid orgId, string? stage, CancellationToken ct = default);
    Task<CrmLead?> GetLeadByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddLeadAsync(CrmLead lead, CancellationToken ct = default);
    Task<IReadOnlyList<CrmActivity>> GetActivitiesByLeadAsync(Guid orgId, Guid leadId, CancellationToken ct = default);
    Task AddActivityAsync(CrmActivity activity, CancellationToken ct = default);

    Task<IReadOnlyList<ServiceCatalogItem>> GetServicesAsync(Guid orgId, CancellationToken ct = default);
    Task<ServiceCatalogItem?> GetServiceByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddServiceAsync(ServiceCatalogItem item, CancellationToken ct = default);

    Task<IReadOnlyList<AppointmentBooking>> GetBookingsAsync(Guid orgId, CancellationToken ct = default);
    Task<AppointmentBooking?> GetBookingByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task<bool> HasBookingConflictAsync(Guid orgId, string staffUserId, DateTime startUtc, DateTime endUtc, Guid? excludeId = null, CancellationToken ct = default);
    Task AddBookingAsync(AppointmentBooking booking, CancellationToken ct = default);
}
