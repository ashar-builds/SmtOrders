using System.ComponentModel.DataAnnotations;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Validation;

namespace SmtOrders.Contracts.Boards;

/// <summary>Payload for creating a board from existing components.</summary>
public sealed record CreateBoardRequest
{
    /// <summary>The description of the board.</summary>
    [Required, MaxLength(DomainRules.DescriptionMaxLength)]
    public required string Description { get; init; }

    /// <summary>The length of the board in millimetres.</summary>
    [Dimension]
    public required decimal Length { get; init; }

    /// <summary>The width of the board in millimetres.</summary>
    [Dimension]
    public required decimal Width { get; init; }

    /// <summary>The identifiers of the existing components the board uses. At least one, without duplicates.</summary>
    [DistinctNonEmpty, MaxLength(DomainRules.MaximumSelectionChange)]
    public required IReadOnlyList<Guid> ComponentIds { get; init; }
}
