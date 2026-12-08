using SmtOrders.Client.Common.Api;
using SmtOrders.Contracts.Common;
using BlazorBlueprint.Primitives;
using SmtOrders.Client.Features.Components;
using Microsoft.AspNetCore.Components;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Boards;

public partial class BoardsPage
{
    private Guid? componentFilter;
    private bool formOpen;
    private bool deleteOpen;
    private BoardResponse? editing;
    private BoardResponse? deleting;
    private BoardResponse? viewing;

    [Inject]
    private GetBoardsHandler GetBoards { get; set; } = default!;

    [Inject]
    private DeleteBoardHandler DeleteBoard { get; set; } = default!;

    [Inject]
    private GetComponentsHandler GetComponents { get; set; } = default!;

    private string DeleteTitle => $"Delete {deleting?.Description}?";

    protected override Task<Result<PagedResponse<BoardResponse>>> LoadAsync(ListRequest list, CancellationToken cancellationToken) =>
        GetBoards.HandleAsync(list, null, componentFilter, cancellationToken);

    private async Task<Result<PagedResponse<SelectOption<Guid>>>> LoadComponentChoicesAsync(ListRequest list, CancellationToken cancellationToken) =>
        (await GetComponents.HandleAsync(list, null, cancellationToken)).ToOptions(component => component.Id, component => component.Description);

    private Task FilterByComponentAsync(Guid? componentId)
    {
        componentFilter = componentId;
        Grid.Pagination.GoToPage(1);
        return ReloadAsync();
    }

    private void OpenDetail(BoardResponse board) => viewing = board;

    private void CloseDetail() => viewing = null;

    private void OpenCreate()
    {
        editing = null;
        formOpen = true;
    }

    private void OpenEdit(BoardResponse board)
    {
        editing = board;
        formOpen = true;
    }

    private void OpenDelete(BoardResponse board)
    {
        deleting = board;
        deleteOpen = true;
    }

    private Task<Result<Unit>> DeleteAsync(CancellationToken cancellationToken) =>
        DeleteBoard.HandleAsync(deleting!.Id, cancellationToken);
}
