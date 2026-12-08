using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Orders;
using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using SmtOrders.Api.Features.Orders;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Http;

[TestClass]
[DoNotParallelize]
public sealed class CorsApiTests(TestContext testContext) : IDisposable
{
    private const string AllowedOrigin = "https://localhost:5080";

    private const string BlockedOrigin = "http://evil.example.com";

    private readonly ApiFactory factory = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    public void Dispose() => factory.Dispose();

    [TestMethod]
    public async Task Preflight_FromAllowedOrigin_IsAnsweredWithTheAllowedMethodsAndHeaders()
    {
        using var client = factory.CreateClient();
        using var request = Preflight(AllowedOrigin, "POST");

        using var response = await client.SendAsync(request, CancellationToken);

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        Assert.AreEqual(AllowedOrigin, Header(response, "Access-Control-Allow-Origin"));
        var methods = Header(response, "Access-Control-Allow-Methods");
        Assert.Contains("POST", methods);
        Assert.Contains("PUT", methods);
        Assert.Contains("DELETE", methods);
        Assert.Contains("GET", methods);
        Assert.Contains("Content-Type", Header(response, "Access-Control-Allow-Headers"), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("X-Request-ID", Header(response, "Access-Control-Allow-Headers"), StringComparison.OrdinalIgnoreCase);
        Assert.AreEqual("600", Header(response, "Access-Control-Max-Age"));
    }

    [TestMethod]
    public async Task Preflight_FromAnotherOrigin_GetsNoCorsHeaders()
    {
        using var client = factory.CreateClient();
        using var request = Preflight(BlockedOrigin, "POST");

        using var response = await client.SendAsync(request, CancellationToken);

        Assert.IsFalse(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [TestMethod]
    public async Task Preflight_ForAMethodThePolicyDoesNotAllow_DoesNotListItAsAllowed()
    {
        using var client = factory.CreateClient();
        using var request = Preflight(AllowedOrigin, "PATCH");

        using var response = await client.SendAsync(request, CancellationToken);

        Assert.DoesNotContain("PATCH", Header(response, "Access-Control-Allow-Methods"));
    }

    [TestMethod]
    public async Task Get_FromAllowedOrigin_CarriesTheAllowOriginHeader()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/components");
        request.Headers.Add("Origin", AllowedOrigin);

        using var response = await client.SendAsync(request, CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(AllowedOrigin, Header(response, "Access-Control-Allow-Origin"));
    }

    [TestMethod]
    public async Task Get_FromAnotherOrigin_CarriesNoAllowOriginHeader()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/components");
        request.Headers.Add("Origin", BlockedOrigin);

        using var response = await client.SendAsync(request, CancellationToken);

        Assert.IsFalse(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [TestMethod]
    public async Task Post_FromAllowedOrigin_ExposesTheLocationHeader()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/components")
        {
            Content = JsonContent.Create(new { description = "Resistor", quantity = 5 }),
        };
        request.Headers.Add("Origin", AllowedOrigin);

        using var response = await client.SendAsync(request, CancellationToken);

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        Assert.Contains("Location", Header(response, "Access-Control-Expose-Headers"));
    }

    [TestMethod]
    public async Task NotFound_FromAllowedOrigin_StillCarriesTheAllowOriginHeader()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/components/{Guid.CreateVersion7()}");
        request.Headers.Add("Origin", AllowedOrigin);

        using var response = await client.SendAsync(request, CancellationToken);

        response.AssertProblem(HttpStatusCode.NotFound);
        Assert.AreEqual(AllowedOrigin, Header(response, "Access-Control-Allow-Origin"));
    }

    [TestMethod]
    public async Task ServerError_FromAllowedOrigin_StillCarriesTheAllowOriginHeader()
    {
        var failing = Substitute.For<IOrderRepository>();
        failing.GetPageAsync(Arg.Any<OrderQuery>(), Arg.Any<CancellationToken>())
            .Returns<PagedResponse<OrderResponse>>(_ => throw new InvalidOperationException("boom"));
        using var failingFactory = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IOrderRepository>();
            services.AddScoped(_ => failing);
        }));
        using var client = failingFactory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/orders");
        request.Headers.Add("Origin", AllowedOrigin);

        using var response = await client.SendAsync(request, CancellationToken);

        response.AssertProblem(HttpStatusCode.InternalServerError);
        Assert.AreEqual(AllowedOrigin, Header(response, "Access-Control-Allow-Origin"));
    }

    private static HttpRequestMessage Preflight(string origin, string method)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/components");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", method);
        request.Headers.Add("Access-Control-Request-Headers", "content-type");
        return request;
    }

    private static string Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : string.Empty;
}
