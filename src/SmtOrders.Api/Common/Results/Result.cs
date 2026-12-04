namespace SmtOrders.Api.Common.Results;

public union Result<T>(T, ResultError)
{
    public TOut Match<TOut>(Func<T, TOut> onSuccess, Func<ResultError, TOut> onFailure) => Value switch
    {
        ResultError error => onFailure(error),
        T value => onSuccess(value),
        _ => throw new InvalidOperationException("The result holds neither a value nor an error."),
    };
}
