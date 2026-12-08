using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Tests.Support;

public abstract class HandlerTestBase(TestContext testContext) : IDisposable
{
    private ServiceProvider? provider;

    internal FakeApiServer Server { get; } = new();

    protected CancellationToken CancellationToken => testContext.CancellationToken;

    protected IReadOnlyList<FakeLogRecord> Warnings =>
        Provider.GetFakeLogCollector().GetSnapshot().Where(record => record.Level >= LogLevel.Warning && !record.Category!.EndsWith("RequestTracingHandler", StringComparison.Ordinal)).ToList();

    private ServiceProvider Provider => provider ??= new ServiceCollection().AddClientUnderTest(Server).BuildServiceProvider();

    public void Dispose()
    {
        provider?.Dispose();
        Server.Dispose();
        GC.SuppressFinalize(this);
    }

    protected THandler Handler<THandler>()
        where THandler : notnull =>
        Provider.GetRequiredService<THandler>();

    protected static T Success<T>(Result<T> result) =>
        result.Match(value => value, error => throw new AssertFailedException($"expected success but got {error}"));

    protected static TError Failure<T, TError>(Result<T> result)
        where TError : ResultError =>
        Assert.IsInstanceOfType<TError>(result.Match<ResultError>(_ => throw new AssertFailedException("expected a failure"), error => error));
}
