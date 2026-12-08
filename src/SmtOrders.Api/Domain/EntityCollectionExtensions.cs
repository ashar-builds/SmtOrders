namespace SmtOrders.Api.Domain;

internal static class EntityCollectionExtensions
{
    /// <summary>Removes the items with the given ids and adds the new ones. Items already there are not added twice.</summary>
    public static void Change<T>(this ICollection<T> collection, IEnumerable<T> add, IReadOnlyCollection<Guid> removeIds) where T : IEntity
    {
        foreach (var removed in collection.Where(item => removeIds.Contains(item.Id)).ToList())
        {
            collection.Remove(removed);
        }

        var existingIds = collection.Select(item => item.Id).ToHashSet();

        foreach (var added in add.Where(item => !existingIds.Contains(item.Id)))
        {
            collection.Add(added);
        }
    }
}
