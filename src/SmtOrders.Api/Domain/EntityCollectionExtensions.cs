namespace SmtOrders.Api.Domain;

internal static class EntityCollectionExtensions
{
    public static void ReplaceWith<T>(this ICollection<T> collection, IEnumerable<T> items) where T : IEntity
    {
        var target = items.ToList();
        var targetIds = target.Select(item => item.Id).ToHashSet();

        foreach (var removed in collection.Where(item => !targetIds.Contains(item.Id)).ToList())
        {
            collection.Remove(removed);
        }

        var existingIds = collection.Select(item => item.Id).ToHashSet();

        foreach (var added in target.Where(item => !existingIds.Contains(item.Id)))
        {
            collection.Add(added);
        }
    }
}
