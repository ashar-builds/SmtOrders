using Microsoft.AspNetCore.Components;
using SmtOrders.Contracts.Orders;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Orders;

public partial class OrdersPage
{
    private bool formOpen;
    private bool deleteOpen;
    private OrderResponse? editing;
    private OrderResponse? deleting;
    private OrderResponse? selected;
    private IReadOnlyCollection<OrderResponse> selection = [];

    [Inject]
    private GetOrdersHandler GetOrders { get; set; } = default!;

    [Inject]
    private DeleteOrderHandler DeleteOrder { get; set; } = default!;

    private string DeleteTitle => $"Delete {deleting?.Description}?";

    protected override Task<Result<IReadOnlyList<OrderResponse>>> LoadAsync(CancellationToken cancellationToken) =>
        GetOrders.HandleAsync(cancellationToken);

    private Task RefreshAsync()
    {
        selected = null;
        selection = [];
        return ReloadAsync();
    }

    private void OnSelectionChanged(IReadOnlyCollection<OrderResponse> items)
    {
        selection = items;
        selected = items.FirstOrDefault();
    }

    private void OpenCreate()
    {
        editing = null;
        formOpen = true;
    }

    private void OpenEdit(OrderResponse order)
    {
        editing = order;
        formOpen = true;
    }

    private void OpenDelete(OrderResponse order)
    {
        deleting = order;
        deleteOpen = true;
    }

    private Task<Result<Unit>> DeleteAsync(CancellationToken cancellationToken) =>
        DeleteOrder.HandleAsync(deleting!.Id, cancellationToken);
}
