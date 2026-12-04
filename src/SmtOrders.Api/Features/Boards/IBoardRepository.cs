using SmtOrders.Api.Common.Persistence;
using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Features.Boards;

public interface IBoardRepository : IRepository<Board>
{
    Task<Board?> GetWithComponentsAsync(Guid id, CancellationToken cancellationToken);

    Task<Board?> GetWithOrdersAsync(Guid id, CancellationToken cancellationToken);

    Task<Board?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Board>> GetAllDetailsAsync(Guid? orderId, CancellationToken cancellationToken);
}
