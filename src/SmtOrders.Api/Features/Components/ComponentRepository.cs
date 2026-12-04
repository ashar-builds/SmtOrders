using Microsoft.EntityFrameworkCore;
using SmtOrders.Api.Common.Persistence;
using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Features.Components;

public sealed class ComponentRepository(AppDbContext context) : Repository<Component>(context), IComponentRepository
{
    public Task<Component?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        Set.AsNoTracking().FirstOrDefaultAsync(component => component.Id == id, cancellationToken);

    public Task<Component?> GetWithBoardsAsync(Guid id, CancellationToken cancellationToken) =>
        Set.Include(component => component.Boards)
            .FirstOrDefaultAsync(component => component.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Component>> GetAllAsync(Guid? boardId, CancellationToken cancellationToken)
    {
        var query = Set.AsNoTracking();

        if (boardId is not null)
        {
            query = query.Where(component => component.Boards.Any(board => board.Id == boardId));
        }

        return await query.ToListAsync(cancellationToken);
    }
}
