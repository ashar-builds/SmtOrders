using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Features.Components;

/// <summary>A component that is mounted on a board.</summary>
/// <param name="Id">The identifier of the component.</param>
/// <param name="BoardId">The identifier of the board the component belongs to.</param>
/// <param name="Description">The description of the component.</param>
/// <param name="Quantity">How many of this component are placed on the board.</param>
public sealed record ComponentResponse(Guid Id, Guid BoardId, string Description, int Quantity);

internal static class ComponentMapping
{
    public static ComponentResponse ToResponse(this Component component) =>
        new(component.Id, component.BoardId, component.Description, component.Quantity);
}
