using BizFlow360.Domain.Entities.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BizFlow360.Infrastructure.Persistence.Configurations;

public sealed class InventoryStockCountConfiguration : IEntityTypeConfiguration<InventoryStockCount>
{
    public void Configure(EntityTypeBuilder<InventoryStockCount> builder)
    {
        builder.ToTable("InventoryStockCounts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.SystemQuantity).HasPrecision(18, 3);
        builder.Property(x => x.CountedQuantity).HasPrecision(18, 3);
        builder.Property(x => x.Variance).HasPrecision(18, 3);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.HasIndex(x => new { x.OrganizationId, x.CountedAtUtc });
    }
}

public sealed class InventoryBatchLotConfiguration : IEntityTypeConfiguration<InventoryBatchLot>
{
    public void Configure(EntityTypeBuilder<InventoryBatchLot> builder)
    {
        builder.ToTable("InventoryBatchLots");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.BatchNumber).IsRequired().HasMaxLength(60);
        builder.Property(x => x.QuantityRemaining).HasPrecision(18, 3);
        builder.Property(x => x.UnitCost).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.OrganizationId, x.ProductId, x.BatchNumber });
    }
}

public sealed class PurchaseRequisitionConfiguration : IEntityTypeConfiguration<PurchaseRequisition>
{
    public void Configure(EntityTypeBuilder<PurchaseRequisition> builder)
    {
        builder.ToTable("PurchaseRequisitions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RequisitionNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.RequestedQuantity).HasPrecision(18, 3);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(30);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.HasIndex(x => new { x.OrganizationId, x.RequisitionNumber }).IsUnique();
    }
}

public sealed class PurchaseReturnConfiguration : IEntityTypeConfiguration<PurchaseReturn>
{
    public void Configure(EntityTypeBuilder<PurchaseReturn> builder)
    {
        builder.ToTable("PurchaseReturns");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ReturnNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Quantity).HasPrecision(18, 3);
        builder.Property(x => x.UnitCost).HasPrecision(18, 2);
        builder.Property(x => x.TotalCreditAmount).HasPrecision(18, 2);
        builder.Property(x => x.Reason).IsRequired().HasMaxLength(400);
        builder.HasIndex(x => new { x.OrganizationId, x.ReturnNumber }).IsUnique();
    }
}