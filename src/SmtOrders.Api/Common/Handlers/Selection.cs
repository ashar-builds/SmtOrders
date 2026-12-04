using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Common.Handlers;

internal static class Selection
{
    public static IReadOnlyList<Guid> Missing(IEnumerable<Guid> requested, IEnumerable<IEntity> found)
    {
        var foundIds = found.Select(entity => entity.Id).ToHashSet();
        return requested.Where(id => !foundIds.Contains(id)).ToList();
    }
}
