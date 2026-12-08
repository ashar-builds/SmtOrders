using SmtOrders.Api.Common.Persistence;
using SmtOrders.Api.Domain;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Components;

namespace SmtOrders.Api.Features.Components;

public interface IComponentRepository : IRepository<Component>
{
    Task<PagedResponse<ComponentResponse>> GetPageAsync(ComponentQuery query, CancellationToken cancellationToken);

    Task<ComponentResponse?> GetSummaryAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> IsUsedByABoardAsync(Guid id, CancellationToken cancellationToken);
}
