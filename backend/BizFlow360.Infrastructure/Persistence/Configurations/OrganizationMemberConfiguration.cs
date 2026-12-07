using BizFlow360.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BizFlow360.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for the OrganizationMember entity.
/// Enforces multi-tenancy rules and prevents duplicate memberships.
/// </summary>
public sealed class OrganizationMemberConfiguration : IEntityTypeConfiguration<OrganizationMember>
{
    public void Configure(EntityTypeBuilder<OrganizationMember> builder)
    {
        builder.ToTable("OrganizationMembers");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.OrganizationId)
            .IsRequired();

        builder.Property(m => m.UserId)
            .IsRequired()
            .HasMaxLength(450); // Matches ASP.NET Core Identity AspNetUsers.Id

        builder.Property(m => m.Role)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(m => m.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(m => m.JoinedAtUtc)
            .IsRequired();

        // Multi-tenant indexes:
        // 1. A user can only have one membership per organization
        builder.HasIndex(m => new { m.OrganizationId, m.UserId })
            .IsUnique()
            .HasDatabaseName("IX_OrganizationMembers_OrgId_UserId");

        // 2. Fast querying of members by role within an organization
        builder.HasIndex(m => new { m.OrganizationId, m.Role })
            .HasDatabaseName("IX_OrganizationMembers_OrgId_Role");

        // 3. Fast querying of active members within an organization
        builder.HasIndex(m => new { m.OrganizationId, m.IsActive })
            .HasDatabaseName("IX_OrganizationMembers_OrgId_IsActive");

        // UTC Audit fields
        builder.Property(m => m.CreatedAtUtc)
            .IsRequired();

        builder.Property(m => m.UpdatedAtUtc)
            .IsRequired(false);

        builder.Property(m => m.CreatedBy)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(m => m.UpdatedBy)
            .IsRequired(false)
            .HasMaxLength(100);

        // Ignore transient domain events
        builder.Ignore(m => m.DomainEvents);
    }
}
