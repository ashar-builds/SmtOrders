using BlazorBlueprint.Primitives;
using Microsoft.AspNetCore.Components;
using SmtOrders.Client.Features.Boards;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Orders;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Orders;

public partial class OrderFormDialog
{
    private IReadOnlyList<SelectOption<Guid>> options = [];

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

    protected override async Task OnOpenedAsync(CancellationToken cancellationToken)
    {
        var result = await GetBoards.HandleAsync(cancellationToken);

        if (result.Value is ResultError error)
        {
            Problem = error;
            options = [];
            return;
        }

        options = result.Match(
            boards => boards.Select(board => new SelectOption<Guid>(board.Id, $"{board.Description} ({board.Components.Count} components)")).ToList(),
            _ => []);
    }

    protected override Task<Result<IdResponse>> SendAsync(OrderFormModel model, OrderResponse? item, CancellationToken cancellationToken) =>
        item is null
            ? CreateOrder.HandleAsync(model.ToCreateRequest(), cancellationToken)
            : UpdateOrder.HandleAsync(item.Id, model.ToUpdateRequest(), cancellationToken);
}
