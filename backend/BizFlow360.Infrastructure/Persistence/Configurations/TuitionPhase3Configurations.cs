using BizFlow360.Domain.Entities.Tuition;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BizFlow360.Infrastructure.Persistence.Configurations;

public sealed class TuitionFeePlanConfiguration : IEntityTypeConfiguration<TuitionFeePlan>
{
    public void Configure(EntityTypeBuilder<TuitionFeePlan> builder)
    {
        builder.ToTable("TuitionFeePlans");
        builder.HasKey(p => p.Id);
        builder.HasAlternateKey(p => new { p.OrganizationId, p.Id });

        builder.Property(p => p.OrganizationId).IsRequired();
        builder.Property(p => p.PlanName).IsRequired().HasMaxLength(150);
        builder.Property(p => p.BillingCycle).HasConversion<int>().IsRequired();
        builder.Property(p => p.Status).IsRequired().HasDefaultValue(true);
        builder.Property(p => p.RowVersion).IsRowVersion();

        builder.HasIndex(p => new { p.OrganizationId, p.Status })
            .HasDatabaseName("IX_TuitionFeePlans_OrgId_Status");

        builder.HasOne(p => p.Course)
            .WithMany()
            .HasForeignKey(p => new { p.OrganizationId, p.CourseId })
            .HasPrincipalKey(c => new { c.OrganizationId, c.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Batch)
            .WithMany()
            .HasForeignKey(p => new { p.OrganizationId, p.BatchId })
            .HasPrincipalKey(b => new { b.OrganizationId, b.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.FeeType)
            .WithMany()
            .HasForeignKey(p => new { p.OrganizationId, p.FeeTypeId })
            .HasPrincipalKey(f => new { f.OrganizationId, f.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TuitionInvoiceConfiguration : IEntityTypeConfiguration<TuitionInvoice>
{
    public void Configure(EntityTypeBuilder<TuitionInvoice> builder)
    {
        builder.ToTable("TuitionInvoices");
        builder.HasKey(i => i.Id);
        builder.HasAlternateKey(i => new { i.OrganizationId, i.Id });

        builder.Property(i => i.OrganizationId).IsRequired();
        builder.Property(i => i.InvoiceNumber).IsRequired().HasMaxLength(40);
        builder.Property(i => i.BillingMonth).HasMaxLength(7);
        builder.Property(i => i.InvoiceStatus).HasConversion<int>().IsRequired();
        builder.Property(i => i.Notes).HasMaxLength(1000);
        builder.Property(i => i.RowVersion).IsRowVersion();

        builder.HasIndex(i => new { i.OrganizationId, i.InvoiceNumber })
            .IsUnique()
            .HasDatabaseName("IX_TuitionInvoices_OrgId_InvoiceNumber");

        builder.HasIndex(i => new { i.OrganizationId, i.StudentId, i.InvoiceStatus })
            .HasDatabaseName("IX_TuitionInvoices_OrgId_Student_Status");

        builder.HasOne(i => i.Student)
            .WithMany()
            .HasForeignKey(i => new { i.OrganizationId, i.StudentId })
            .HasPrincipalKey(s => new { s.OrganizationId, s.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TuitionInvoiceItemConfiguration : IEntityTypeConfiguration<TuitionInvoiceItem>
{
    public void Configure(EntityTypeBuilder<TuitionInvoiceItem> builder)
    {
        builder.ToTable("TuitionInvoiceItems");
        builder.HasKey(ii => ii.Id);
        builder.Property(ii => ii.Id).ValueGeneratedNever();

        builder.Property(ii => ii.OrganizationId).IsRequired();
        builder.Property(ii => ii.Description).IsRequired().HasMaxLength(250);

        builder.HasIndex(ii => new { ii.OrganizationId, ii.InvoiceId })
            .HasDatabaseName("IX_TuitionInvoiceItems_OrgId_InvoiceId");

        builder.HasOne(ii => ii.Invoice)
            .WithMany(i => i.Items)
            .HasForeignKey(ii => new { ii.OrganizationId, ii.InvoiceId })
            .HasPrincipalKey(i => new { i.OrganizationId, i.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class TuitionPaymentConfiguration : IEntityTypeConfiguration<TuitionPayment>
{
    public void Configure(EntityTypeBuilder<TuitionPayment> builder)
    {
        builder.ToTable("TuitionPayments");
        builder.HasKey(p => p.Id);
        builder.HasAlternateKey(p => new { p.OrganizationId, p.Id });

        builder.Property(p => p.OrganizationId).IsRequired();
        builder.Property(p => p.PaymentNumber).IsRequired().HasMaxLength(40);
        builder.Property(p => p.ReferenceNumber).HasMaxLength(120);
        builder.Property(p => p.Notes).HasMaxLength(1000);
        builder.Property(p => p.PaymentStatus).HasConversion<int>().IsRequired();
        builder.Property(p => p.RecordedByUserId).IsRequired().HasMaxLength(128);
        builder.Property(p => p.RowVersion).IsRowVersion();

        builder.HasIndex(p => new { p.OrganizationId, p.PaymentNumber })
            .IsUnique()
            .HasDatabaseName("IX_TuitionPayments_OrgId_PaymentNumber");

        builder.HasIndex(p => new { p.OrganizationId, p.StudentId, p.PaymentStatus })
            .HasDatabaseName("IX_TuitionPayments_OrgId_Student_Status");

        builder.HasOne(p => p.Student)
            .WithMany()
            .HasForeignKey(p => new { p.OrganizationId, p.StudentId })
            .HasPrincipalKey(s => new { s.OrganizationId, s.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.PaymentMethod)
            .WithMany()
            .HasForeignKey(p => new { p.OrganizationId, p.PaymentMethodId })
            .HasPrincipalKey(m => new { m.OrganizationId, m.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TuitionPaymentAllocationConfiguration : IEntityTypeConfiguration<TuitionPaymentAllocation>
{
    public void Configure(EntityTypeBuilder<TuitionPaymentAllocation> builder)
    {
        builder.ToTable("TuitionPaymentAllocations");
        builder.HasKey(pa => pa.Id);
        builder.Property(pa => pa.Id).ValueGeneratedNever();

        builder.Property(pa => pa.OrganizationId).IsRequired();

        builder.HasIndex(pa => new { pa.OrganizationId, pa.PaymentId })
            .HasDatabaseName("IX_TuitionPaymentAllocations_OrgId_PaymentId");
        builder.HasIndex(pa => new { pa.OrganizationId, pa.InvoiceId })
            .HasDatabaseName("IX_TuitionPaymentAllocations_OrgId_InvoiceId");

        builder.HasOne(pa => pa.Payment)
            .WithMany(p => p.Allocations)
            .HasForeignKey(pa => new { pa.OrganizationId, pa.PaymentId })
            .HasPrincipalKey(p => new { p.OrganizationId, p.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(pa => pa.Invoice)
            .WithMany(i => i.Allocations)
            .HasForeignKey(pa => new { pa.OrganizationId, pa.InvoiceId })
            .HasPrincipalKey(i => new { i.OrganizationId, i.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
