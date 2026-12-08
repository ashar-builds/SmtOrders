using System.ComponentModel.DataAnnotations;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Validation;

namespace SmtOrders.Contracts.Orders;

/// <summary>Payload for updating an order. Boards are added and removed; those not mentioned stay as they are.</summary>
public sealed record UpdateOrderRequest : IValidatableObject
{
    /// <summary>The new description of the order.</summary>
    [Required, MaxLength(DomainRules.DescriptionMaxLength)]
    public required string Description { get; init; }

    /// <summary>The new date and time at which the order was placed.</summary>
    public required DateTimeOffset OrderDate { get; init; }

    /// <summary>The identifiers of existing boards to add to the order.</summary>
    [DistinctIds]
    public IReadOnlyList<Guid> AddBoardIds { get; init; } = [];

    /// <summary>The identifiers of boards to remove from the order. An order keeps at least one board.</summary>
    [DistinctIds]
    public IReadOnlyList<Guid> RemoveBoardIds { get; init; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AddBoardIds.Intersect(RemoveBoardIds).Any())
        {
            yield return new ValidationResult("A board cannot be both added and removed.", [nameof(AddBoardIds)]);
        }
    }
}
