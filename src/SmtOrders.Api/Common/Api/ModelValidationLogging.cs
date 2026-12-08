using Microsoft.AspNetCore.Mvc;

namespace SmtOrders.Api.Common.Api;

internal static partial class ModelValidationLogging
{
    private const int MaximumFieldLength = 100;

    /// <summary>
    /// Logs the requests that are rejected before they reach a handler. Only field names are logged, never the values.
    /// </summary>
    public static IServiceCollection AddModelValidationLogging(this IServiceCollection services) =>
        services.PostConfigure<ApiBehaviorOptions>(options =>
        {
            var respond = options.InvalidModelStateResponseFactory;

            options.InvalidModelStateResponseFactory = context =>
            {
                var logger = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>()
                    .CreateLogger(typeof(ModelValidationLogging).FullName!);
                var fields = context.ModelState
                    .Where(entry => entry.Value is { Errors.Count: > 0 })
                    .Select(entry => Printable(entry.Key))
                    .ToList();

                LogRejected(logger, context.ActionDescriptor.DisplayName, fields);
                return respond(context);
            };
        });

    private static string Printable(string field) =>
        new(field.Where(character => !char.IsControl(character)).Take(MaximumFieldLength).ToArray());

    [LoggerMessage(Level = LogLevel.Warning, Message = "Request validation failed for {Action}. Invalid fields: {Fields}")]
    private static partial void LogRejected(ILogger logger, string? action, IReadOnlyList<string> fields);
}
