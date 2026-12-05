using System.ComponentModel.DataAnnotations;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Validation;

namespace SmtOrders.Contracts.Orders;

/// <summary>Payload for updating an order. The board selection is replaced as a whole.</summary>
public sealed record UpdateOrderRequest
{
    /// <summary>The new description of the order.</summary>
    [Required, MaxLength(DomainRules.DescriptionMaxLength)]
    public required string Description { get; init; }

    /// <summary>The new date and time at which the order was placed.</summary>
    public required DateTimeOffset OrderDate { get; init; }

    /// <summary>The identifiers of the boards the order includes from now on. Boards left out are released.</summary>
    [DistinctNonEmpty]
    public required IReadOnlyList<Guid> BoardIds { get; init; }
}
