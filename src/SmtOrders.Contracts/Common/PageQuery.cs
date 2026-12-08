using System.ComponentModel.DataAnnotations;

namespace SmtOrders.Contracts.Common;

/// <summary>The paging and search options every list accepts.</summary>
public abstract record PageQuery
{
    /// <summary>The page to return, starting at 1.</summary>
    [Range(1, DomainRules.MaximumPage)]
    public int Page { get; init; } = 1;

    /// <summary>How many items a page holds.</summary>
    [Range(1, DomainRules.MaximumPageSize)]
    public int PageSize { get; init; } = DomainRules.DefaultPageSize;

    /// <summary>Only items whose description contains this text are returned.</summary>
    [MaxLength(DomainRules.DescriptionMaxLength)]
    public string? Search { get; init; }

    /// <summary>Reverses the sort order.</summary>
    public bool? Descending { get; init; }
}
