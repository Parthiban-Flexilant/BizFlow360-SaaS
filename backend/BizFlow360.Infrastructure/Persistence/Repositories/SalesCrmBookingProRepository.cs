using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities.Appointments;
using BizFlow360.Domain.Entities.Crm;
using BizFlow360.Domain.Entities.Sales;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Infrastructure.Persistence.Repositories;

public sealed class SalesCrmBookingProRepository : ISalesCrmBookingProRepository
{
    private readonly ApplicationDbContext _db;
    public SalesCrmBookingProRepository(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<PosCashierShift>> GetShiftsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.PosCashierShifts.AsNoTracking().Where(s => s.OrganizationId == orgId).OrderByDescending(s => s.OpenedAtUtc).ToListAsync(ct);

    public Task<PosCashierShift?> GetShiftByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.PosCashierShifts.FirstOrDefaultAsync(s => s.OrganizationId == orgId && s.Id == id, ct);

    public async Task AddShiftAsync(PosCashierShift shift, CancellationToken ct = default) =>
        await _db.PosCashierShifts.AddAsync(shift, ct);

    public async Task<IReadOnlyList<SalesQuotation>> GetQuotationsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.SalesQuotations.AsNoTracking().Where(q => q.OrganizationId == orgId).OrderByDescending(q => q.QuoteDate).ToListAsync(ct);

    public Task<SalesQuotation?> GetQuotationByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.SalesQuotations.FirstOrDefaultAsync(q => q.OrganizationId == orgId && q.Id == id, ct);

    public async Task AddQuotationAsync(SalesQuotation quote, CancellationToken ct = default) =>
        await _db.SalesQuotations.AddAsync(quote, ct);

    public async Task<IReadOnlyList<SalesReturn>> GetSalesReturnsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.SalesReturns.AsNoTracking().Where(r => r.OrganizationId == orgId).OrderByDescending(r => r.ReturnDate).ToListAsync(ct);

    public async Task AddSalesReturnAsync(SalesReturn ret, CancellationToken ct = default) =>
        await _db.SalesReturns.AddAsync(ret, ct);

    public async Task<IReadOnlyList<CrmDeal>> GetDealsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.CrmDeals.AsNoTracking().Where(d => d.OrganizationId == orgId).OrderByDescending(d => d.CreatedAtUtc).ToListAsync(ct);

    public Task<CrmDeal?> GetDealByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.CrmDeals.FirstOrDefaultAsync(d => d.OrganizationId == orgId && d.Id == id, ct);

    public async Task AddDealAsync(CrmDeal deal, CancellationToken ct = default) =>
        await _db.CrmDeals.AddAsync(deal, ct);

    public async Task<IReadOnlyList<CrmLead>> GetLeadsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.CrmLeads.AsNoTracking().Where(l => l.OrganizationId == orgId).ToListAsync(ct);

    public async Task<IReadOnlyList<CrmActivity>> GetActivitiesAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.CrmActivities.AsNoTracking().Where(a => a.OrganizationId == orgId).OrderByDescending(a => a.CreatedAtUtc).ToListAsync(ct);

    public async Task AddActivityAsync(CrmActivity activity, CancellationToken ct = default) =>
        await _db.CrmActivities.AddAsync(activity, ct);

    public async Task<IReadOnlyList<AppointmentStaffSchedule>> GetStaffSchedulesAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.AppointmentStaffSchedules.AsNoTracking().Where(s => s.OrganizationId == orgId).OrderBy(s => s.DayOfWeek).ToListAsync(ct);

    public async Task AddStaffScheduleAsync(AppointmentStaffSchedule schedule, CancellationToken ct = default) =>
        await _db.AppointmentStaffSchedules.AddAsync(schedule, ct);

    public async Task<IReadOnlyList<AppointmentHoliday>> GetHolidaysAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.AppointmentHolidays.AsNoTracking().Where(h => h.OrganizationId == orgId).OrderBy(h => h.HolidayDate).ToListAsync(ct);

    public async Task AddHolidayAsync(AppointmentHoliday holiday, CancellationToken ct = default) =>
        await _db.AppointmentHolidays.AddAsync(holiday, ct);

    public async Task<IReadOnlyList<AppointmentBooking>> GetBookingsOnDateAsync(Guid orgId, DateOnly date, string? staffName, CancellationToken ct = default)
    {
        var dayStart = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var dayEnd = dayStart.AddDays(1);
        var q = _db.AppointmentBookings.AsNoTracking().Where(b => b.OrganizationId == orgId && b.StartAtUtc >= dayStart && b.StartAtUtc < dayEnd);
        if (!string.IsNullOrWhiteSpace(staffName)) q = q.Where(b => b.StaffUserId == staffName.Trim());
        return await q.ToListAsync(ct);
    }
}