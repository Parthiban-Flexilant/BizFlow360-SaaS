using BizFlow360.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BizFlow360.Infrastructure.Persistence.Configurations;

/// <summary>EF Core fluent configuration for the TenantUser join entity.</summary>
public sealed class TenantUserConfiguration : IEntityTypeConfiguration<TenantUser>
{
    public void Configure(EntityTypeBuilder<TenantUser> builder)
    {
        builder.ToTable("TenantUsers");

        builder.HasKey(tu => tu.Id);

        builder.Property(tu => tu.UserId)
            .IsRequired()
            .HasMaxLength(450); // Matches ASP.NET Core Identity AspNetUsers.Id

        builder.Property(tu => tu.Role)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(tu => tu.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        // UTC Audit fields
        builder.Property(tu => tu.CreatedAtUtc)
            .IsRequired();

        builder.Property(tu => tu.UpdatedAtUtc)
            .IsRequired(false);

        builder.Property(tu => tu.CreatedBy)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(tu => tu.UpdatedBy)
            .IsRequired(false)
            .HasMaxLength(100);

        builder.HasIndex(tu => new { tu.TenantId, tu.UserId })
            .IsUnique()
            .HasDatabaseName("IX_TenantUsers_TenantId_UserId");

        // Ignore domain events
        builder.Ignore(tu => tu.DomainEvents);
    }
}
