using Microsoft.EntityFrameworkCore;
using SmtOrders.Api.Common.Persistence;
using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Features.Orders;

public sealed class OrderRepository(AppDbContext context) : Repository<Order>(context), IOrderRepository
{
    public Task<Order?> GetWithBoardsAsync(Guid id, CancellationToken cancellationToken) =>
        Set.Include(order => order.Boards)
            .FirstOrDefaultAsync(order => order.Id == id, cancellationToken);

    public Task<Order?> GetWithBoardsAndComponentsAsync(Guid id, CancellationToken cancellationToken) =>
        WithBoardsAndComponents().FirstOrDefaultAsync(order => order.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Order>> GetAllWithBoardsAndComponentsAsync(CancellationToken cancellationToken) =>
        await WithBoardsAndComponents().ToListAsync(cancellationToken);

    private IQueryable<Order> WithBoardsAndComponents() =>
        Set.AsNoTracking()
            .Include(order => order.Boards)
            .ThenInclude(board => board.Components)
            .AsSplitQuery();
}
