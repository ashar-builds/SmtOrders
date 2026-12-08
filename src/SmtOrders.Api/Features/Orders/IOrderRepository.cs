using SmtOrders.Api.Common.Persistence;
using SmtOrders.Api.Domain;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Orders;

namespace SmtOrders.Api.Features.Orders;

public interface IOrderRepository : IRepository<Order>
{
    Task<PagedResponse<OrderResponse>> GetPageAsync(OrderQuery query, CancellationToken cancellationToken);

    Task<OrderResponse?> GetSummaryAsync(Guid id, CancellationToken cancellationToken);

    Task<int> CountBoardsAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Loads into the order only those of its boards that have one of the ids.</summary>
    Task LoadBoardsAsync(Order order, IReadOnlyCollection<Guid> boardIds, CancellationToken cancellationToken);
}
