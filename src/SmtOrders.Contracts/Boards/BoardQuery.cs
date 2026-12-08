using System.ComponentModel.DataAnnotations;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Validation;

namespace SmtOrders.Contracts.Boards;

public enum BoardSortField
{
    Description,
    Length,
    Width,
    ComponentCount,
}

/// <summary>Options for listing boards.</summary>
public sealed record BoardQuery : PageQuery
{
    /// <summary>What to sort by.</summary>
    [EnumDataType(typeof(BoardSortField))]
    public BoardSortField SortBy { get; init; } = BoardSortField.Description;

    /// <summary>When given, only the boards of this order are returned.</summary>
    [NotEmptyGuid]
    public Guid? OrderId { get; init; }

    /// <summary>When given, only boards that use this component are returned.</summary>
    [NotEmptyGuid]
    public Guid? ComponentId { get; init; }
}
