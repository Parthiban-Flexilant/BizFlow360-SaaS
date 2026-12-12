using BizFlow360.Domain.Entities.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BizFlow360.Infrastructure.Persistence.Configurations;

public sealed class PosCashierShiftConfiguration : IEntityTypeConfiguration<PosCashierShift>
{
    public void Configure(EntityTypeBuilder<PosCashierShift> builder)
    {
        builder.ToTable("PosCashierShifts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CashierName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.OpeningFloat).HasPrecision(18, 2);
        builder.Property(x => x.ClosingCashCount).HasPrecision(18, 2);
        builder.Property(x => x.ExpectedCash).HasPrecision(18, 2);
        builder.Property(x => x.Variance).HasPrecision(18, 2);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(20);
        builder.HasIndex(x => new { x.OrganizationId, x.OpenedAtUtc });
    }
}

public sealed class SalesQuotationConfiguration : IEntityTypeConfiguration<SalesQuotation>
{
    public void Configure(EntityTypeBuilder<SalesQuotation> builder)
    {
        builder.ToTable("SalesQuotations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.QuoteNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.GrandTotal).HasPrecision(18, 2);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(20);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.HasIndex(x => new { x.OrganizationId, x.QuoteNumber }).IsUnique();
    }
}

public sealed class SalesReturnConfiguration : IEntityTypeConfiguration<SalesReturn>
{
    public void Configure(EntityTypeBuilder<SalesReturn> builder)
    {
        builder.ToTable("SalesReturns");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ReturnNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Quantity).HasPrecision(18, 3);
        builder.Property(x => x.UnitPrice).HasPrecision(18, 2);
        builder.Property(x => x.RefundAmount).HasPrecision(18, 2);
        builder.Property(x => x.Reason).IsRequired().HasMaxLength(400);
        builder.HasIndex(x => new { x.OrganizationId, x.ReturnNumber }).IsUnique();
    }
}

public sealed class CrmDealConfiguration : IEntityTypeConfiguration<CrmDeal>
{
    public void Configure(EntityTypeBuilder<CrmDeal> builder)
    {
        builder.ToTable("CrmDeals");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.DealNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Stage).IsRequired().HasMaxLength(30);
        builder.Property(x => x.ExpectedValue).HasPrecision(18, 2);
        builder.Property(x => x.OwnerName).HasMaxLength(120);
        builder.HasIndex(x => new { x.OrganizationId, x.DealNumber }).IsUnique();
    }
}

public sealed class AppointmentStaffScheduleConfiguration : IEntityTypeConfiguration<AppointmentStaffSchedule>
{
    public void Configure(EntityTypeBuilder<AppointmentStaffSchedule> builder)
    {
        builder.ToTable("AppointmentStaffSchedules");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.StaffName).IsRequired().HasMaxLength(120);
        builder.HasIndex(x => new { x.OrganizationId, x.StaffName, x.DayOfWeek });
    }
}

public sealed class AppointmentHolidayConfiguration : IEntityTypeConfiguration<AppointmentHoliday>
{
    public void Configure(EntityTypeBuilder<AppointmentHoliday> builder)
    {
        builder.ToTable("AppointmentHolidays");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(150);
        builder.Property(x => x.Notes).HasMaxLength(400);
        builder.HasIndex(x => new { x.OrganizationId, x.HolidayDate });
    }
}