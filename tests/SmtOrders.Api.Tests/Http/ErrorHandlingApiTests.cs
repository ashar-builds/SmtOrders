using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Orders;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using SmtOrders.Api.Features.Orders;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Http;

[TestClass]
[DoNotParallelize]
public sealed class ErrorHandlingApiTests(TestContext testContext) : IDisposable
{
    private readonly ApiFactory factory = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    public void Dispose() => factory.Dispose();

    [TestMethod]
    public async Task UnknownRoute_Returns404Problem()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/does-not-exist", CancellationToken);

        response.AssertProblem(HttpStatusCode.NotFound);
    }

    [TestMethod]
    public async Task UnsupportedMethod_Returns405()
    {
        using var client = factory.CreateClient();

        using var response = await client.PatchAsync("/api/orders", new StringContent("{}", Encoding.UTF8, "application/json"), CancellationToken);

        Assert.AreEqual(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    [TestMethod]
    public async Task MalformedJson_Returns400Problem()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostRawJsonAsync("/api/orders", "{ not json", CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
    }

    [TestMethod]
    public async Task EmptyBody_Returns400Problem()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostRawJsonAsync("/api/orders", string.Empty, CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
    }

    [TestMethod]
    public async Task UnsupportedMediaType_Returns415()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsync("/api/orders", new StringContent("description=x", Encoding.UTF8, "text/plain"), CancellationToken);

        Assert.AreEqual(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
    }

    [TestMethod]
    public async Task UnhandledException_Returns500ProblemWithoutLeakingDetails()
    {
        var failing = Substitute.For<IOrderRepository>();
        failing.GetPageAsync(Arg.Any<OrderQuery>(), Arg.Any<CancellationToken>())
            .Returns<PagedResponse<OrderResponse>>(_ => throw new InvalidOperationException("secret connection string"));
        using var failingFactory = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IOrderRepository>();
            services.AddScoped(_ => failing);
        }));
        using var client = failingFactory.CreateClient();

        using var response = await client.GetAsync("/api/orders", CancellationToken);

        response.AssertProblem(HttpStatusCode.InternalServerError);
        var body = await response.Content.ReadAsStringAsync(CancellationToken);
        Assert.DoesNotContain("secret", body);
        Assert.DoesNotContain("InvalidOperationException", body);
        Assert.DoesNotContain("   at ", body);
        var json = await response.ReadJsonAsync(CancellationToken);
        Assert.AreEqual("An unexpected error occurred.", json.GetProperty("title").GetString());
        Assert.AreEqual(500, json.GetProperty("status").GetInt32());
    }
}
