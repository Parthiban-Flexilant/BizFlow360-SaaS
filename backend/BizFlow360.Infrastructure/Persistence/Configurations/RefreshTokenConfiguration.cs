using BizFlow360.Domain.Entities;
using BizFlow360.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BizFlow360.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for the RefreshToken entity.
/// Configures table mapping, column constraints, foreign key to AspNetUsers, and security indexes.
/// </summary>
public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.UserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(r => r.TokenHash)
            .IsRequired()
            .HasMaxLength(128);

        builder.Property(r => r.ExpiresAtUtc)
            .IsRequired();

        builder.Property(r => r.RevokedAtUtc)
            .IsRequired(false)
            .IsConcurrencyToken();

        builder.Property(r => r.ReplacedByTokenHash)
            .HasMaxLength(128)
            .IsRequired(false);

        builder.Property(r => r.CreatedByIp)
            .HasMaxLength(45)
            .IsRequired(false);

        builder.Property(r => r.RevokedByIp)
            .HasMaxLength(45)
            .IsRequired(false);

        builder.Property(r => r.TokenFamily)
            .IsRequired();

        builder.Property(r => r.ReasonRevoked)
            .HasMaxLength(250)
            .IsRequired(false);

        // Foreign Key to AspNetUsers (ApplicationUser)
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();

        // Security Indexes:
        // 1. Fast unique token lookup by cryptographically secure hash
        builder.HasIndex(r => r.TokenHash)
            .IsUnique()
            .HasDatabaseName("IX_RefreshTokens_TokenHash");

        // 2. Querying active/historical tokens by user
        builder.HasIndex(r => r.UserId)
            .HasDatabaseName("IX_RefreshTokens_UserId");

        // 3. Fast lookup and family-wide revocation for reuse detection
        builder.HasIndex(r => r.TokenFamily)
            .HasDatabaseName("IX_RefreshTokens_TokenFamily");

        // 4. Index on expiration date for background cleanup queries
        builder.HasIndex(r => r.ExpiresAtUtc)
            .HasDatabaseName("IX_RefreshTokens_ExpiresAtUtc");

        // Audit fields
        builder.Property(r => r.CreatedAtUtc)
            .IsRequired();

        builder.Property(r => r.UpdatedAtUtc)
            .IsRequired(false);

        builder.Property(r => r.CreatedBy)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(r => r.UpdatedBy)
            .IsRequired(false)
            .HasMaxLength(100);

        // Ignore transient domain events
        builder.Ignore(r => r.DomainEvents);
    }
}
