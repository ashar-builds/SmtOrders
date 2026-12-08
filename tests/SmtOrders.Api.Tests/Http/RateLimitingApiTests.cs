using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Http;

[TestClass]
[DoNotParallelize]
public sealed class RateLimitingApiTests(TestContext testContext) : IDisposable
{
    private readonly ApiFactory factory = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    public void Dispose() => factory.Dispose();

    private WebApplicationFactory<Program> Limited(int permits) =>
        factory.WithWebHostBuilder(builder => builder.UseSetting("RateLimiting:PermitsPerMinute", permits.ToString(System.Globalization.CultureInfo.InvariantCulture)));

    [TestMethod]
    public async Task RequestsBeyondTheLimit_GetA429ProblemWithRetryAfter()
    {
        await using var limited = Limited(2);
        using var client = limited.CreateClient();
        using var first = await client.GetAsync("/api/components", CancellationToken);
        using var second = await client.GetAsync("/api/components", CancellationToken);

        using var third = await client.GetAsync("/api/components", CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, second.StatusCode);
        third.AssertProblem(HttpStatusCode.TooManyRequests);
        Assert.IsGreaterThan(0, third.Headers.RetryAfter!.Delta!.Value.TotalSeconds);
    }

    [TestMethod]
    public async Task HealthChecks_AreNotLimited()
    {
        await using var limited = Limited(1);
        using var client = limited.CreateClient();

        for (var attempt = 0; attempt < 3; attempt++)
        {
            using var response = await client.GetAsync("/health/live", CancellationToken);
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        }
    }
}
