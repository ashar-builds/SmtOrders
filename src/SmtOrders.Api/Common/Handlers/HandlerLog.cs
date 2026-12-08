namespace SmtOrders.Api.Common.Handlers;

internal static partial class HandlerLog
{
    [LoggerMessage(Level = LogLevel.Debug, Message = "{Operation} started")]
    public static partial void Started(this ILogger logger, string operation);

    [LoggerMessage(Level = LogLevel.Debug, Message = "{Operation}: saving to the database")]
    public static partial void Saving(this ILogger logger, string operation);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Operation} rejected because the input is invalid: {Reasons}")]
    public static partial void InvalidInput(this ILogger logger, string operation, IReadOnlyList<string> reasons);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Operation} rejected because {EntityId} was not found")]
    public static partial void NotFound(this ILogger logger, string operation, Guid entityId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Operation} rejected because selected ids were not found: {MissingIds}")]
    public static partial void MissingSelection(this ILogger logger, string operation, IReadOnlyList<Guid> missingIds);
}
