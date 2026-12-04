using Microsoft.EntityFrameworkCore;
using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Common.Persistence;

public abstract class Repository<T>(AppDbContext context) : IRepository<T> where T : class, IEntity
{
    protected AppDbContext Context { get; } = context;

    protected DbSet<T> Set => Context.Set<T>();

    public async Task<T?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await Set.FindAsync([id], cancellationToken);

    public async Task<IReadOnlyList<T>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        await Set.Where(entity => ids.Contains(entity.Id)).ToListAsync(cancellationToken);

    public void Add(T entity) => Set.Add(entity);

    public void Remove(T entity) => Set.Remove(entity);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        Context.SaveChangesAsync(cancellationToken);
}
