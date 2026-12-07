using System.ComponentModel.DataAnnotations;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Validation;

namespace SmtOrders.Contracts.Components;

/// <summary>Payload for updating a component. Which boards use it is decided by the boards, not here.</summary>
public sealed record UpdateComponentRequest
{
    /// <summary>The new description of the component.</summary>
    [Required, MaxLength(DomainRules.DescriptionMaxLength)]
    public required string Description { get; init; }

    /// <summary>The new quantity recorded for the component.</summary>
    [Quantity]
    public required int Quantity { get; init; }
}
