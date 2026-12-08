using SmtOrders.Contracts.Components;
using SmtOrders.Client.Common.Api;
using BlazorBlueprint.Primitives;
using Microsoft.AspNetCore.Components;
using SmtOrders.Client.Features.Components;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Boards;

public partial class BoardFormDialog
{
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

    private Task<Result<PagedResponse<ComponentResponse>>> LoadCurrentAsync(ListRequest list, CancellationToken cancellationToken) =>
        GetComponents.HandleAsync(list, Item!.Id, cancellationToken);

    private async Task<Result<PagedResponse<SelectOption<Guid>>>> LoadChoicesAsync(ListRequest list, CancellationToken cancellationToken) =>
        (await GetComponents.HandleAsync(list, null, cancellationToken)).ToOptions(component => component.Id, component => $"{component.Description} (qty {component.Quantity})");

    private void ToggleRemoval(Guid componentId)
    {
        if (!Model!.RemovedComponentIds.Remove(componentId))
        {
            Model.RemovedComponentIds.Add(componentId);
        }

        EditContext!.NotifyFieldChanged(EditContext.Field(nameof(BoardFormModel.ComponentIds)));
    }

    protected override Task<Result<IdResponse>> SendAsync(BoardFormModel model, BoardResponse? item, CancellationToken cancellationToken) =>
        item is null
            ? CreateBoard.HandleAsync(model.ToCreateRequest(), cancellationToken)
            : UpdateBoard.HandleAsync(item.Id, model.ToUpdateRequest(), cancellationToken);
}
