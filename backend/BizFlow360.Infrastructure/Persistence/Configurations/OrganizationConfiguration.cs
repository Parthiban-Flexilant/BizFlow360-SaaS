using BizFlow360.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BizFlow360.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for the Organization aggregate root.
/// Enforces table mapping, unique constraints, and cascade relationships.
/// </summary>
public sealed class OrganizationConfiguration : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        builder.ToTable("Organizations");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(o => o.Slug)
            .IsRequired()
            .HasMaxLength(50);

        // Subdomain / URL slug must be globally unique
        builder.HasIndex(o => o.Slug)
            .IsUnique()
            .HasDatabaseName("IX_Organizations_Slug");

        builder.Property(o => o.BusinessType)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(o => o.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.HasIndex(o => o.Status)
            .HasDatabaseName("IX_Organizations_Status");

        builder.HasIndex(o => o.BusinessType)
            .HasDatabaseName("IX_Organizations_BusinessType");

        builder.Property(o => o.TaxNumber)
            .HasMaxLength(50);

        builder.Property(o => o.RegistrationNumber)
            .HasMaxLength(50);

        builder.Property(o => o.Email)
            .HasMaxLength(256);

        builder.Property(o => o.PhoneNumber)
            .HasMaxLength(30);

        builder.Property(o => o.Currency)
            .IsRequired()
            .HasMaxLength(3)
            .HasDefaultValue("USD");

        builder.Property(o => o.TimeZone)
            .IsRequired()
            .HasMaxLength(50)
            .HasDefaultValue("UTC");

        // UTC Audit fields
        builder.Property(o => o.CreatedAtUtc)
            .IsRequired();

        builder.Property(o => o.UpdatedAtUtc)
            .IsRequired(false);

        builder.Property(o => o.CreatedBy)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(o => o.UpdatedBy)
            .IsRequired(false)
            .HasMaxLength(100);

        // Ignore transient domain events
        builder.Ignore(o => o.DomainEvents);

        // One-to-many relationship: Organization -> OrganizationMembers
        builder.HasMany(o => o.Members)
            .WithOne(m => m.Organization)
            .HasForeignKey(m => m.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);

        // One-to-many relationship: Organization -> Branches
        builder.HasMany(o => o.Branches)
            .WithOne(b => b.Organization)
            .HasForeignKey(b => b.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
