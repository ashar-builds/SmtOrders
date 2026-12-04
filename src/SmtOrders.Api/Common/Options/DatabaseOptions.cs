using System.ComponentModel.DataAnnotations;

namespace SmtOrders.Api.Common.Options;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    [Required(AllowEmptyStrings = false)]
    public string ConnectionString { get; init; } = string.Empty;

    public bool MigrateOnStartup { get; init; } = true;
}
