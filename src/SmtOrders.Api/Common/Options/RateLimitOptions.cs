using System.ComponentModel.DataAnnotations;

namespace SmtOrders.Api.Common.Options;

public sealed class RateLimitOptions
{
    public const string SectionName = "RateLimiting";

    /// <summary>How many requests one user, or one address before signing in, may make in a minute.</summary>
    [Range(1, int.MaxValue)]
    public int PermitsPerMinute { get; set; } = 100;
}
