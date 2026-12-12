using BizFlow360.Domain.Entities.Tuition;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BizFlow360.Infrastructure.Persistence.Configurations;

public sealed class TuitionInstituteProfileConfiguration : IEntityTypeConfiguration<TuitionInstituteProfile>
{
    public void Configure(EntityTypeBuilder<TuitionInstituteProfile> builder)
    {
        builder.ToTable("TuitionInstituteProfiles");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.InstituteName).IsRequired().HasMaxLength(160);
        builder.Property(x => x.LogoUrl).HasMaxLength(500);
        builder.Property(x => x.Address).HasMaxLength(400);
        builder.Property(x => x.PhoneNumber).HasMaxLength(30);
        builder.Property(x => x.Email).HasMaxLength(200);
        builder.Property(x => x.Website).HasMaxLength(200);
        builder.Property(x => x.ReceiptHeader).HasMaxLength(300);
        builder.Property(x => x.ReceiptFooter).HasMaxLength(300);
        builder.Property(x => x.AuthorizedSignatureText).HasMaxLength(120);
        builder.HasIndex(x => x.OrganizationId).IsUnique();
    }
}

public sealed class TuitionNoticeConfiguration : IEntityTypeConfiguration<TuitionNotice>
{
    public void Configure(EntityTypeBuilder<TuitionNotice> builder)
    {
        builder.ToTable("TuitionNotices");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(180);
        builder.Property(x => x.Message).IsRequired().HasMaxLength(2000);
        builder.Property(x => x.NoticeType).IsRequired().HasMaxLength(40);
        builder.Property(x => x.CreatedByUserId).HasMaxLength(100);
        builder.Property(x => x.Status).HasDefaultValue(true);
        builder.HasIndex(x => new { x.OrganizationId, x.Status, x.StartDate });
    }
}

public sealed class TuitionCommunicationLogConfiguration : IEntityTypeConfiguration<TuitionCommunicationLog>
{
    public void Configure(EntityTypeBuilder<TuitionCommunicationLog> builder)
    {
        builder.ToTable("TuitionCommunicationLogs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RecipientName).IsRequired().HasMaxLength(150);
        builder.Property(x => x.RecipientPhone).IsRequired().HasMaxLength(30);
        builder.Property(x => x.Channel).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Category).IsRequired().HasMaxLength(40);
        builder.Property(x => x.MessagePreview).IsRequired().HasMaxLength(1000);
        builder.Property(x => x.ReferenceId).HasMaxLength(80);
        builder.HasIndex(x => new { x.OrganizationId, x.Category, x.SentAtUtc });
    }
}

public sealed class TuitionBatchTransferConfiguration : IEntityTypeConfiguration<TuitionBatchTransfer>
{
    public void Configure(EntityTypeBuilder<TuitionBatchTransfer> builder)
    {
        builder.ToTable("TuitionBatchTransfers");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Reason).IsRequired().HasMaxLength(400);
        builder.Property(x => x.TransferredByUserId).HasMaxLength(100);
        builder.HasIndex(x => new { x.OrganizationId, x.StudentId, x.EffectiveDate });
    }
}

public sealed class TuitionScholarshipConfiguration : IEntityTypeConfiguration<TuitionScholarship>
{
    public void Configure(EntityTypeBuilder<TuitionScholarship> builder)
    {
        builder.ToTable("TuitionScholarships");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
        builder.Property(x => x.DiscountType).IsRequired().HasMaxLength(20);
        builder.Property(x => x.DiscountValue).HasPrecision(18, 2);
        builder.Property(x => x.Criteria).HasMaxLength(400);
        builder.HasIndex(x => new { x.OrganizationId, x.Code }).IsUnique();
    }
}
