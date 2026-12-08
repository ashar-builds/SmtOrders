using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SmtOrders.Contracts.Common;

namespace SmtOrders.Api.Common.Persistence;

internal static class PagingExtensions
{
    public const string LikeEscape = "\\";

    /// <summary>The LIKE pattern that matches descriptions containing the text, or null when there is nothing to search for.</summary>
    public static string? ContainsPattern(string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return null;
        }

        var escaped = search.Trim()
            .Replace(LikeEscape, LikeEscape + LikeEscape, StringComparison.Ordinal)
            .Replace("%", LikeEscape + "%", StringComparison.Ordinal)
            .Replace("_", LikeEscape + "_", StringComparison.Ordinal)
            .Replace("[", LikeEscape + "[", StringComparison.Ordinal);

        return $"%{escaped}%";
    }

    public static IOrderedQueryable<T> Sorted<T, TKey>(this IQueryable<T> query, Expression<Func<T, TKey>> key, bool descending) =>
        descending ? query.OrderByDescending(key) : query.OrderBy(key);

    public static async Task<PagedResponse<T>> ToPageAsync<T>(this IQueryable<T> query, PageQuery page, CancellationToken cancellationToken)
    {
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page.Page - 1) * page.PageSize).Take(page.PageSize).ToListAsync(cancellationToken);

        return new PagedResponse<T>(items, total, page.Page, page.PageSize);
    }
}
