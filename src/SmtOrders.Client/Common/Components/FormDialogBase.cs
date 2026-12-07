using BlazorBlueprint.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using SmtOrders.Client.Common.Forms;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Common.Components;

public abstract class FormDialogBase<TModel, TItem> : CancellableComponentBase
    where TModel : class
    where TItem : class
{
    private FormSubmitter? submitter;
    private bool wasOpen;

    [Inject]
    private ToastService Toasts { get; set; } = default!;

    [Parameter]
    public bool Open { get; set; }

    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    [Parameter]
    public TItem? Item { get; set; }

    [Parameter]
    public EventCallback Saved { get; set; }

    protected TModel? Model { get; private set; }

    protected EditContext? EditContext { get; private set; }

    protected ResultError? Problem { get; set; }

    protected bool Saving { get; private set; }

    protected bool IsEdit => Item is not null;

    protected bool CanSave =>
        Open && !Saving && Model is not null && RequestValidation.Validate(Model, CreateRequest(Model)).Count == 0;

    protected abstract string SavedMessage { get; }

    protected abstract TModel CreateModel(TItem? item);

    protected abstract object CreateRequest(TModel model);

    protected abstract Task<Result<IdResponse>> SendAsync(TModel model, TItem? item, CancellationToken cancellationToken);

    protected virtual Task OnOpenedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    protected override async Task OnParametersSetAsync()
    {
        var opening = Open && !wasOpen;
        wasOpen = Open;

        if (!opening)
        {
            return;
        }

        Model = CreateModel(Item);
        EditContext = new EditContext(Model);
        EditContext.OnFieldChanged += OnFieldChanged;
        submitter = new FormSubmitter(EditContext);
        Problem = null;

        try
        {
            await OnOpenedAsync(CancellationToken);
        }
        catch (OperationCanceledException) when (CancellationToken.IsCancellationRequested)
        {
        }
    }

    protected async Task SubmitAsync()
    {
        if (!Open || Saving)
        {
            return;
        }

        Saving = true;

        try
        {
            Problem = await submitter!.SubmitAsync(Model!, CreateRequest(Model!), () => SendAsync(Model!, Item, CancellationToken));
        }
        catch (OperationCanceledException) when (CancellationToken.IsCancellationRequested)
        {
            return;
        }
        finally
        {
            Saving = false;
        }

        if (Problem is null)
        {
            Toasts.Success(SavedMessage);
            await OpenChanged.InvokeAsync(false);
            await Saved.InvokeAsync();
        }
    }

    private void OnFieldChanged(object? sender, FieldChangedEventArgs args) =>
        submitter!.Revalidate(args.FieldIdentifier, Model!, CreateRequest(Model!));
}
