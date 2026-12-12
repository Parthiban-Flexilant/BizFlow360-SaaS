using BizFlow360.Domain.Entities.Garage;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BizFlow360.Infrastructure.Persistence.Configurations;

public sealed class GarageServicePackageConfiguration : IEntityTypeConfiguration<GarageServicePackage>
{
    public void Configure(EntityTypeBuilder<GarageServicePackage> builder)
    {
        builder.ToTable("GarageServicePackages");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
        builder.Property(x => x.Category).IsRequired().HasMaxLength(80);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property(x => x.DefaultLabourAmount).HasPrecision(18, 2);
        builder.Property(x => x.DefaultPartsAmount).HasPrecision(18, 2);
        builder.Property(x => x.EstimatedHours).HasPrecision(6, 2);
        builder.HasIndex(x => new { x.OrganizationId, x.Code }).IsUnique().HasDatabaseName("IX_GarageServicePackages_Org_Code");
    }
}

public sealed class GarageVehicleInspectionConfiguration : IEntityTypeConfiguration<GarageVehicleInspection>
{
    public void Configure(EntityTypeBuilder<GarageVehicleInspection> builder)
    {
        builder.ToTable("GarageVehicleInspections");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.InspectorName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.FuelLevel).IsRequired().HasMaxLength(30);
        builder.Property(x => x.OverallCondition).IsRequired().HasMaxLength(40);
        builder.Property(x => x.SummaryNotes).HasMaxLength(1000);
        builder.HasMany(x => x.Items).WithOne().HasForeignKey(i => i.InspectionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.OrganizationId, x.JobCardId }).HasDatabaseName("IX_GarageVehicleInspections_Org_JobCard");
    }
}

public sealed class GarageInspectionItemConfiguration : IEntityTypeConfiguration<GarageInspectionItem>
{
    public void Configure(EntityTypeBuilder<GarageInspectionItem> builder)
    {
        builder.ToTable("GarageInspectionItems");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CheckPoint).IsRequired().HasMaxLength(150);
        builder.Property(x => x.Rating).IsRequired().HasMaxLength(30);
        builder.Property(x => x.Notes).HasMaxLength(400);
        builder.HasIndex(x => new { x.OrganizationId, x.InspectionId }).HasDatabaseName("IX_GarageInspectionItems_Org_Insp");
    }
}

public sealed class GarageEstimateConfiguration : IEntityTypeConfiguration<GarageEstimate>
{
    public void Configure(EntityTypeBuilder<GarageEstimate> builder)
    {
        builder.ToTable("GarageEstimates");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.EstimateNumber).IsRequired().HasMaxLength(40);
        builder.Property(x => x.EstimatedLabour).HasPrecision(18, 2);
        builder.Property(x => x.EstimatedParts).HasPrecision(18, 2);
        builder.Property(x => x.TaxAmount).HasPrecision(18, 2);
        builder.Property(x => x.TotalAmount).HasPrecision(18, 2);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(30);
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.HasIndex(x => new { x.OrganizationId, x.EstimateNumber }).IsUnique().HasDatabaseName("IX_GarageEstimates_Org_Number");
        builder.HasIndex(x => new { x.OrganizationId, x.JobCardId }).HasDatabaseName("IX_GarageEstimates_Org_JobCard");
    }
}

public sealed class GarageServiceReminderConfiguration : IEntityTypeConfiguration<GarageServiceReminder>
{
    public void Configure(EntityTypeBuilder<GarageServiceReminder> builder)
    {
        builder.ToTable("GarageServiceReminders");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ReminderType).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(30);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.HasIndex(x => new { x.OrganizationId, x.Status, x.DueDateUtc }).HasDatabaseName("IX_GarageServiceReminders_Org_Status_Due");
    }
}