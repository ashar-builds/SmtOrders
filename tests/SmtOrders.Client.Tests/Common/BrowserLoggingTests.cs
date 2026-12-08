using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SmtOrders.Client.Common.Logging;
using SmtOrders.Client.Features.Components;
using SmtOrders.Client.Tests.Support;

namespace SmtOrders.Client.Tests.Common;

[TestClass]
public sealed class BrowserLoggingTests
{
    private readonly List<string> reports = [];

    private readonly List<string> fatalReports = [];

    private ILogger Logger()
    {
        using var provider = new RedactedErrorLoggerProvider(reports.Add, fatalReports.Add);
        return provider.CreateLogger("Renderer");
    }

    private static InvalidOperationException Thrown()
    {
        try
        {
            try
            {
                throw new ArgumentException("secret-inner https://api.example/orders/42");
            }
            catch (ArgumentException inner)
            {
                throw new InvalidOperationException("secret-outer typed by the user", inner);
            }
        }
        catch (InvalidOperationException outer)
        {
            return outer;
        }
    }

    [TestMethod]
    [DataRow(LogLevel.Error)]
    [DataRow(LogLevel.Critical)]
    public void Errors_ReportTheTypesAndStackTraceWithoutAnyMessageOrValue(LogLevel level)
    {
        var failure = Thrown();

        Logger().Log(level, new EventId(100), "secret-state", failure, (state, error) => $"{state} {error!.Message}");

        var written = Assert.ContainsSingle(level == LogLevel.Critical ? fatalReports : reports);
        Assert.IsEmpty(level == LogLevel.Critical ? reports : fatalReports);
        Assert.DoesNotContain('\n', written);
        StringAssert.Contains(written, $"{level}: Renderer[100]");
        StringAssert.Contains(written, typeof(InvalidOperationException).FullName);
        StringAssert.Contains(written, typeof(ArgumentException).FullName);
        StringAssert.Contains(written, nameof(Thrown));
        Assert.DoesNotContain("secret", written);
        Assert.DoesNotContain("api.example", written);
    }

    [TestMethod]
    public void Errors_KeepAWellFormedRequestIdAndNoOtherValue()
    {
        var requestId = Guid.CreateVersion7().ToString("N");
        IReadOnlyList<KeyValuePair<string, object?>> values = [new("Path", "secret-path"), new("RequestId", requestId)];

        Logger().Log(LogLevel.Error, new EventId(1), values, null, (_, _) => "secret-message");

        var written = Assert.ContainsSingle(reports);
        Assert.Contains($"RequestId={requestId}", written);
        Assert.DoesNotContain("secret", written);
    }

    [TestMethod]
    public void Errors_DropARequestIdThatIsNotInTheExpectedFormat()
    {
        IReadOnlyList<KeyValuePair<string, object?>> values = [new("RequestId", "secret typed by someone")];

        Logger().Log(LogLevel.Error, new EventId(1), values, null, (_, _) => string.Empty);

        Assert.DoesNotContain("secret", Assert.ContainsSingle(reports));
    }

    [TestMethod]
    [DataRow(LogLevel.Trace)]
    [DataRow(LogLevel.Debug)]
    [DataRow(LogLevel.Information)]
    [DataRow(LogLevel.Warning)]
    public void LowerLevels_WriteNothing(LogLevel level)
    {
        var logger = Logger();

        logger.Log(level, new EventId(1), "secret-state", null, (state, _) => state);

        Assert.IsFalse(logger.IsEnabled(level));
        Assert.IsEmpty(reports);
        Assert.IsEmpty(fatalReports);
    }

    [TestMethod]
    public async Task ApiRequests_AreNotLogged()
    {
        using var server = new FakeApiServer();
        server.Respond(HttpMethod.Get, "/api/components", HttpStatusCode.OK, Json.List());
        var services = new ServiceCollection().AddClientUnderTest(server);
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace));
        await using var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<GetComponentsHandler>().HandleAsync(new SmtOrders.Client.Common.Api.ListRequest(1, 5), null, CancellationToken.None);

        var categories = provider.GetFakeLogCollector().GetSnapshot().Select(record => record.Category ?? string.Empty);
        Assert.IsFalse(categories.Any(category => category.StartsWith("System.Net.Http", StringComparison.Ordinal)));
        Assert.ContainsSingle(server.Requests);
    }
}
