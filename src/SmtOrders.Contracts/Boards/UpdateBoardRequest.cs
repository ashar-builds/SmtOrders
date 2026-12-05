using System.ComponentModel.DataAnnotations;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Validation;

namespace SmtOrders.Contracts.Boards;

/// <summary>Payload for updating a board. The component selection is replaced as a whole.</summary>
public sealed record UpdateBoardRequest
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

    /// <summary>The identifiers of the components the board uses from now on. Components left out are released.</summary>
    [DistinctNonEmpty]
    public required IReadOnlyList<Guid> ComponentIds { get; init; }
}
