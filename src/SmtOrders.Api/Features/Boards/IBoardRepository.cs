using SmtOrders.Api.Common.Persistence;
using SmtOrders.Api.Domain;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Common;

namespace SmtOrders.Api.Features.Boards;

public interface IBoardRepository : IRepository<Board>
{
    Task<PagedResponse<BoardResponse>> GetPageAsync(BoardQuery query, CancellationToken cancellationToken);

    Task<BoardResponse?> GetSummaryAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> IsUsedByAnOrderAsync(Guid id, CancellationToken cancellationToken);

    Task<int> CountComponentsAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Loads into the board only those of its components that have one of the ids.</summary>
    Task LoadComponentsAsync(Board board, IReadOnlyCollection<Guid> componentIds, CancellationToken cancellationToken);
}
