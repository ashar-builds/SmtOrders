using SmtOrders.Api.Common.Persistence;
using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Features.Orders;

public interface IOrderRepository : IRepository<Order>
{
    Task<Order?> GetWithBoardsAsync(Guid id, CancellationToken cancellationToken);

    Task<Order?> GetWithBoardsAndComponentsAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Order>> GetAllWithBoardsAndComponentsAsync(CancellationToken cancellationToken);
}
