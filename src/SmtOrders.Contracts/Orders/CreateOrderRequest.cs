using System.ComponentModel.DataAnnotations;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Validation;

namespace SmtOrders.Contracts.Orders;

/// <summary>Payload for creating an order from existing boards.</summary>
public sealed record CreateOrderRequest
{
    /// <summary>The description of the order.</summary>
    [Required, MaxLength(DomainRules.DescriptionMaxLength)]
    public required string Description { get; init; }

    /// <summary>The date and time at which the order was placed.</summary>
    public required DateTimeOffset OrderDate { get; init; }

    /// <summary>The identifiers of the existing boards the order includes. At least one, without duplicates.</summary>
    [DistinctNonEmpty, MaxLength(DomainRules.MaximumSelectionChange)]
    public required IReadOnlyList<Guid> BoardIds { get; init; }
}
