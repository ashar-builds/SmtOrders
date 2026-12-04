using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace SmtOrders.Api.Common.Middleware;

public sealed partial class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public const int ClientClosedRequestStatusCode = 499;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title) = Classify(httpContext, exception);

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            LogUnhandledException(exception, httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            LogRejectedRequest(httpContext.Request.Method, httpContext.Request.Path, statusCode, exception.GetType().Name);
        }

        httpContext.Response.StatusCode = statusCode;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails { Status = statusCode, Title = title },
        });
    }

    private static (int StatusCode, string Title) Classify(HttpContext httpContext, Exception exception) => exception switch
    {
        BadHttpRequestException badRequest => (badRequest.StatusCode, "The request could not be processed."),
        OperationCanceledException when httpContext.RequestAborted.IsCancellationRequested =>
            (ClientClosedRequestStatusCode, "The client closed the request."),
        _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred."),
    };

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception on {Method} {Path}")]
    private partial void LogUnhandledException(Exception exception, string method, PathString path);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Request {Method} {Path} ended with {StatusCode} because of {ExceptionType}")]
    private partial void LogRejectedRequest(string method, PathString path, int statusCode, string exceptionType);
}
