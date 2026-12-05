using Microsoft.AspNetCore.Components;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Components;

public partial class ComponentsPage
{
    private bool formOpen;
    private bool deleteOpen;
    private ComponentResponse? editing;
    private ComponentResponse? deleting;

    [Inject]
    private GetComponentsHandler GetComponents { get; set; } = default!;

    [Inject]
    private DeleteComponentHandler DeleteComponent { get; set; } = default!;

    private string DeleteTitle => $"Delete {deleting?.Description}?";

    protected override Task<Result<IReadOnlyList<ComponentResponse>>> LoadAsync(CancellationToken cancellationToken) =>
        GetComponents.HandleAsync(cancellationToken);

    private void OpenCreate()
    {
        editing = null;
        formOpen = true;
    }

    private void OpenEdit(ComponentResponse component)
    {
        editing = component;
        formOpen = true;
    }

    private void OpenDelete(ComponentResponse component)
    {
        deleting = component;
        deleteOpen = true;
    }

    private Task<Result<Unit>> DeleteAsync(CancellationToken cancellationToken) =>
        DeleteComponent.HandleAsync(deleting!.Id, cancellationToken);
}
