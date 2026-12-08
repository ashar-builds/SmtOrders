using System.ComponentModel.DataAnnotations;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Validation;

namespace SmtOrders.Contracts.Components;

public enum ComponentSortField
{
    Description,
    Quantity,
}

/// <summary>Options for listing components.</summary>
public sealed record ComponentQuery : PageQuery
{
    /// <summary>What to sort by.</summary>
    [EnumDataType(typeof(ComponentSortField))]
    public ComponentSortField SortBy { get; init; } = ComponentSortField.Description;

    /// <summary>When given, only the components of this board are returned.</summary>
    [NotEmptyGuid]
    public Guid? BoardId { get; init; }
}
