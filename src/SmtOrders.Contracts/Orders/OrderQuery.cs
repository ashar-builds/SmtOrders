using System.ComponentModel.DataAnnotations;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Validation;

namespace SmtOrders.Contracts.Orders;

public enum OrderSortField
{
    OrderDate,
    Description,
    BoardCount,
}

/// <summary>Options for listing orders. Without any, the newest orders come first.</summary>
public sealed record OrderQuery : PageQuery
{
    /// <summary>What to sort by.</summary>
    [EnumDataType(typeof(OrderSortField))]
    public OrderSortField SortBy { get; init; } = OrderSortField.OrderDate;

    /// <summary>When given, only orders that include this board are returned.</summary>
    [NotEmptyGuid]
    public Guid? BoardId { get; init; }
}
