using Microsoft.Extensions.Logging;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Common.Handlers;

public static partial class ResultLogging
{
    public static Result<T> Logged<T>(this Result<T> result, ILogger logger, string operation)
    {
        if (result.Value is ResultError error)
        {
            LogFailed(logger, operation, error.GetType().Name, error.Title);
        }

        return result;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Operation} failed with {ErrorType}: {Title}")]
    private static partial void LogFailed(ILogger logger, string operation, string errorType, string title);
}
