using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Features.Components;

/// <summary>A component that can be used on any number of boards.</summary>
/// <param name="Id">The identifier of the component.</param>
/// <param name="Description">The description of the component.</param>
/// <param name="Quantity">The quantity recorded for the component.</param>
public sealed record ComponentResponse(Guid Id, string Description, int Quantity);

internal static class ComponentMapping
{
    public static ComponentResponse ToResponse(this Component component) =>
        new(component.Id, component.Description, component.Quantity);
}
