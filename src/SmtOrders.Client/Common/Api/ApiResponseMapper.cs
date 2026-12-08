using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Refit;
using SmtOrders.Client.Common.Results;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Common.Api;

internal static partial class ApiResponseMapper
{
    private const string Unreachable = "The server cannot be reached. Check that the API is running and try again.";

    public static async Task<Result<T>> ToResultAsync<T>(this Task<IApiResponse<T>> call, ILogger? logger = null)
    {
        using var response = await call;

        if (response is { IsSuccessful: true, Content: { } content })
        {
            return content;
        }

        ResultError failure = response.IsSuccessful
            ? new UnexpectedError("The server returned an empty response.")
            : await FailureOfAsync(response.Error, logger);

        return failure;
    }

    public static async Task<Result<Unit>> ToResultAsync(this Task<IApiResponse> call, ILogger? logger = null)
    {
        using var response = await call;

        if (response.IsSuccessful)
        {
            return Unit.Value;
        }

        ResultError failure = await FailureOfAsync(response.Error, logger);
        return failure;
    }

    private static async Task<ResultError> FailureOfAsync(ApiExceptionBase? error, ILogger? logger)
    {
        if (error is not ApiException exception)
        {
            return new UnavailableError(Unreachable);
        }

        if ((int)exception.StatusCode is >= 200 and < 300)
        {
            var cause = exception.InnerException ?? exception;
            LogUnreadableResponse(logger ?? NullLogger.Instance, cause, (int)exception.StatusCode);
        }

        var problem = await ReadProblemAsync(exception, logger ?? NullLogger.Instance);

        return exception.StatusCode switch
        {
            HttpStatusCode.BadRequest => ValidationFailure(problem),
            HttpStatusCode.NotFound => new NotFoundError(problem?.Title ?? "The item was not found."),
            HttpStatusCode.Conflict => new ConflictError(problem?.Title ?? "The request conflicts with the current data.", problem?.Reasons ?? []),
            HttpStatusCode.Unauthorized => new AccessError("Your session has ended. Sign in again."),
            HttpStatusCode.Forbidden => new AccessError("Your account does not have access to SMT Orders."),
            HttpStatusCode.TooManyRequests => new ThrottledError(problem?.Title ?? "Too many requests. Wait a moment and try again."),
            _ => new UnexpectedError("The server could not complete the request. Try again later."),
        };
    }

    private static ResultError ValidationFailure(ApiProblem? problem)
    {
        var title = problem?.Title ?? "The request was rejected.";

        if (problem?.Errors is { Count: > 0 } errors)
        {
            return new FieldValidationError(title, errors);
        }

        return new ValidationError(title, problem?.Reasons ?? []);
    }

    private static async Task<ApiProblem?> ReadProblemAsync(ApiException exception, ILogger logger)
    {
        var status = (int)exception.StatusCode;

        if (!exception.HasContent)
        {
            LogNoDetails(logger, status);
            return null;
        }

        try
        {
            LogReadingDetails(logger, status);
            return await exception.GetContentAsAsync<ApiProblem>();
        }
        catch (JsonException failure)
        {
            LogUnreadableDetails(logger, failure, status);
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "The {StatusCode} response carries no details")]
    private static partial void LogNoDetails(ILogger logger, int statusCode);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Reading the details of the {StatusCode} response")]
    private static partial void LogReadingDetails(ILogger logger, int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The details of the {StatusCode} response could not be read")]
    private static partial void LogUnreadableDetails(ILogger logger, Exception exception, int statusCode);

    [LoggerMessage(Level = LogLevel.Error, Message = "The successful {StatusCode} response could not be read")]
    private static partial void LogUnreadableResponse(ILogger logger, Exception exception, int statusCode);
}
