using BizFlow360.Domain.Entities.Appointments;
using BizFlow360.Domain.Entities.Crm;
using BizFlow360.Domain.Entities.Sales;

namespace BizFlow360.Application.Common.Interfaces;

public interface ISalesCrmBookingProRepository
{
    Task<IReadOnlyList<PosCashierShift>> GetShiftsAsync(Guid orgId, CancellationToken ct = default);
    Task<PosCashierShift?> GetShiftByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddShiftAsync(PosCashierShift shift, CancellationToken ct = default);

    Task<IReadOnlyList<SalesQuotation>> GetQuotationsAsync(Guid orgId, CancellationToken ct = default);
    Task<SalesQuotation?> GetQuotationByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddQuotationAsync(SalesQuotation quote, CancellationToken ct = default);

    Task<IReadOnlyList<SalesReturn>> GetSalesReturnsAsync(Guid orgId, CancellationToken ct = default);
    Task AddSalesReturnAsync(SalesReturn ret, CancellationToken ct = default);

    Task<IReadOnlyList<CrmDeal>> GetDealsAsync(Guid orgId, CancellationToken ct = default);
    Task<CrmDeal?> GetDealByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddDealAsync(CrmDeal deal, CancellationToken ct = default);
    Task<IReadOnlyList<CrmLead>> GetLeadsAsync(Guid orgId, CancellationToken ct = default);
    Task<IReadOnlyList<CrmActivity>> GetActivitiesAsync(Guid orgId, CancellationToken ct = default);
    Task AddActivityAsync(CrmActivity activity, CancellationToken ct = default);

    Task<IReadOnlyList<AppointmentStaffSchedule>> GetStaffSchedulesAsync(Guid orgId, CancellationToken ct = default);
    Task AddStaffScheduleAsync(AppointmentStaffSchedule schedule, CancellationToken ct = default);
    Task<IReadOnlyList<AppointmentHoliday>> GetHolidaysAsync(Guid orgId, CancellationToken ct = default);
    Task AddHolidayAsync(AppointmentHoliday holiday, CancellationToken ct = default);
    Task<IReadOnlyList<AppointmentBooking>> GetBookingsOnDateAsync(Guid orgId, DateOnly date, string? staffName, CancellationToken ct = default);
}