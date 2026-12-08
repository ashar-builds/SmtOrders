namespace SmtOrders.Client.Common.Logging;

internal static partial class ClientLog
{
    [LoggerMessage(Level = LogLevel.Information, Message = "The client started in the {Environment} environment")]
    public static partial void Started(this ILogger logger, string environment);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Loading the list")]
    public static partial void ListLoading(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Debug, Message = "The list is showing {Count} items")]
    public static partial void ListLoaded(this ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Debug, Message = "The list is showing a {ErrorType} problem")]
    public static partial void ListFailed(this ILogger logger, string errorType);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Loading was cancelled because the page was closed")]
    public static partial void ListCancelled(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Debug, Message = "The form was opened to {Mode}")]
    public static partial void FormOpened(this ILogger logger, string mode);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Save ignored because the form is closed or already saving")]
    public static partial void SaveIgnored(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Saving the form")]
    public static partial void Saving(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "The form was saved")]
    public static partial void Saved(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "The form was not saved: {ErrorType}")]
    public static partial void NotSaved(this ILogger logger, string errorType);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Delete ignored because the dialog is closed or already deleting")]
    public static partial void DeleteIgnored(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Delete confirmed")]
    public static partial void DeleteConfirmed(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "The item was deleted")]
    public static partial void Deleted(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "The item was not deleted: {ErrorType}")]
    public static partial void NotDeleted(this ILogger logger, string errorType);

    [LoggerMessage(Level = LogLevel.Debug, Message = "The work was cancelled because the dialog was closed")]
    public static partial void DialogCancelled(this ILogger logger);
}
