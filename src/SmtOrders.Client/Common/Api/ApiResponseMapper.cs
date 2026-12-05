using System.Net;
using System.Text.Json;
using Refit;
using SmtOrders.Client.Common.Results;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Common.Api;

internal static class ApiResponseMapper
{
    private const string Unreachable = "The server cannot be reached. Check that the API is running and try again.";

    public static async Task<Result<T>> ToResultAsync<T>(this Task<IApiResponse<T>> call)
    {
        using var response = await call;

        if (response is { IsSuccessful: true, Content: { } content })
        {
            return content;
        }

        ResultError failure = response.IsSuccessful
            ? new UnexpectedError("The server returned an empty response.")
            : await FailureOfAsync(response.Error);

        return failure;
    }

    public static async Task<Result<Unit>> ToResultAsync(this Task<IApiResponse> call)
    {
        using var response = await call;

        if (response.IsSuccessful)
        {
            return Unit.Value;
        }

        ResultError failure = await FailureOfAsync(response.Error);
        return failure;
    }

    private static async Task<ResultError> FailureOfAsync(ApiExceptionBase? error)
    {
        if (error is not ApiException exception)
        {
            return new UnavailableError(Unreachable);
        }

        var problem = await ReadProblemAsync(exception);

        return exception.StatusCode switch
        {
            HttpStatusCode.BadRequest => ValidationFailure(problem),
            HttpStatusCode.NotFound => new NotFoundError(problem?.Title ?? "The item was not found."),
            HttpStatusCode.Conflict => new ConflictError(problem?.Title ?? "The request conflicts with the current data.", problem?.Reasons ?? []),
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

    private static async Task<ApiProblem?> ReadProblemAsync(ApiException exception)
    {
        if (!exception.HasContent)
        {
            return null;
        }

        try
        {
            return await exception.GetContentAsAsync<ApiProblem>();
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
