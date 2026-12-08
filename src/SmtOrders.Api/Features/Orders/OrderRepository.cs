using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SmtOrders.Api.Common.Persistence;
using SmtOrders.Api.Domain;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Orders;

namespace SmtOrders.Api.Features.Orders;

public sealed class OrderRepository(AppDbContext context) : Repository<Order>(context), IOrderRepository
{
    private static readonly Expression<Func<Order, OrderResponse>> Summary =
        order => new OrderResponse(order.Id, order.Description, order.OrderDate, order.Boards.Count);

    public Task<PagedResponse<OrderResponse>> GetPageAsync(OrderQuery query, CancellationToken cancellationToken)
    {
        var orders = Set.AsNoTracking();

        if (query.BoardId is { } boardId)
        {
            orders = orders.Where(order => order.Boards.Any(board => board.Id == boardId));
        }

        if (PagingExtensions.ContainsPattern(query.Search) is { } pattern)
        {
            orders = orders.Where(order => EF.Functions.Like(order.Description, pattern, PagingExtensions.LikeEscape));
        }

        var descending = query.Descending ?? query.SortBy == OrderSortField.OrderDate;
        var sorted = query.SortBy switch
        {
            OrderSortField.Description => orders.Sorted(order => order.Description, descending),
            OrderSortField.BoardCount => orders.Sorted(order => order.Boards.Count, descending),
            _ => orders.Sorted(order => order.OrderDate, descending),
        };

        return sorted.ThenBy(order => order.Id).Select(Summary).ToPageAsync(query, cancellationToken);
    }

    public Task<OrderResponse?> GetSummaryAsync(Guid id, CancellationToken cancellationToken) =>
        Set.AsNoTracking().Where(order => order.Id == id).Select(Summary).FirstOrDefaultAsync(cancellationToken);

    public Task<int> CountBoardsAsync(Guid id, CancellationToken cancellationToken) =>
        Set.Where(order => order.Id == id).Select(order => order.Boards.Count).SingleAsync(cancellationToken);

    public Task LoadBoardsAsync(Order order, IReadOnlyCollection<Guid> boardIds, CancellationToken cancellationToken) =>
        Context.Entry(order)
            .Collection(entity => entity.Boards)
            .Query()
            .Where(board => boardIds.Contains(board.Id))
            .LoadAsync(cancellationToken);
}
