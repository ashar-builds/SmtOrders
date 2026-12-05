using SmtOrders.Contracts.Components;

namespace SmtOrders.Client.Features.Components;

public sealed class ComponentFormModel
{
    public string? Description { get; set; }

    public int Quantity { get; set; } = 1;

    public static ComponentFormModel From(ComponentResponse? component) =>
        component is null
            ? new ComponentFormModel()
            : new ComponentFormModel { Description = component.Description, Quantity = component.Quantity };

    public CreateComponentRequest ToCreateRequest() =>
        new() { Description = Description ?? string.Empty, Quantity = Quantity };

    public UpdateComponentRequest ToUpdateRequest() =>
        new() { Description = Description ?? string.Empty, Quantity = Quantity };
}
