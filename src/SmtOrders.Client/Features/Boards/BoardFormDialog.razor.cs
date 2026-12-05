using BlazorBlueprint.Primitives;
using Microsoft.AspNetCore.Components;
using SmtOrders.Client.Features.Components;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Boards;

public partial class BoardFormDialog
{
    private IReadOnlyList<SelectOption<Guid>> options = [];

    [Inject]
    private CreateBoardHandler CreateBoard { get; set; } = default!;

    [Inject]
    private UpdateBoardHandler UpdateBoard { get; set; } = default!;

    [Inject]
    private GetComponentsHandler GetComponents { get; set; } = default!;

    protected override string SavedMessage => IsEdit ? "The board was updated." : "The board was created.";

    protected override BoardFormModel CreateModel(BoardResponse? item) => BoardFormModel.From(item);

    protected override object CreateRequest(BoardFormModel model) =>
        IsEdit ? model.ToUpdateRequest() : model.ToCreateRequest();

    protected override async Task OnOpenedAsync(CancellationToken cancellationToken)
    {
        var result = await GetComponents.HandleAsync(cancellationToken);

        if (result.Value is ResultError error)
        {
            Problem = error;
            options = [];
            return;
        }

        options = result.Match(
            components => components.Select(component => new SelectOption<Guid>(component.Id, $"{component.Description} (qty {component.Quantity})")).ToList(),
            _ => []);
    }

    protected override Task<Result<IdResponse>> SendAsync(BoardFormModel model, BoardResponse? item, CancellationToken cancellationToken) =>
        item is null
            ? CreateBoard.HandleAsync(model.ToCreateRequest(), cancellationToken)
            : UpdateBoard.HandleAsync(item.Id, model.ToUpdateRequest(), cancellationToken);
}
