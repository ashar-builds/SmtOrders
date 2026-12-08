using BlazorBlueprint.Primitives;
using BlazorBlueprint.Primitives.DataGrid;
using SmtOrders.Client.Common.Api;
using SmtOrders.Client.Common.Logging;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Common.Components;

/// <summary>A page that shows one page of a list at a time, as the table asks for it.</summary>
public abstract class ListPageBase<TItem> : CancellableComponentBase
    where TItem : class
{
    protected BlazorBlueprint.Components.BbDataGrid<TItem>? Table { get; set; }

    protected ResultError? LoadError { get; private set; }

    protected bool Loading { get; private set; } = true;

    protected string? Search { get; private set; }

    protected DataGridState<TItem> Grid { get; } = new() { Pagination = { PageSize = 5 } };

    protected abstract Task<Result<PagedResponse<TItem>>> LoadAsync(ListRequest list, CancellationToken cancellationToken);

    protected async ValueTask<DataGridResult<TItem>> ProvideAsync(DataGridRequest request)
    {
        var pageSize = request.Count is > 0 ? request.Count.Value : Grid.Pagination.PageSize;
        var sort = request.SortDefinitions.FirstOrDefault(definition => definition.Direction != SortDirection.None);
        Search = string.IsNullOrWhiteSpace(request.SearchText) ? null : request.SearchText;

        var list = new ListRequest(
            request.StartIndex / pageSize + 1,
            pageSize,
            Search,
            sort?.ColumnId,
            sort is null ? null : sort.Direction == SortDirection.Descending);

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken, request.CancellationToken);

        try
        {
            Logger.ListLoading();
            SetLoading(true);
            var result = await LoadAsync(list, linked.Token);

            if (result.Value is not ResultError && result.Match(page => page.Items.Count == 0 && page.TotalCount > 0, _ => false))
            {
                var lastPage = result.Match(page => (page.TotalCount + pageSize - 1) / pageSize, _ => 1);
                Grid.Pagination.GoToPage(lastPage);
                result = await LoadAsync(list with { Page = lastPage }, linked.Token);
            }

            return Show(result);
        }
        catch (OperationCanceledException) when (linked.IsCancellationRequested)
        {
            Logger.ListCancelled();
            return Empty();
        }
        finally
        {
            if (!CancellationToken.IsCancellationRequested)
            {
                SetLoading(false);
            }
        }
    }

    protected Task ReloadAsync() => Table?.RefreshDataAsync() ?? Task.CompletedTask;

    private static DataGridResult<TItem> Empty() => new() { Items = [], TotalItemCount = 0 };

    private void SetLoading(bool loading)
    {
        Loading = loading;
        StateHasChanged();
    }

    private DataGridResult<TItem> Show(Result<PagedResponse<TItem>> result)
    {
        var error = result.Value as ResultError;

        if (error is not null)
        {
            var errorType = error.GetType().Name;
            Logger.ListFailed(errorType);
        }

        LoadError = error;

        return result.Match(
            page =>
            {
                Logger.ListLoaded(page.Items.Count);
                return new DataGridResult<TItem> { Items = page.Items.ToList(), TotalItemCount = page.TotalCount };
            },
            _ => Empty());
    }
}
