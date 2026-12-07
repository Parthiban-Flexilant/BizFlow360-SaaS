using BizFlow360.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BizFlow360.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for the Branch entity.
/// Scoped to OrganizationId with unique branch codes per organization.
/// </summary>
public sealed class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> builder)
    {
        builder.ToTable("Branches");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.OrganizationId)
            .IsRequired();

        builder.Property(b => b.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(b => b.BranchCode)
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(b => b.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(b => b.IsMainBranch)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(b => b.Address)
            .HasMaxLength(250);

        builder.Property(b => b.PhoneNumber)
            .HasMaxLength(30);

        builder.Property(b => b.Email)
            .HasMaxLength(256);

        // Multi-tenant indexes:
        // 1. Branch code must be unique within an organization (e.g. Org A and Org B can both have "HQ", but Org A cannot have two "HQ" branches)
        builder.HasIndex(b => new { b.OrganizationId, b.BranchCode })
            .IsUnique()
            .HasDatabaseName("IX_Branches_OrgId_BranchCode");

        // 2. Querying branches by status within an organization
        builder.HasIndex(b => new { b.OrganizationId, b.Status })
            .HasDatabaseName("IX_Branches_OrgId_Status");

        // 3. Finding the main branch of an organization
        builder.HasIndex(b => new { b.OrganizationId, b.IsMainBranch })
            .HasDatabaseName("IX_Branches_OrgId_IsMainBranch");

        // UTC Audit fields
        builder.Property(b => b.CreatedAtUtc)
            .IsRequired();

        builder.Property(b => b.UpdatedAtUtc)
            .IsRequired(false);

        builder.Property(b => b.CreatedBy)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(b => b.UpdatedBy)
            .IsRequired(false)
            .HasMaxLength(100);

        // Ignore transient domain events
        builder.Ignore(b => b.DomainEvents);
    }
}
