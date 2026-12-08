using System.ComponentModel.DataAnnotations;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Validation;

namespace SmtOrders.Contracts.Boards;

/// <summary>Payload for updating a board. Components are added and removed; those not mentioned stay as they are.</summary>
public sealed record UpdateBoardRequest : IValidatableObject
{
    /// <summary>The new description of the board.</summary>
    [Required, MaxLength(DomainRules.DescriptionMaxLength)]
    public required string Description { get; init; }

    /// <summary>The new length of the board in millimetres.</summary>
    [Dimension]
    public required decimal Length { get; init; }

    /// <summary>The new width of the board in millimetres.</summary>
    [Dimension]
    public required decimal Width { get; init; }

    /// <summary>The identifiers of existing components to add to the board.</summary>
    [DistinctIds]
    public IReadOnlyList<Guid> AddComponentIds { get; init; } = [];

    /// <summary>The identifiers of components to remove from the board. A board keeps at least one component.</summary>
    [DistinctIds]
    public IReadOnlyList<Guid> RemoveComponentIds { get; init; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AddComponentIds.Intersect(RemoveComponentIds).Any())
        {
            yield return new ValidationResult("A component cannot be both added and removed.", [nameof(AddComponentIds)]);
        }
    }
}
