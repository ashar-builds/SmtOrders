using Serilog.Context;
using SmtOrders.Contracts.Common;

namespace SmtOrders.Api.Common.Logging;

/// <summary>
/// Gives every request an identifier, taken from the caller when it sends a well-formed one. Every log line written while
/// the request runs carries it, and the response returns it.
/// </summary>
internal sealed partial class RequestIdMiddleware(RequestDelegate next, ILogger<RequestIdMiddleware> logger)
{
    public const string LogProperty = "CorrelationId";

    private const int MaximumLength = 64;

    public async Task InvokeAsync(HttpContext context)
    {
        var requestId = Resolve(context.Request.Headers[RequestHeaders.RequestId]);

        context.Response.OnStarting(() =>
        {
            context.Response.Headers[RequestHeaders.RequestId] = requestId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty(LogProperty, requestId))
        {
            var level = RequestLogLevel.ForArrival(context.Request);
            LogStarted(level, context.Request.Method, context.Request.Path);
            await next(context);
        }
    }

    private static string Resolve(string? requested) =>
        requested is { Length: > 0 and <= MaximumLength } && requested.All(IsSafe)
            ? requested
            : Guid.CreateVersion7().ToString("N");

    private static bool IsSafe(char character) => char.IsAsciiLetterOrDigit(character) || character is '-' or '_';

    [LoggerMessage(Message = "HTTP {Method} {Path} started")]
    private partial void LogStarted(LogLevel level, string method, PathString path);
}
