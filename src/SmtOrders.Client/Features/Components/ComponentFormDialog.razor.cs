using Microsoft.AspNetCore.Components;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Components;

public partial class ComponentFormDialog
{
    [Inject]
    private CreateComponentHandler CreateComponent { get; set; } = default!;

    [Inject]
    private UpdateComponentHandler UpdateComponent { get; set; } = default!;

    protected override string SavedMessage => IsEdit ? "The component was updated." : "The component was created.";

    protected override ComponentFormModel CreateModel(ComponentResponse? item) => ComponentFormModel.From(item);

    protected override object CreateRequest(ComponentFormModel model) =>
        IsEdit ? model.ToUpdateRequest() : model.ToCreateRequest();

    protected override Task<Result<IdResponse>> SendAsync(ComponentFormModel model, ComponentResponse? item, CancellationToken cancellationToken) =>
        item is null
            ? CreateComponent.HandleAsync(model.ToCreateRequest(), cancellationToken)
            : UpdateComponent.HandleAsync(item.Id, model.ToUpdateRequest(), cancellationToken);
}
