using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Common.Persistence;

public interface IRepository<T> where T : class, IEntity
{
    Task<T?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);

    void Add(T entity);

    void Remove(T entity);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
