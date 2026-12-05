using Microsoft.AspNetCore.Components;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Boards;

public partial class BoardsPage
{
    private bool formOpen;
    private bool deleteOpen;
    private BoardResponse? editing;
    private BoardResponse? deleting;
    private BoardResponse? selected;
    private IReadOnlyCollection<BoardResponse> selection = [];

    [Inject]
    private GetBoardsHandler GetBoards { get; set; } = default!;

    [Inject]
    private DeleteBoardHandler DeleteBoard { get; set; } = default!;

    private string DeleteTitle => $"Delete {deleting?.Description}?";

    protected override Task<Result<IReadOnlyList<BoardResponse>>> LoadAsync(CancellationToken cancellationToken) =>
        GetBoards.HandleAsync(cancellationToken);

    private Task RefreshAsync()
    {
        selected = null;
        selection = [];
        return ReloadAsync();
    }

    private void OnSelectionChanged(IReadOnlyCollection<BoardResponse> items)
    {
        selection = items;
        selected = items.FirstOrDefault();
    }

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
