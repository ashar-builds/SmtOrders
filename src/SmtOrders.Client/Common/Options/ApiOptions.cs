using System.ComponentModel.DataAnnotations;

namespace SmtOrders.Client.Common.Options;

public sealed class ApiOptions
{
    public const string SectionName = "Api";

    [Required(AllowEmptyStrings = false), Url]
    public string BaseAddress { get; init; } = string.Empty;
}
