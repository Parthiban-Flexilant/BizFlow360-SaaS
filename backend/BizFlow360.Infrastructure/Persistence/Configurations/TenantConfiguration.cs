using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BizFlow360.Infrastructure.Persistence.Configurations;

/// <summary>EF Core fluent configuration for the Tenant aggregate.</summary>
public sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("Tenants");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(t => t.Subdomain)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(t => t.Subdomain)
            .IsUnique()
            .HasDatabaseName("IX_Tenants_Subdomain");

        builder.Property(t => t.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(t => t.Plan)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(t => t.SubscriptionExpiresAt)
            .IsRequired(false);

        // UTC Audit fields
        builder.Property(t => t.CreatedAtUtc)
            .IsRequired();

        builder.Property(t => t.UpdatedAtUtc)
            .IsRequired(false);

        builder.Property(t => t.CreatedBy)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(t => t.UpdatedBy)
            .IsRequired(false)
            .HasMaxLength(100);

        // Ignore domain events (transient in-memory collection)
        builder.Ignore(t => t.DomainEvents);

        builder.HasMany(t => t.TenantUsers)
            .WithOne(tu => tu.Tenant)
            .HasForeignKey(tu => tu.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
