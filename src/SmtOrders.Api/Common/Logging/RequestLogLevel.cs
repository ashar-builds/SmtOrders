using Serilog.Events;
using SmtOrders.Api.Common.Health;

namespace SmtOrders.Api.Common.Logging;

public static class RequestLogLevel
{
    public static LogEventLevel For(HttpContext context, double elapsedMilliseconds, Exception? exception)
    {
        if (exception is not null || context.Response.StatusCode > StatusCodes.Status499ClientClosedRequest)
        {
            return LogEventLevel.Error;
        }

        return context.Request.Path.StartsWithSegments(HealthServiceCollectionExtensions.BasePath)
            ? LogEventLevel.Debug
            : LogEventLevel.Information;
    }
}
