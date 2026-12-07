using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Domain.Entities.Garage;

public sealed class GarageJobCardItem : AuditableEntity, IOrganizationScoped
{
    private GarageJobCardItem() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public Guid JobCardId { get; private set; }
    public GarageJobCardItemType ItemType { get; private set; }
    public string Description { get; private set; } = default!;
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal LineTotal { get; private set; }

    public GarageJobCard JobCard { get; private set; } = default!;

    public static GarageJobCardItem Create(
        Guid organizationId,
        Guid jobCardId,
        GarageJobCardItemType itemType,
        string description,
        decimal quantity,
        decimal unitPrice)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        if (jobCardId == Guid.Empty)
            throw new BusinessRuleException("JobCardRequired", "JobCardId is required.");

        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        if (quantity <= 0m)
            throw new BusinessRuleException("InvalidQuantity", "Quantity must be greater than zero.");
        if (unitPrice < 0m)
            throw new BusinessRuleException("InvalidUnitPrice", "Unit price cannot be negative.");

        var roundedQty = decimal.Round(quantity, 2, MidpointRounding.AwayFromZero);
        var roundedPrice = decimal.Round(unitPrice, 2, MidpointRounding.AwayFromZero);
        var lineTotal = decimal.Round(roundedQty * roundedPrice, 2, MidpointRounding.AwayFromZero);

        return new GarageJobCardItem
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            JobCardId = jobCardId,
            ItemType = itemType,
            Description = description.Trim(),
            Quantity = roundedQty,
            UnitPrice = roundedPrice,
            LineTotal = lineTotal
        };
    }
}
