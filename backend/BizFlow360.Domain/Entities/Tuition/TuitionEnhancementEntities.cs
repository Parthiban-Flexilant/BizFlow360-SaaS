using BizFlow360.Domain.Common;

namespace BizFlow360.Domain.Entities.Tuition;

public sealed class TuitionInstituteProfile : AuditableEntity, IOrganizationScoped
{
    private TuitionInstituteProfile() { }
    public Guid OrganizationId { get; private set; }
    public string InstituteName { get; private set; } = default!;
    public string? LogoUrl { get; private set; }
    public string? Address { get; private set; }
    public string? PhoneNumber { get; private set; }
    public string? Email { get; private set; }
    public string? Website { get; private set; }
    public string? ReceiptHeader { get; private set; }
    public string? ReceiptFooter { get; private set; }
    public string? AuthorizedSignatureText { get; private set; }

    public static TuitionInstituteProfile Create(
        Guid orgId,
        string instituteName,
        string? logoUrl,
        string? address,
        string? phoneNumber,
        string? email,
        string? website,
        string? receiptHeader,
        string? receiptFooter,
        string? authorizedSignatureText)
    {
        if (orgId == Guid.Empty) throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        ArgumentException.ThrowIfNullOrWhiteSpace(instituteName);
        return new TuitionInstituteProfile
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            InstituteName = instituteName.Trim(),
            LogoUrl = logoUrl?.Trim(),
            Address = address?.Trim(),
            PhoneNumber = phoneNumber?.Trim(),
            Email = email?.Trim().ToLowerInvariant(),
            Website = website?.Trim(),
            ReceiptHeader = receiptHeader?.Trim(),
            ReceiptFooter = receiptFooter?.Trim(),
            AuthorizedSignatureText = authorizedSignatureText?.Trim()
        };
    }

    public void Update(
        string instituteName,
        string? logoUrl,
        string? address,
        string? phoneNumber,
        string? email,
        string? website,
        string? receiptHeader,
        string? receiptFooter,
        string? authorizedSignatureText)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(instituteName);
        InstituteName = instituteName.Trim();
        LogoUrl = logoUrl?.Trim();
        Address = address?.Trim();
        PhoneNumber = phoneNumber?.Trim();
        Email = email?.Trim().ToLowerInvariant();
        Website = website?.Trim();
        ReceiptHeader = receiptHeader?.Trim();
        ReceiptFooter = receiptFooter?.Trim();
        AuthorizedSignatureText = authorizedSignatureText?.Trim();
        SetUpdatedAt();
    }
}

public sealed class TuitionNotice : AuditableEntity, IOrganizationScoped
{
    private TuitionNotice() { }
    public Guid OrganizationId { get; private set; }
    public string Title { get; private set; } = default!;
    public string Message { get; private set; } = default!;
    public string NoticeType { get; private set; } = "General";
    public Guid? TargetBatchId { get; private set; }
    public Guid? TargetClassId { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly? ExpiryDate { get; private set; }
    public string? CreatedByUserId { get; private set; }
    public bool Status { get; private set; } = true;

    public static TuitionNotice Create(
        Guid orgId,
        string title,
        string message,
        string noticeType,
        Guid? targetBatchId,
        Guid? targetClassId,
        DateOnly startDate,
        DateOnly? expiryDate,
        string? createdByUserId)
    {
        if (orgId == Guid.Empty) throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        if (expiryDate.HasValue && expiryDate.Value < startDate)
            throw new BusinessRuleException("InvalidNoticeDates", "Expiry date cannot precede start date.");

        return new TuitionNotice
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            Title = title.Trim(),
            Message = message.Trim(),
            NoticeType = string.IsNullOrWhiteSpace(noticeType) ? "General" : noticeType.Trim(),
            TargetBatchId = targetBatchId,
            TargetClassId = targetClassId,
            StartDate = startDate,
            ExpiryDate = expiryDate,
            CreatedByUserId = createdByUserId?.Trim(),
            Status = true
        };
    }

    public void Update(string title, string message, string noticeType, Guid? targetBatchId, Guid? targetClassId, DateOnly startDate, DateOnly? expiryDate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        if (expiryDate.HasValue && expiryDate.Value < startDate)
            throw new BusinessRuleException("InvalidNoticeDates", "Expiry date cannot precede start date.");

        Title = title.Trim();
        Message = message.Trim();
        NoticeType = string.IsNullOrWhiteSpace(noticeType) ? "General" : noticeType.Trim();
        TargetBatchId = targetBatchId;
        TargetClassId = targetClassId;
        StartDate = startDate;
        ExpiryDate = expiryDate;
        SetUpdatedAt();
    }

    public void Deactivate() { Status = false; SetUpdatedAt(); }
    public void Restore() { Status = true; SetUpdatedAt(); }
}

public sealed class TuitionCommunicationLog : AuditableEntity, IOrganizationScoped
{
    private TuitionCommunicationLog() { }
    public Guid OrganizationId { get; private set; }
    public Guid? StudentId { get; private set; }
    public Guid? BatchId { get; private set; }
    public string RecipientName { get; private set; } = default!;
    public string RecipientPhone { get; private set; } = default!;
    public string Channel { get; private set; } = "WhatsAppManual";
    public string Category { get; private set; } = default!;
    public string MessagePreview { get; private set; } = default!;
    public string? ReferenceId { get; private set; }
    public DateTime SentAtUtc { get; private set; }

    public static TuitionCommunicationLog Create(
        Guid orgId,
        Guid? studentId,
        Guid? batchId,
        string recipientName,
        string recipientPhone,
        string channel,
        string category,
        string messagePreview,
        string? referenceId)
    {
        if (orgId == Guid.Empty) throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        ArgumentException.ThrowIfNullOrWhiteSpace(recipientName);
        ArgumentException.ThrowIfNullOrWhiteSpace(recipientPhone);
        ArgumentException.ThrowIfNullOrWhiteSpace(messagePreview);

        return new TuitionCommunicationLog
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            StudentId = studentId,
            BatchId = batchId,
            RecipientName = recipientName.Trim(),
            RecipientPhone = recipientPhone.Trim(),
            Channel = string.IsNullOrWhiteSpace(channel) ? "WhatsAppManual" : channel.Trim(),
            Category = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim(),
            MessagePreview = messagePreview.Trim(),
            ReferenceId = referenceId?.Trim(),
            SentAtUtc = DateTime.UtcNow
        };
    }
}

public sealed class TuitionBatchTransfer : AuditableEntity, IOrganizationScoped
{
    private TuitionBatchTransfer() { }
    public Guid OrganizationId { get; private set; }
    public Guid EnrollmentId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid FromBatchId { get; private set; }
    public Guid ToBatchId { get; private set; }
    public DateOnly EffectiveDate { get; private set; }
    public string Reason { get; private set; } = default!;
    public string? TransferredByUserId { get; private set; }
    public DateTime TransferredAtUtc { get; private set; }

    public static TuitionBatchTransfer Create(
        Guid orgId,
        Guid enrollmentId,
        Guid studentId,
        Guid fromBatchId,
        Guid toBatchId,
        DateOnly effectiveDate,
        string reason,
        string? transferredByUserId)
    {
        if (orgId == Guid.Empty) throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        if (fromBatchId == toBatchId) throw new BusinessRuleException("SameBatchTransfer", "Target batch must be different from current batch.");
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        return new TuitionBatchTransfer
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            EnrollmentId = enrollmentId,
            StudentId = studentId,
            FromBatchId = fromBatchId,
            ToBatchId = toBatchId,
            EffectiveDate = effectiveDate,
            Reason = reason.Trim(),
            TransferredByUserId = transferredByUserId?.Trim(),
            TransferredAtUtc = DateTime.UtcNow
        };
    }
}

public sealed class TuitionScholarship : AuditableEntity, IOrganizationScoped
{
    private TuitionScholarship() { }
    public Guid OrganizationId { get; private set; }
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string DiscountType { get; private set; } = "Percentage"; // Percentage | Fixed
    public decimal DiscountValue { get; private set; }
    public string? Criteria { get; private set; }
    public bool Status { get; private set; } = true;

    public static TuitionScholarship Create(Guid orgId, string code, string name, string discountType, decimal discountValue, string? criteria)
    {
        if (orgId == Guid.Empty) throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (discountValue <= 0) throw new BusinessRuleException("InvalidDiscountValue", "Discount value must be greater than zero.");
        if (discountType == "Percentage" && discountValue > 100)
            throw new BusinessRuleException("InvalidPercentage", "Percentage discount cannot exceed 100.");

        return new TuitionScholarship
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            Code = code.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            DiscountType = discountType == "Fixed" ? "Fixed" : "Percentage",
            DiscountValue = decimal.Round(discountValue, 2),
            Criteria = criteria?.Trim(),
            Status = true
        };
    }

    public void SetStatus(bool active)
    {
        Status = active;
        SetUpdatedAt();
    }
}
