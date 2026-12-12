using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities.Appointments;
using BizFlow360.Domain.Entities.Crm;
using BizFlow360.Domain.Entities.Sales;
using BizFlow360.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Infrastructure.Persistence.Repositories;

public sealed class SalesCrmBookingRepository : ISalesCrmBookingRepository
{
    private readonly ApplicationDbContext _db;
    public SalesCrmBookingRepository(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<SalesCustomer>> GetCustomersAsync(Guid orgId, string? search, CancellationToken ct = default)
    {
        var q = _db.SalesCustomers.AsNoTracking().Where(x => x.OrganizationId == orgId && x.Status);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            q = q.Where(x => x.Name.Contains(term) || x.Code.Contains(term));
        }
        return await q.OrderBy(x => x.Name).ToListAsync(ct);
    }

    public Task<SalesCustomer?> GetCustomerByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.SalesCustomers.FirstOrDefaultAsync(x => x.OrganizationId == orgId && x.Id == id, ct);

    public async Task AddCustomerAsync(SalesCustomer customer, CancellationToken ct = default) => await _db.SalesCustomers.AddAsync(customer, ct);

    public async Task<IReadOnlyList<SalesOrder>> GetOrdersAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.SalesOrders.Include(x => x.Items).AsSplitQuery().AsNoTracking().Where(x => x.OrganizationId == orgId).OrderByDescending(x => x.OrderDate).ToListAsync(ct);

    public async Task AddOrderAsync(SalesOrder order, CancellationToken ct = default) => await _db.SalesOrders.AddAsync(order, ct);

    public async Task<IReadOnlyList<SalesInvoice>> GetInvoicesAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.SalesInvoices.Include(x => x.Items).AsSplitQuery().AsNoTracking().Where(x => x.OrganizationId == orgId).OrderByDescending(x => x.InvoiceDate).ToListAsync(ct);

    public Task<SalesInvoice?> GetInvoiceByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.SalesInvoices.Include(x => x.Items).FirstOrDefaultAsync(x => x.OrganizationId == orgId && x.Id == id, ct);

    public async Task AddInvoiceAsync(SalesInvoice invoice, CancellationToken ct = default) => await _db.SalesInvoices.AddAsync(invoice, ct);
    public async Task AddPaymentAsync(SalesPayment payment, CancellationToken ct = default) => await _db.SalesPayments.AddAsync(payment, ct);

    public async Task<IReadOnlyList<CrmLead>> GetLeadsAsync(Guid orgId, string? stage, CancellationToken ct = default)
    {
        var q = _db.CrmLeads.AsNoTracking().Where(x => x.OrganizationId == orgId);
        if (!string.IsNullOrWhiteSpace(stage) && Enum.TryParse<CrmLeadStage>(stage, true, out var parsed))
            q = q.Where(x => x.Stage == parsed);
        return await q.OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);
    }

    public Task<CrmLead?> GetLeadByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.CrmLeads.FirstOrDefaultAsync(x => x.OrganizationId == orgId && x.Id == id, ct);

    public async Task AddLeadAsync(CrmLead lead, CancellationToken ct = default) => await _db.CrmLeads.AddAsync(lead, ct);

    public async Task<IReadOnlyList<CrmActivity>> GetActivitiesByLeadAsync(Guid orgId, Guid leadId, CancellationToken ct = default) =>
        await _db.CrmActivities.AsNoTracking().Where(x => x.OrganizationId == orgId && x.LeadId == leadId).OrderByDescending(x => x.ScheduledAtUtc).ToListAsync(ct);

    public async Task AddActivityAsync(CrmActivity activity, CancellationToken ct = default) => await _db.CrmActivities.AddAsync(activity, ct);

    public async Task<IReadOnlyList<ServiceCatalogItem>> GetServicesAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.ServiceCatalogItems.AsNoTracking().Where(x => x.OrganizationId == orgId && x.Status).OrderBy(x => x.Name).ToListAsync(ct);

    public Task<ServiceCatalogItem?> GetServiceByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.ServiceCatalogItems.FirstOrDefaultAsync(x => x.OrganizationId == orgId && x.Id == id, ct);

    public async Task AddServiceAsync(ServiceCatalogItem item, CancellationToken ct = default) => await _db.ServiceCatalogItems.AddAsync(item, ct);

    public async Task<IReadOnlyList<AppointmentBooking>> GetBookingsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.AppointmentBookings.AsNoTracking().Where(x => x.OrganizationId == orgId).OrderByDescending(x => x.StartAtUtc).ToListAsync(ct);

    public Task<AppointmentBooking?> GetBookingByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.AppointmentBookings.FirstOrDefaultAsync(x => x.OrganizationId == orgId && x.Id == id, ct);

    public Task<bool> HasBookingConflictAsync(Guid orgId, string staffUserId, DateTime startUtc, DateTime endUtc, Guid? excludeId = null, CancellationToken ct = default) =>
        _db.AppointmentBookings.AnyAsync(b =>
            b.OrganizationId == orgId &&
            b.StaffUserId == staffUserId &&
            b.Status != AppointmentStatus.Cancelled &&
            b.Status != AppointmentStatus.NoShow &&
            (!excludeId.HasValue || b.Id != excludeId.Value) &&
            b.StartAtUtc < endUtc &&
            b.EndAtUtc > startUtc, ct);

    public async Task AddBookingAsync(AppointmentBooking booking, CancellationToken ct = default) => await _db.AppointmentBookings.AddAsync(booking, ct);
}
