using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Http;

[TestClass]
[DoNotParallelize]
public sealed class HealthApiTests(TestContext testContext) : IDisposable
{
    private readonly ApiFactory factory = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    public void Dispose() => factory.Dispose();

    [TestMethod]
    public async Task Live_Returns200AndHealthy()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health/live", CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("Healthy", await response.Content.ReadAsStringAsync(CancellationToken));
    }

    [TestMethod]
    public async Task Ready_WithAReachableDatabase_Returns200AndHealthy()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health/ready", CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("Healthy", await response.Content.ReadAsStringAsync(CancellationToken));
    }

    [TestMethod]
    public async Task Ready_WithAnUnhealthyDatabaseCheck_Returns503WithoutDetails()
    {
        using var failing = WithFailingDatabaseCheck();
        using var client = failing.CreateClient();

        using var response = await client.GetAsync("/health/ready", CancellationToken);

        Assert.AreEqual(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.AreEqual("Unhealthy", await response.Content.ReadAsStringAsync(CancellationToken));
    }

    [TestMethod]
    public async Task Live_StaysHealthyWhileTheDatabaseCheckFails()
    {
        using var failing = WithFailingDatabaseCheck();
        using var client = failing.CreateClient();

        using var response = await client.GetAsync("/health/live", CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task Health_IsNotPartOfTheOpenApiDocument()
    {
        using var client = factory.CreateClient();

        var document = await client.GetStringAsync("/openapi/v1.json", CancellationToken);

        Assert.DoesNotContain("/health", document);
    }

    private WebApplicationFactory<Program> WithFailingDatabaseCheck() =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Configure<HealthCheckServiceOptions>(options =>
            {
                options.Registrations.Clear();
                options.Registrations.Add(new HealthCheckRegistration("database", _ => new FailingCheck(), null, ["ready"]));
            })));

    private sealed class FailingCheck : IHealthCheck
    {
        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
            Task.FromResult(HealthCheckResult.Unhealthy("Server=secret;Password=secret"));
    }
}
