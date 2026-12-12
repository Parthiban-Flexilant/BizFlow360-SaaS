using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities.Crm;
using BizFlow360.Domain.Entities.Inventory;
using BizFlow360.Domain.Entities.Sales;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Operations;

public sealed record OpenShiftRequest(Guid BranchId, string CashierName, decimal OpeningFloat);
public sealed record CloseShiftRequest(decimal ClosingCashCount, decimal ExpectedCash);
public sealed record PosCashierShiftDto(Guid Id, Guid BranchId, string CashierName, decimal OpeningFloat, decimal? ClosingCashCount, decimal? ExpectedCash, decimal? Variance, string Status, DateTime OpenedAtUtc, DateTime? ClosedAtUtc);

public sealed record CreateSalesQuotationRequest(Guid CustomerId, DateOnly QuoteDate, DateOnly? ValidUntil, decimal GrandTotal, string? Notes);
public sealed record SalesQuotationDto(Guid Id, string QuoteNumber, Guid CustomerId, DateOnly QuoteDate, DateOnly? ValidUntil, decimal GrandTotal, string Status, string? Notes);

public sealed record CreateSalesReturnRequest(Guid CustomerId, Guid WarehouseId, Guid ProductId, decimal Quantity, decimal UnitPrice, string Reason, DateOnly ReturnDate);
public sealed record SalesReturnDto(Guid Id, string ReturnNumber, Guid CustomerId, Guid WarehouseId, Guid ProductId, decimal Quantity, decimal UnitPrice, decimal RefundAmount, string Reason, DateOnly ReturnDate);

public sealed record CreateCrmDealRequest(string Title, Guid? LeadId, Guid? CustomerId, decimal ExpectedValue, int ProbabilityPercent, DateOnly? ExpectedCloseDate, string? OwnerName);
public sealed record CrmDealDto(Guid Id, string DealNumber, string Title, Guid? LeadId, Guid? CustomerId, string Stage, decimal ExpectedValue, int ProbabilityPercent, DateOnly? ExpectedCloseDate, string? OwnerName);
public sealed record CrmFunnelStageDto(string Stage, int DealCount, decimal TotalValue, decimal WeightedValue);
public sealed record CrmFunnelSummaryDto(int TotalLeads, int ConvertedLeads, int TotalDeals, decimal PipelineValue, decimal WeightedForecast, IReadOnlyList<CrmFunnelStageDto> Stages);

public sealed record CreateStaffScheduleRequest(string StaffName, int DayOfWeek, TimeOnly StartTime, TimeOnly EndTime, bool IsAvailable = true);
public sealed record StaffScheduleDto(Guid Id, string StaffName, int DayOfWeek, TimeOnly StartTime, TimeOnly EndTime, bool IsAvailable);
public sealed record CreateHolidayRequest(string Title, DateOnly HolidayDate, Guid? BranchId, string? Notes);
public sealed record AppointmentHolidayDto(Guid Id, string Title, DateOnly HolidayDate, Guid? BranchId, string? Notes);
public sealed record AvailableSlotDto(string StartTime, string EndTime, bool IsAvailable);

public interface ISalesCrmBookingProService
{
    Task<IReadOnlyList<PosCashierShiftDto>> GetShiftsAsync(CancellationToken ct = default);
    Task<PosCashierShiftDto> OpenShiftAsync(OpenShiftRequest req, CancellationToken ct = default);
    Task<PosCashierShiftDto> CloseShiftAsync(Guid id, CloseShiftRequest req, CancellationToken ct = default);

    Task<IReadOnlyList<SalesQuotationDto>> GetQuotationsAsync(CancellationToken ct = default);
    Task<SalesQuotationDto> CreateQuotationAsync(CreateSalesQuotationRequest req, CancellationToken ct = default);
    Task<SalesQuotationDto> UpdateQuotationStatusAsync(Guid id, string status, CancellationToken ct = default);

    Task<IReadOnlyList<SalesReturnDto>> GetSalesReturnsAsync(CancellationToken ct = default);
    Task<SalesReturnDto> CreateSalesReturnAsync(CreateSalesReturnRequest req, CancellationToken ct = default);

    Task<IReadOnlyList<CrmDealDto>> GetDealsAsync(CancellationToken ct = default);
    Task<CrmDealDto> CreateDealAsync(CreateCrmDealRequest req, CancellationToken ct = default);
    Task<CrmDealDto> MoveDealStageAsync(Guid id, string stage, int? probabilityPercent, CancellationToken ct = default);
    Task<CrmFunnelSummaryDto> GetCrmFunnelSummaryAsync(CancellationToken ct = default);

    Task<IReadOnlyList<StaffScheduleDto>> GetStaffSchedulesAsync(CancellationToken ct = default);
    Task<StaffScheduleDto> CreateStaffScheduleAsync(CreateStaffScheduleRequest req, CancellationToken ct = default);
    Task<IReadOnlyList<AppointmentHolidayDto>> GetHolidaysAsync(CancellationToken ct = default);
    Task<AppointmentHolidayDto> CreateHolidayAsync(CreateHolidayRequest req, CancellationToken ct = default);
    Task<IReadOnlyList<AvailableSlotDto>> GetAvailableSlotsAsync(DateOnly date, string? staffName, int slotMinutes = 30, CancellationToken ct = default);
}

public sealed class SalesCrmBookingProService : ISalesCrmBookingProService
{
    private readonly ISalesCrmBookingProRepository _proRepo;
    private readonly IInventoryPurchaseRepository _invRepo;
    private readonly ICurrentOrganizationService _org;
    private readonly IUnitOfWork _uow;

    public SalesCrmBookingProService(
        ISalesCrmBookingProRepository proRepo,
        IInventoryPurchaseRepository invRepo,
        ICurrentOrganizationService org,
        IUnitOfWork uow)
    {
        _proRepo = proRepo;
        _invRepo = invRepo;
        _org = org;
        _uow = uow;
    }

    public async Task<IReadOnlyList<PosCashierShiftDto>> GetShiftsAsync(CancellationToken ct = default) =>
        (await _proRepo.GetShiftsAsync(_org.GetCurrentOrganizationId(), ct))
            .Select(s => new PosCashierShiftDto(s.Id, s.BranchId, s.CashierName, s.OpeningFloat, s.ClosingCashCount, s.ExpectedCash, s.Variance, s.Status, s.OpenedAtUtc, s.ClosedAtUtc)).ToList();

    public async Task<PosCashierShiftDto> OpenShiftAsync(OpenShiftRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var shift = PosCashierShift.Open(orgId, req.BranchId, req.CashierName, req.OpeningFloat);
        await _proRepo.AddShiftAsync(shift, ct);
        await _uow.SaveChangesAsync(ct);
        return new PosCashierShiftDto(shift.Id, shift.BranchId, shift.CashierName, shift.OpeningFloat, shift.ClosingCashCount, shift.ExpectedCash, shift.Variance, shift.Status, shift.OpenedAtUtc, shift.ClosedAtUtc);
    }

    public async Task<PosCashierShiftDto> CloseShiftAsync(Guid id, CloseShiftRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var shift = await _proRepo.GetShiftByIdAsync(orgId, id, ct) ?? throw new NotFoundException(nameof(PosCashierShift), id);
        shift.Close(req.ClosingCashCount, req.ExpectedCash);
        await _uow.SaveChangesAsync(ct);
        return new PosCashierShiftDto(shift.Id, shift.BranchId, shift.CashierName, shift.OpeningFloat, shift.ClosingCashCount, shift.ExpectedCash, shift.Variance, shift.Status, shift.OpenedAtUtc, shift.ClosedAtUtc);
    }

    public async Task<IReadOnlyList<SalesQuotationDto>> GetQuotationsAsync(CancellationToken ct = default) =>
        (await _proRepo.GetQuotationsAsync(_org.GetCurrentOrganizationId(), ct))
            .Select(q => new SalesQuotationDto(q.Id, q.QuoteNumber, q.CustomerId, q.QuoteDate, q.ValidUntil, q.GrandTotal, q.Status, q.Notes)).ToList();

    public async Task<SalesQuotationDto> CreateQuotationAsync(CreateSalesQuotationRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var num = $"QT-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
        var q = SalesQuotation.Create(orgId, num, req.CustomerId, req.QuoteDate, req.ValidUntil, req.GrandTotal, req.Notes);
        await _proRepo.AddQuotationAsync(q, ct);
        await _uow.SaveChangesAsync(ct);
        return new SalesQuotationDto(q.Id, q.QuoteNumber, q.CustomerId, q.QuoteDate, q.ValidUntil, q.GrandTotal, q.Status, q.Notes);
    }

    public async Task<SalesQuotationDto> UpdateQuotationStatusAsync(Guid id, string status, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var q = await _proRepo.GetQuotationByIdAsync(orgId, id, ct) ?? throw new NotFoundException(nameof(SalesQuotation), id);
        q.SetStatus(status);
        await _uow.SaveChangesAsync(ct);
        return new SalesQuotationDto(q.Id, q.QuoteNumber, q.CustomerId, q.QuoteDate, q.ValidUntil, q.GrandTotal, q.Status, q.Notes);
    }

    public async Task<IReadOnlyList<SalesReturnDto>> GetSalesReturnsAsync(CancellationToken ct = default) =>
        (await _proRepo.GetSalesReturnsAsync(_org.GetCurrentOrganizationId(), ct))
            .Select(r => new SalesReturnDto(r.Id, r.ReturnNumber, r.CustomerId, r.WarehouseId, r.ProductId, r.Quantity, r.UnitPrice, r.RefundAmount, r.Reason, r.ReturnDate)).ToList();

    public async Task<SalesReturnDto> CreateSalesReturnAsync(CreateSalesReturnRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var wh = await _invRepo.GetWarehouseByIdAsync(orgId, req.WarehouseId, ct) ?? throw new NotFoundException(nameof(Warehouse), req.WarehouseId);
        var prod = await _invRepo.GetProductByIdAsync(orgId, req.ProductId, ct) ?? throw new NotFoundException(nameof(InventoryProduct), req.ProductId);

        var stock = await _invRepo.GetStockAsync(orgId, wh.Id, prod.Id, ct);
        if (stock is null)
        {
            stock = WarehouseStock.Create(orgId, wh.Id, prod.Id);
            await _invRepo.AddStockAsync(stock, ct);
        }

        var bal = stock.ApplyDelta(req.Quantity, wh.AllowNegativeStock);
        var num = $"SRET-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
        var ret = SalesReturn.Create(orgId, num, req.CustomerId, wh.Id, prod.Id, req.Quantity, req.UnitPrice, req.Reason, req.ReturnDate);

        await _invRepo.AddStockLedgerAsync(StockLedgerEntry.Create(
            orgId, wh.Id, prod.Id, StockTransactionType.Adjustment, req.Quantity, bal, prod.CostPrice,
            "SalesReturn", ret.Id.ToString(), null, null, $"Sales return: {req.Reason}"), ct);

        await _proRepo.AddSalesReturnAsync(ret, ct);
        await _uow.SaveChangesAsync(ct);
        return new SalesReturnDto(ret.Id, ret.ReturnNumber, ret.CustomerId, ret.WarehouseId, ret.ProductId, ret.Quantity, ret.UnitPrice, ret.RefundAmount, ret.Reason, ret.ReturnDate);
    }

    public async Task<IReadOnlyList<CrmDealDto>> GetDealsAsync(CancellationToken ct = default) =>
        (await _proRepo.GetDealsAsync(_org.GetCurrentOrganizationId(), ct))
            .Select(d => new CrmDealDto(d.Id, d.DealNumber, d.Title, d.LeadId, d.CustomerId, d.Stage, d.ExpectedValue, d.ProbabilityPercent, d.ExpectedCloseDate, d.OwnerName)).ToList();

    public async Task<CrmDealDto> CreateDealAsync(CreateCrmDealRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var num = $"DL-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
        var deal = CrmDeal.Create(orgId, num, req.Title, req.LeadId, req.CustomerId, req.ExpectedValue, req.ProbabilityPercent, req.ExpectedCloseDate, req.OwnerName);
        await _proRepo.AddDealAsync(deal, ct);
        await _uow.SaveChangesAsync(ct);
        return new CrmDealDto(deal.Id, deal.DealNumber, deal.Title, deal.LeadId, deal.CustomerId, deal.Stage, deal.ExpectedValue, deal.ProbabilityPercent, deal.ExpectedCloseDate, deal.OwnerName);
    }

    public async Task<CrmDealDto> MoveDealStageAsync(Guid id, string stage, int? probabilityPercent, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var deal = await _proRepo.GetDealByIdAsync(orgId, id, ct) ?? throw new NotFoundException(nameof(CrmDeal), id);
        deal.MoveStage(stage, probabilityPercent);
        await _uow.SaveChangesAsync(ct);
        return new CrmDealDto(deal.Id, deal.DealNumber, deal.Title, deal.LeadId, deal.CustomerId, deal.Stage, deal.ExpectedValue, deal.ProbabilityPercent, deal.ExpectedCloseDate, deal.OwnerName);
    }

    public async Task<CrmFunnelSummaryDto> GetCrmFunnelSummaryAsync(CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var leads = await _proRepo.GetLeadsAsync(orgId, ct);
        var deals = await _proRepo.GetDealsAsync(orgId, ct);

        var stages = deals.GroupBy(d => d.Stage)
            .Select(g => new CrmFunnelStageDto(
                g.Key,
                g.Count(),
                decimal.Round(g.Sum(x => x.ExpectedValue), 2),
                decimal.Round(g.Sum(x => x.ExpectedValue * (x.ProbabilityPercent / 100m)), 2)))
            .ToList();

        return new CrmFunnelSummaryDto(
            leads.Count,
            leads.Count(l => l.Stage == CrmLeadStage.Won),
            deals.Count,
            decimal.Round(deals.Sum(d => d.ExpectedValue), 2),
            decimal.Round(deals.Sum(d => d.ExpectedValue * (d.ProbabilityPercent / 100m)), 2),
            stages);
    }

    public async Task<IReadOnlyList<StaffScheduleDto>> GetStaffSchedulesAsync(CancellationToken ct = default) =>
        (await _proRepo.GetStaffSchedulesAsync(_org.GetCurrentOrganizationId(), ct))
            .Select(s => new StaffScheduleDto(s.Id, s.StaffName, s.DayOfWeek, s.StartTime, s.EndTime, s.IsAvailable)).ToList();

    public async Task<StaffScheduleDto> CreateStaffScheduleAsync(CreateStaffScheduleRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var s = AppointmentStaffSchedule.Create(orgId, req.StaffName, req.DayOfWeek, req.StartTime, req.EndTime, req.IsAvailable);
        await _proRepo.AddStaffScheduleAsync(s, ct);
        await _uow.SaveChangesAsync(ct);
        return new StaffScheduleDto(s.Id, s.StaffName, s.DayOfWeek, s.StartTime, s.EndTime, s.IsAvailable);
    }

    public async Task<IReadOnlyList<AppointmentHolidayDto>> GetHolidaysAsync(CancellationToken ct = default) =>
        (await _proRepo.GetHolidaysAsync(_org.GetCurrentOrganizationId(), ct))
            .Select(h => new AppointmentHolidayDto(h.Id, h.Title, h.HolidayDate, h.BranchId, h.Notes)).ToList();

    public async Task<AppointmentHolidayDto> CreateHolidayAsync(CreateHolidayRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var h = AppointmentHoliday.Create(orgId, req.Title, req.HolidayDate, req.BranchId, req.Notes);
        await _proRepo.AddHolidayAsync(h, ct);
        await _uow.SaveChangesAsync(ct);
        return new AppointmentHolidayDto(h.Id, h.Title, h.HolidayDate, h.BranchId, h.Notes);
    }

    public async Task<IReadOnlyList<AvailableSlotDto>> GetAvailableSlotsAsync(DateOnly date, string? staffName, int slotMinutes = 30, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var holidays = await _proRepo.GetHolidaysAsync(orgId, ct);
        if (holidays.Any(h => h.HolidayDate == date))
            return [];

        var schedules = await _proRepo.GetStaffSchedulesAsync(orgId, ct);
        var dow = (int)date.DayOfWeek;
        var matched = schedules.FirstOrDefault(s => s.DayOfWeek == dow && (string.IsNullOrWhiteSpace(staffName) || s.StaffName.Equals(staffName.Trim(), StringComparison.OrdinalIgnoreCase)));

        var start = matched?.StartTime ?? new TimeOnly(9, 0);
        var end = matched?.EndTime ?? new TimeOnly(18, 0);
        if (matched is not null && !matched.IsAvailable) return [];

        var existing = await _proRepo.GetBookingsOnDateAsync(orgId, date, staffName, ct);
        var step = Math.Clamp(slotMinutes, 15, 120);
        var slots = new List<AvailableSlotDto>();
        for (var t = start; t.AddMinutes(step) <= end; t = t.AddMinutes(step))
        {
            var slotStartUtc = date.ToDateTime(t, DateTimeKind.Utc);
            var slotEndUtc = slotStartUtc.AddMinutes(step);
            var busy = existing.Any(b => b.Status != AppointmentStatus.Cancelled && b.StartAtUtc < slotEndUtc && b.EndAtUtc > slotStartUtc);
            slots.Add(new AvailableSlotDto(t.ToString("HH:mm"), t.AddMinutes(step).ToString("HH:mm"), !busy));
        }
        return slots;
    }
}