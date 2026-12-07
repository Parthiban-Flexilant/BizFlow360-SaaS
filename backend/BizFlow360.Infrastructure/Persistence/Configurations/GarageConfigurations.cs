using BizFlow360.Domain.Entities.Garage;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BizFlow360.Infrastructure.Persistence.Configurations;

public sealed class GarageCustomerConfiguration : IEntityTypeConfiguration<GarageCustomer>
{
    public void Configure(EntityTypeBuilder<GarageCustomer> builder)
    {
        builder.ToTable("GarageCustomers");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.OrganizationId).IsRequired();
        builder.Property(c => c.Name).IsRequired().HasMaxLength(150);
        builder.Property(c => c.Phone).IsRequired().HasMaxLength(30);
        builder.Property(c => c.Email).HasMaxLength(256);
        builder.Property(c => c.Address).HasMaxLength(350);
        builder.Property(c => c.Notes).HasMaxLength(1000);

        builder.HasIndex(c => new { c.OrganizationId, c.Name })
            .HasDatabaseName("IX_GarageCustomers_OrgId_Name");

        builder.HasIndex(c => new { c.OrganizationId, c.Phone })
            .HasDatabaseName("IX_GarageCustomers_OrgId_Phone");
    }
}

public sealed class GarageVehicleConfiguration : IEntityTypeConfiguration<GarageVehicle>
{
    public void Configure(EntityTypeBuilder<GarageVehicle> builder)
    {
        builder.ToTable("GarageVehicles");
        builder.HasKey(v => v.Id);

        builder.Property(v => v.OrganizationId).IsRequired();
        builder.Property(v => v.CustomerId).IsRequired();
        builder.Property(v => v.RegistrationNumber).IsRequired().HasMaxLength(30);
        builder.Property(v => v.Make).IsRequired().HasMaxLength(80);
        builder.Property(v => v.Model).IsRequired().HasMaxLength(80);
        builder.Property(v => v.FuelType).HasMaxLength(40);

        builder.HasIndex(v => new { v.OrganizationId, v.RegistrationNumber })
            .IsUnique()
            .HasDatabaseName("IX_GarageVehicles_OrgId_RegNumber");

        builder.HasIndex(v => new { v.OrganizationId, v.CustomerId })
            .HasDatabaseName("IX_GarageVehicles_OrgId_CustomerId");

        builder.HasOne(v => v.Customer)
            .WithMany(c => c.Vehicles)
            .HasForeignKey(v => v.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class GarageJobCardConfiguration : IEntityTypeConfiguration<GarageJobCard>
{
    public void Configure(EntityTypeBuilder<GarageJobCard> builder)
    {
        builder.ToTable("GarageJobCards");
        builder.HasKey(j => j.Id);

        builder.Property(j => j.OrganizationId).IsRequired();
        builder.Property(j => j.BranchId).IsRequired();
        builder.Property(j => j.CustomerId).IsRequired();
        builder.Property(j => j.VehicleId).IsRequired();
        builder.Property(j => j.JobNumber).IsRequired().HasMaxLength(40);
        builder.Property(j => j.Complaint).IsRequired().HasMaxLength(1000);
        builder.Property(j => j.Diagnosis).HasMaxLength(2000);
        builder.Property(j => j.TechnicianName).HasMaxLength(120);
        builder.Property(j => j.Status).HasConversion<int>().IsRequired();
        builder.Property(j => j.InvoiceNumber).HasMaxLength(40);
        builder.Property(j => j.RowVersion).IsRowVersion();

        builder.HasIndex(j => new { j.OrganizationId, j.JobNumber })
            .IsUnique()
            .HasDatabaseName("IX_GarageJobCards_OrgId_JobNumber");

        builder.HasIndex(j => new { j.OrganizationId, j.InvoiceNumber })
            .IsUnique()
            .HasFilter("[InvoiceNumber] IS NOT NULL")
            .HasDatabaseName("IX_GarageJobCards_OrgId_InvoiceNumber");

        builder.HasIndex(j => new { j.OrganizationId, j.Status })
            .HasDatabaseName("IX_GarageJobCards_OrgId_Status");

        builder.HasIndex(j => new { j.OrganizationId, j.VehicleId })
            .HasDatabaseName("IX_GarageJobCards_OrgId_VehicleId");

        builder.HasOne(j => j.Branch)
            .WithMany()
            .HasForeignKey(j => j.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(j => j.Customer)
            .WithMany(c => c.JobCards)
            .HasForeignKey(j => j.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(j => j.Vehicle)
            .WithMany(v => v.JobCards)
            .HasForeignKey(j => j.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class GarageJobCardItemConfiguration : IEntityTypeConfiguration<GarageJobCardItem>
{
    public void Configure(EntityTypeBuilder<GarageJobCardItem> builder)
    {
        builder.ToTable("GarageJobCardItems");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();

        builder.Property(i => i.OrganizationId).IsRequired();
        builder.Property(i => i.JobCardId).IsRequired();
        builder.Property(i => i.ItemType).HasConversion<int>().IsRequired();
        builder.Property(i => i.Description).IsRequired().HasMaxLength(250);

        builder.HasIndex(i => new { i.OrganizationId, i.JobCardId })
            .HasDatabaseName("IX_GarageJobCardItems_OrgId_JobCardId");

        builder.HasOne(i => i.JobCard)
            .WithMany(j => j.Items)
            .HasForeignKey(i => i.JobCardId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class GarageJobCardStatusHistoryConfiguration : IEntityTypeConfiguration<GarageJobCardStatusHistory>
{
    public void Configure(EntityTypeBuilder<GarageJobCardStatusHistory> builder)
    {
        builder.ToTable("GarageJobCardStatusHistories");
        builder.HasKey(h => h.Id);
        builder.Property(h => h.Id).ValueGeneratedNever();

        builder.Property(h => h.OrganizationId).IsRequired();
        builder.Property(h => h.JobCardId).IsRequired();
        builder.Property(h => h.FromStatus).HasConversion<int?>();
        builder.Property(h => h.ToStatus).HasConversion<int>().IsRequired();
        builder.Property(h => h.Note).HasMaxLength(500);
        builder.Property(h => h.ChangedByUserId).IsRequired().HasMaxLength(128);
        builder.Property(h => h.ChangedAtUtc).IsRequired();

        builder.HasIndex(h => new { h.OrganizationId, h.JobCardId })
            .HasDatabaseName("IX_GarageJobCardStatusHistories_OrgId_JobCardId");

        builder.HasOne(h => h.JobCard)
            .WithMany(j => j.StatusHistory)
            .HasForeignKey(h => h.JobCardId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class GaragePaymentConfiguration : IEntityTypeConfiguration<GaragePayment>
{
    public void Configure(EntityTypeBuilder<GaragePayment> builder)
    {
        builder.ToTable("GaragePayments");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.OrganizationId).IsRequired();
        builder.Property(p => p.JobCardId).IsRequired();
        builder.Property(p => p.Method).HasConversion<int>().IsRequired();
        builder.Property(p => p.Reference).HasMaxLength(120);
        builder.Property(p => p.PaidAtUtc).IsRequired();
        builder.Property(p => p.RecordedByUserId).IsRequired().HasMaxLength(128);

        builder.HasIndex(p => new { p.OrganizationId, p.JobCardId })
            .HasDatabaseName("IX_GaragePayments_OrgId_JobCardId");

        builder.HasOne(p => p.JobCard)
            .WithMany(j => j.Payments)
            .HasForeignKey(p => p.JobCardId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
