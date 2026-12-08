namespace SmtOrders.Contracts.Common;

/// <summary>One page of a list.</summary>
/// <param name="Items">The items of this page.</param>
/// <param name="TotalCount">How many items match in total, on all pages.</param>
/// <param name="Page">The number of this page, starting at 1.</param>
/// <param name="PageSize">The largest number of items a page holds.</param>
public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);
