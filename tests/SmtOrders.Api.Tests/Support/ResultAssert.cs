using SmtOrders.Api.Common.Results;

namespace SmtOrders.Api.Tests.Support;

internal static class ResultAssert
{
    public static T Succeeded<T>(Result<T> result) =>
        result.Match(value => value, error => throw new AssertFailedException($"Expected a success but received {error}"));

    public static TError Failed<T, TError>(Result<T> result) where TError : ResultError =>
        result.Match<TError>(
            value => throw new AssertFailedException($"Expected a failure but received {value}"),
            error => Assert.IsInstanceOfType<TError>(error));
}
