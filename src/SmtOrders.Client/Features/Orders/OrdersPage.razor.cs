using SmtOrders.Client.Common.Api;
using SmtOrders.Contracts.Common;
using BlazorBlueprint.Primitives;
using SmtOrders.Client.Features.Boards;
using Microsoft.AspNetCore.Components;
using SmtOrders.Contracts.Orders;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Orders;

public partial class OrdersPage
{
    private Guid? boardFilter;
    private bool formOpen;
    private bool deleteOpen;
    private OrderResponse? editing;
    private OrderResponse? deleting;
    private OrderResponse? viewing;

    [Inject]
    private GetOrdersHandler GetOrders { get; set; } = default!;

    [Inject]
    private DeleteOrderHandler DeleteOrder { get; set; } = default!;

    [Inject]
    private GetBoardsHandler GetBoards { get; set; } = default!;

    private string DeleteTitle => $"Delete {deleting?.Description}?";

    protected override Task<Result<PagedResponse<OrderResponse>>> LoadAsync(ListRequest list, CancellationToken cancellationToken) =>
        GetOrders.HandleAsync(list, boardFilter, cancellationToken);

    private async Task<Result<PagedResponse<SelectOption<Guid>>>> LoadBoardChoicesAsync(ListRequest list, CancellationToken cancellationToken) =>
        (await GetBoards.HandleAsync(list, null, null, cancellationToken)).ToOptions(board => board.Id, board => board.Description);

    private Task FilterByBoardAsync(Guid? boardId)
    {
        boardFilter = boardId;
        Grid.Pagination.GoToPage(1);
        return ReloadAsync();
    }

    private void OpenDetail(OrderResponse order) => viewing = order;

    private void CloseDetail() => viewing = null;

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
