using System.Diagnostics;
using System.Net;
using SmtOrders.Contracts.Common;

namespace SmtOrders.Client.Common.Api;

/// <summary>Gives each API call its own request id, which the server writes on every log line about that call.</summary>
internal sealed partial class RequestTracingHandler(ILogger<RequestTracingHandler> logger) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var requestId = Guid.CreateVersion7().ToString("N");
        request.Headers.Add(RequestHeaders.RequestId, requestId);

        var method = request.Method.Method;
        var path = request.RequestUri!.AbsolutePath;
        var started = Stopwatch.GetTimestamp();
        LogSending(method, path, requestId);

        try
        {
            var response = await base.SendAsync(request, cancellationToken);
            var level = response.StatusCode >= HttpStatusCode.InternalServerError ? LogLevel.Error : LogLevel.Information;
            var status = (int)response.StatusCode;
            var elapsed = (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds;

            LogAnswered(level, method, path, status, elapsed, requestId);
            return response;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            LogCancelled(method, path, requestId);
            throw;
        }
        catch (Exception exception)
        {
            var errorType = exception.GetType().Name;
            LogUnreachable(method, path, errorType, requestId);
            throw;
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Sending {Method} {Path} [{RequestId}]")]
    private partial void LogSending(string method, string path, string requestId);

    [LoggerMessage(Message = "{Method} {Path} answered {StatusCode} in {Elapsed} ms [{RequestId}]")]
    private partial void LogAnswered(LogLevel level, string method, string path, int statusCode, long elapsed, string requestId);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Method} {Path} was cancelled or timed out [{RequestId}]")]
    private partial void LogCancelled(string method, string path, string requestId);

    [LoggerMessage(Level = LogLevel.Error, Message = "{Method} {Path} could not reach the server: {ErrorType} [{RequestId}]")]
    private partial void LogUnreachable(string method, string path, string errorType, string requestId);
}
