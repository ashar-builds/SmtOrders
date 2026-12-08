using SmtOrders.Contracts.Boards;
using SmtOrders.Client.Common.Api;
using BlazorBlueprint.Primitives;
using Microsoft.AspNetCore.Components;
using SmtOrders.Client.Features.Boards;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Orders;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Orders;

public partial class OrderFormDialog
{
    [Inject]
    private CreateOrderHandler CreateOrder { get; set; } = default!;

    [Inject]
    private UpdateOrderHandler UpdateOrder { get; set; } = default!;

    [Inject]
    private GetBoardsHandler GetBoards { get; set; } = default!;

    [Inject]
    private TimeProvider Clock { get; set; } = default!;

    protected override string SavedMessage => IsEdit ? "The order was updated." : "The order was created.";

    protected override OrderFormModel CreateModel(OrderResponse? item) => OrderFormModel.From(item, Clock);

    protected override object CreateRequest(OrderFormModel model) =>
        IsEdit ? model.ToUpdateRequest() : model.ToCreateRequest();

    private Task<Result<PagedResponse<BoardResponse>>> LoadCurrentAsync(ListRequest list, CancellationToken cancellationToken) =>
        GetBoards.HandleAsync(list, Item!.Id, null, cancellationToken);

    private async Task<Result<PagedResponse<SelectOption<Guid>>>> LoadChoicesAsync(ListRequest list, CancellationToken cancellationToken) =>
        (await GetBoards.HandleAsync(list, null, null, cancellationToken)).ToOptions(board => board.Id, board => $"{board.Description} ({board.ComponentCount} components)");

    private void ToggleRemoval(Guid boardId)
    {
        if (!Model!.RemovedBoardIds.Remove(boardId))
        {
            Model.RemovedBoardIds.Add(boardId);
        }

        EditContext!.NotifyFieldChanged(EditContext.Field(nameof(OrderFormModel.BoardIds)));
    }

    protected override Task<Result<IdResponse>> SendAsync(OrderFormModel model, OrderResponse? item, CancellationToken cancellationToken) =>
        item is null
            ? CreateOrder.HandleAsync(model.ToCreateRequest(), cancellationToken)
            : UpdateOrder.HandleAsync(item.Id, model.ToUpdateRequest(), cancellationToken);
}
