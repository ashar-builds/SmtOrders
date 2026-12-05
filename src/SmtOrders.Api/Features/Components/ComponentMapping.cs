using SmtOrders.Api.Domain;
using SmtOrders.Contracts.Components;

namespace SmtOrders.Api.Features.Components;

internal static class ComponentMapping
{
    public static ComponentResponse ToResponse(this Component component) =>
        new(component.Id, component.Description, component.Quantity);
}
