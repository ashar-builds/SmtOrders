using Microsoft.Extensions.Options;
using SmtOrders.Api.Common.Options;

namespace SmtOrders.Api.Common.Api;

/// <summary>Says when a browser on an origin that is not allowed calls the API, which the CORS middleware does silently.</summary>
internal sealed partial class CorsRejectionLogging(
    RequestDelegate next,
    IOptions<AllowedOriginsOptions> allowed,
    ILogger<CorsRejectionLogging> logger)
{
    private const int MaximumOriginLength = 200;

    public Task InvokeAsync(HttpContext context)
    {
        var origin = context.Request.Headers.Origin.ToString();

        if (origin.Length > 0 && !IsExpected(origin, context.Request))
        {
            var printable = new string(origin.Where(character => !char.IsControl(character)).Take(MaximumOriginLength).ToArray());
            LogRejected(printable, context.Request.Method, context.Request.Path);
        }

        return next(context);
    }

    private bool IsExpected(string origin, HttpRequest request) =>
        allowed.Value.AllowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase)
        || string.Equals(origin, $"{request.Scheme}://{request.Host}", StringComparison.OrdinalIgnoreCase);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The origin {Origin} is not allowed to call the API ({Method} {Path})")]
    private partial void LogRejected(string origin, string method, PathString path);
}
