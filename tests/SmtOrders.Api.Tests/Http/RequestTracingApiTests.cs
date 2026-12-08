using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Core;
using Serilog.Events;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Http;

[TestClass]
[DoNotParallelize]
public sealed class RequestTracingApiTests(TestContext testContext) : IDisposable
{
    private const string Header = "X-Request-ID";

    private readonly CollectingSink sink = new();
    private readonly ApiFactory factory = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    public void Dispose() => factory.Dispose();

    private WebApplicationFactory<Program> Logged() =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddSingleton<ILogEventSink>(sink)));

    private List<LogEvent> EventsFor(string requestId) =>
        sink.Events
            .Where(entry => entry.Properties.TryGetValue("CorrelationId", out var value) && value is ScalarValue { Value: string id } && id == requestId)
            .ToList();

    private static string Source(LogEvent entry) => ((ScalarValue)entry.Properties["SourceContext"]).Value!.ToString()!;

    private static string RequestIdOf(HttpResponseMessage response) => Assert.ContainsSingle(response.Headers.GetValues(Header));

    [TestMethod]
    public async Task Request_CanBeFollowedFromEntryToExitByItsRequestId()
    {
        await using var logged = Logged();
        using var client = logged.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/orders/{Guid.CreateVersion7()}");
        request.Headers.Add(Header, "trace-me-123");

        using var response = await client.SendAsync(request, CancellationToken);

        Assert.AreEqual("trace-me-123", RequestIdOf(response));
        var events = EventsFor("trace-me-123");
        var messages = events.Select(entry => entry.MessageTemplate.Text).ToList();
        Assert.Contains("HTTP {Method} {Path} started", messages[0]);
        Assert.IsTrue(events.Any(entry => Source(entry).EndsWith("GetOrderByIdHandler", StringComparison.Ordinal) && entry.Level == LogEventLevel.Warning));
        Assert.Contains("responded {StatusCode}", messages[^1]);
        Assert.AreEqual(LogEventLevel.Warning, events[^1].Level);
    }

    [TestMethod]
    public async Task Request_WithoutARequestId_GetsOne()
    {
        using var client = factory.CreateClient();

        using var first = await client.GetAsync("/api/components", CancellationToken);
        using var second = await client.GetAsync("/api/components", CancellationToken);

        Assert.IsTrue(Guid.TryParseExact(RequestIdOf(first), "N", out _));
        Assert.AreNotEqual(RequestIdOf(first), RequestIdOf(second));
    }

    [TestMethod]
    [DataRow("has spaces")]
    [DataRow("quote\"and]bracket")]
    [DataRow("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public async Task Request_WithAnUnsafeRequestId_IsGivenANewOne(string requested)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/components");
        request.Headers.TryAddWithoutValidation(Header, requested);

        using var response = await client.SendAsync(request, CancellationToken);

        Assert.IsTrue(Guid.TryParseExact(RequestIdOf(response), "N", out _));
    }

    [TestMethod]
    public async Task Request_RejectedBeforeTheHandler_IsLoggedWithTheFieldNamesAndNoValues()
    {
        await using var logged = Logged();
        using var client = logged.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/components", new { description = "private-value", quantity = 0 }, CancellationToken);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        var events = EventsFor(RequestIdOf(response));
        var rejection = Assert.ContainsSingle(events.Where(entry => Source(entry).EndsWith("ModelValidationLogging", StringComparison.Ordinal)));
        Assert.AreEqual(LogEventLevel.Warning, rejection.Level);
        Assert.Contains("Quantity", rejection.RenderMessage(System.Globalization.CultureInfo.InvariantCulture));
        Assert.IsFalse(events.Any(entry => entry.RenderMessage(System.Globalization.CultureInfo.InvariantCulture).Contains("private-value", StringComparison.Ordinal)));
    }

    [TestMethod]
    [DataRow("http://evil.example.com", true)]
    [DataRow("https://localhost:5080", false)]
    public async Task Request_FromAnOriginThatIsNotAllowed_IsLogged(string origin, bool expected)
    {
        await using var logged = Logged();
        using var client = logged.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/components");
        request.Headers.Add("Origin", origin);

        using var response = await client.SendAsync(request, CancellationToken);

        var warnings = EventsFor(RequestIdOf(response)).Where(entry => Source(entry).EndsWith("CorsRejectionLogging", StringComparison.Ordinal));
        Assert.AreEqual(expected, warnings.Any());
    }

    private sealed class CollectingSink : ILogEventSink
    {
        private readonly List<LogEvent> events = [];

        public IReadOnlyList<LogEvent> Events
        {
            get
            {
                lock (events)
                {
                    return events.ToList();
                }
            }
        }

        public void Emit(LogEvent logEvent)
        {
            lock (events)
            {
                events.Add(logEvent);
            }
        }
    }
}
