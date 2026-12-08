namespace SmtOrders.Client.Common.Api;

/// <summary>Which page of a list to load, and how it is searched and sorted.</summary>
public sealed record ListRequest(int Page, int PageSize, string? Search = null, string? SortBy = null, bool? Descending = null);
