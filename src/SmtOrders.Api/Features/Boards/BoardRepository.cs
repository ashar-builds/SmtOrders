using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SmtOrders.Api.Common.Persistence;
using SmtOrders.Api.Domain;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Common;

namespace SmtOrders.Api.Features.Boards;

public sealed class BoardRepository(AppDbContext context) : Repository<Board>(context), IBoardRepository
{
    private static readonly Expression<Func<Board, BoardResponse>> Summary =
        board => new BoardResponse(board.Id, board.Description, board.Length, board.Width, board.Components.Count);

    public Task<PagedResponse<BoardResponse>> GetPageAsync(BoardQuery query, CancellationToken cancellationToken)
    {
        var boards = Set.AsNoTracking();

        if (query.OrderId is { } orderId)
        {
            boards = boards.Where(board => board.Orders.Any(order => order.Id == orderId));
        }

        if (query.ComponentId is { } componentId)
        {
            boards = boards.Where(board => board.Components.Any(component => component.Id == componentId));
        }

        if (PagingExtensions.ContainsPattern(query.Search) is { } pattern)
        {
            boards = boards.Where(board => EF.Functions.Like(board.Description, pattern, PagingExtensions.LikeEscape));
        }

        var descending = query.Descending ?? false;
        var sorted = query.SortBy switch
        {
            BoardSortField.Length => boards.Sorted(board => board.Length, descending),
            BoardSortField.Width => boards.Sorted(board => board.Width, descending),
            BoardSortField.ComponentCount => boards.Sorted(board => board.Components.Count, descending),
            _ => boards.Sorted(board => board.Description, descending),
        };

        return sorted.ThenBy(board => board.Id).Select(Summary).ToPageAsync(query, cancellationToken);
    }

    public Task<BoardResponse?> GetSummaryAsync(Guid id, CancellationToken cancellationToken) =>
        Set.AsNoTracking().Where(board => board.Id == id).Select(Summary).FirstOrDefaultAsync(cancellationToken);

    public Task<bool> IsUsedByAnOrderAsync(Guid id, CancellationToken cancellationToken) =>
        Set.AnyAsync(board => board.Id == id && board.Orders.Any(), cancellationToken);

    public Task<int> CountComponentsAsync(Guid id, CancellationToken cancellationToken) =>
        Set.Where(board => board.Id == id).Select(board => board.Components.Count).SingleAsync(cancellationToken);

    public Task LoadComponentsAsync(Board board, IReadOnlyCollection<Guid> componentIds, CancellationToken cancellationToken) =>
        Context.Entry(board)
            .Collection(entity => entity.Components)
            .Query()
            .Where(component => componentIds.Contains(component.Id))
            .LoadAsync(cancellationToken);
}
