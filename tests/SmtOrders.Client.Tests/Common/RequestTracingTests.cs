using SmtOrders.Client.Common.Api;
using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using SmtOrders.Client.Features.Components;
using SmtOrders.Client.Tests.Support;

namespace SmtOrders.Client.Tests.Common;

[TestClass]
public sealed class RequestTracingTests(TestContext testContext)
{
    private CancellationToken CancellationToken => testContext.CancellationToken;

    private static ServiceProvider Client(FakeApiServer server)
    {
        var services = new ServiceCollection().AddClientUnderTest(server);
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace));
        return services.BuildServiceProvider();
    }

    private static List<FakeLogRecord> TraceRecords(ServiceProvider provider) =>
        provider.GetFakeLogCollector().GetSnapshot()
            .Where(record => record.Category!.EndsWith("RequestTracingHandler", StringComparison.Ordinal))
            .ToList();

    [TestMethod]
    public async Task EachCall_SendsItsOwnRequestIdAndLogsIt()
    {
        using var server = new FakeApiServer();
        server.Respond(HttpMethod.Get, "/api/components", HttpStatusCode.OK, Json.List());
        await using var provider = Client(server);

        await provider.GetRequiredService<GetComponentsHandler>().HandleAsync(new ListRequest(1, 5), null, CancellationToken);
        await provider.GetRequiredService<GetComponentsHandler>().HandleAsync(new ListRequest(1, 5), null, CancellationToken);

        var sent = server.Requests.Select(request => request.RequestId).ToList();
        Assert.IsTrue(sent.All(id => Guid.TryParseExact(id, "N", out _)));
        Assert.AreNotEqual(sent[0], sent[1]);
        var records = TraceRecords(provider);
        Assert.HasCount(2, records.Where(record => record.Message.Contains(sent[0]!, StringComparison.Ordinal)));
        Assert.AreEqual(LogLevel.Information, records[1].Level);
        Assert.Contains("GET /api/components answered 200", records[1].Message);
    }

    [TestMethod]
    public async Task ServerFailure_IsAnError()
    {
        using var server = new FakeApiServer();
        server.Respond(HttpMethod.Get, "/api/components", HttpStatusCode.InternalServerError);
        await using var provider = Client(server);

        await provider.GetRequiredService<GetComponentsHandler>().HandleAsync(new ListRequest(1, 5), null, CancellationToken);

        Assert.AreEqual(LogLevel.Error, TraceRecords(provider)[^1].Level);
    }

    [TestMethod]
    public async Task UnreachableServer_IsAnErrorWithoutTheExceptionMessage()
    {
        using var server = new FakeApiServer();
        server.Fail(HttpMethod.Get, "/api/components", new HttpRequestException("secret-host refused the connection"));
        await using var provider = Client(server);

        await provider.GetRequiredService<GetComponentsHandler>().HandleAsync(new ListRequest(1, 5), null, CancellationToken);

        var error = TraceRecords(provider)[^1];
        Assert.AreEqual(LogLevel.Error, error.Level);
        Assert.IsInstanceOfType<HttpRequestException>(error.Exception);
        Assert.DoesNotContain("secret-host", error.Message);
    }
}
