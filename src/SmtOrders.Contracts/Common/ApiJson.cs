using System.Text.Json;
using System.Text.Json.Serialization;

namespace SmtOrders.Contracts.Common;

/// <summary>The JSON rules shared by the API and its clients, so that both sides read and write the same wire format.</summary>
public static class ApiJson
{
    /// <summary>Applies the strict settings: strict numbers, case-sensitive names, no duplicate properties, nulls left out, camelCase.</summary>
    /// <param name="options">The options to configure.</param>
    /// <returns>The same options, for chaining.</returns>
    public static JsonSerializerOptions Configure(JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        options.NumberHandling = JsonNumberHandling.Strict;
        options.PropertyNameCaseInsensitive = false;
        options.AllowDuplicateProperties = false;
        options.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        return options;
    }
}
