using System.ComponentModel.DataAnnotations;

namespace SmtOrders.Api.Common.Options;

public sealed class AllowedOriginsOptions
{
    public const string SectionName = "Cors";

    [Required, MinLength(1)]
    public string[] AllowedOrigins { get; init; } = [];
}
