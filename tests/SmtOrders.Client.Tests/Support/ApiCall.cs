using Refit;
using SmtOrders.Client.Common.Api;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Tests.Support;

internal static class ApiCall
{
    public static Task<Result<T>> Of<T>(Task<IApiResponse<T>> call) => call.ToResultAsync();

    public static Task<Result<Unit>> Of(Task<IApiResponse> call) => call.ToResultAsync();
}
