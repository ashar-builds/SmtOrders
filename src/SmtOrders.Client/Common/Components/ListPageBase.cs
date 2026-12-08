using BlazorBlueprint.Primitives.DataGrid;
using SmtOrders.Client.Common.Logging;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Common.Components;

public abstract class ListPageBase<TItem> : CancellableComponentBase
    where TItem : class
{
    protected IReadOnlyList<TItem> Items { get; private set; } = [];

    protected bool Loading { get; private set; } = true;

    protected ResultError? LoadError { get; private set; }

    protected DataGridState<TItem> Grid { get; } = new() { Pagination = { PageSize = 5 } };

    protected abstract Task<Result<IReadOnlyList<TItem>>> LoadAsync(CancellationToken cancellationToken);

    protected override Task OnInitializedAsync() => ReloadAsync();

    protected async Task ReloadAsync()
    {
        Loading = true;
        LoadError = null;

        try
        {
            Logger.ListLoading();
            var result = await LoadAsync(CancellationToken);

            if (result.Value is ResultError error)
            {
                LoadError = error;
                var errorType = error.GetType().Name;
                Logger.ListFailed(errorType);
            }
            else
            {
                Items = result.Match(items => items, _ => []);
                Logger.ListLoaded(Items.Count);
            }
        }
        catch (OperationCanceledException) when (CancellationToken.IsCancellationRequested)
        {
            Logger.ListCancelled();
            return;
        }

        Loading = false;
    }
}
