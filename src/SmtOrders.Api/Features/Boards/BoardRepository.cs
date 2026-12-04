using Microsoft.EntityFrameworkCore;
using SmtOrders.Api.Common.Persistence;
using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Features.Boards;

public sealed class BoardRepository(AppDbContext context) : Repository<Board>(context), IBoardRepository
{
    public Task<Board?> GetWithComponentsAsync(Guid id, CancellationToken cancellationToken) =>
        Set.Include(board => board.Components)
            .FirstOrDefaultAsync(board => board.Id == id, cancellationToken);

    public Task<Board?> GetWithOrdersAsync(Guid id, CancellationToken cancellationToken) =>
        Set.Include(board => board.Orders)
            .FirstOrDefaultAsync(board => board.Id == id, cancellationToken);

    public Task<Board?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        ReadOnlyWithComponents().FirstOrDefaultAsync(board => board.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Board>> GetAllDetailsAsync(Guid? orderId, CancellationToken cancellationToken)
    {
        var query = ReadOnlyWithComponents();

        if (orderId is not null)
        {
            query = query.Where(board => board.Orders.Any(order => order.Id == orderId));
        }

        return await query.ToListAsync(cancellationToken);
    }

    private IQueryable<Board> ReadOnlyWithComponents() =>
        Set.AsNoTracking().Include(board => board.Components).AsSplitQuery();
}
