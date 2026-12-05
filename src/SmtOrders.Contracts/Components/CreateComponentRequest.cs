using System.ComponentModel.DataAnnotations;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Validation;

namespace SmtOrders.Contracts.Components;

/// <summary>Payload for creating a component. A component is created on its own and selected by boards afterwards.</summary>
public sealed record CreateComponentRequest
{
    /// <summary>The description of the component.</summary>
    [Required, MaxLength(DomainRules.DescriptionMaxLength)]
    public required string Description { get; init; }

    /// <summary>The quantity recorded for the component.</summary>
    [Quantity]
    public required int Quantity { get; init; }
}
