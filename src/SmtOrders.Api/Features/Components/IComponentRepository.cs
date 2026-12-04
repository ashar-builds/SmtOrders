using SmtOrders.Api.Common.Persistence;
using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Features.Components;

public interface IComponentRepository : IRepository<Component>
{
    Task<Component?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<Component?> GetWithBoardsAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Component>> GetAllAsync(Guid? boardId, CancellationToken cancellationToken);
}
