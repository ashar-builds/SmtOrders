using Serilog.Events;
using SmtOrders.Api.Common.Health;

namespace SmtOrders.Api.Common.Logging;

public static class RequestLogLevel
{
    public static LogEventLevel For(HttpContext context, double elapsedMilliseconds, Exception? exception)
    {
        if (exception is not null || context.Response.StatusCode >= StatusCodes.Status500InternalServerError)
        {
            return LogEventLevel.Error;
        }

        if (IsRoutine(context.Request))
        {
            return LogEventLevel.Debug;
        }

        return context.Response.StatusCode is >= StatusCodes.Status400BadRequest and not StatusCodes.Status499ClientClosedRequest
            ? LogEventLevel.Warning
            : LogEventLevel.Information;
    }

    public static LogLevel ForArrival(HttpRequest request) => IsRoutine(request) ? LogLevel.Debug : LogLevel.Information;

    private static bool IsRoutine(HttpRequest request) =>
        HttpMethods.IsOptions(request.Method) || request.Path.StartsWithSegments(HealthServiceCollectionExtensions.BasePath);
}
