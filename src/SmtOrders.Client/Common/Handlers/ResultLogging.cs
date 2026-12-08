using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Common.Handlers;

public static partial class ResultLogging
{
    public static Result<T> Logged<T>(this Result<T> result, ILogger logger, string operation)
    {
        if (result.Value is ResultError error)
        {
            var errorType = error.GetType().Name;
            LogFailed(logger, operation, errorType, error.Title);
        }
        else
        {
            LogSucceeded(logger, operation);
        }

        return result;
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "{Operation} succeeded")]
    private static partial void LogSucceeded(ILogger logger, string operation);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Operation} failed with {ErrorType}: {Title}")]
    private static partial void LogFailed(ILogger logger, string operation, string errorType, string title);
}
