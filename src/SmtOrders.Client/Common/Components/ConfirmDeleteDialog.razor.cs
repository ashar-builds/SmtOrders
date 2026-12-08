using Microsoft.AspNetCore.Components;
using SmtOrders.Client.Common.Logging;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Common.Components;

public partial class ConfirmDeleteDialog : CancellableComponentBase
{
    private ResultError? problem;
    private bool deleting;
    private bool wasOpen;

    [Parameter]
    public bool Open { get; set; }

    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    [Parameter, EditorRequired]
    public string Title { get; set; } = string.Empty;

    [Parameter]
    public string Description { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public Func<CancellationToken, Task<Result<Unit>>> OnConfirm { get; set; } = default!;

    [Parameter]
    public EventCallback Deleted { get; set; }

    protected override void OnParametersSet()
    {
        if (Open && !wasOpen)
        {
            problem = null;
        }

        wasOpen = Open;
    }

    private async Task ConfirmAsync()
    {
        if (!Open || deleting)
        {
            Logger.DeleteIgnored();
            return;
        }

        deleting = true;

        try
        {
            Logger.DeleteConfirmed();
            var result = await OnConfirm(CancellationToken);
            problem = result.Value as ResultError;
        }
        catch (OperationCanceledException) when (CancellationToken.IsCancellationRequested)
        {
            Logger.DialogCancelled();
            return;
        }
        finally
        {
            deleting = false;
        }

        if (problem is null)
        {
            Logger.Deleted();
            await OpenChanged.InvokeAsync(false);
            await Deleted.InvokeAsync();
        }
        else
        {
            var errorType = problem.GetType().Name;
            Logger.NotDeleted(errorType);
        }
    }
}
