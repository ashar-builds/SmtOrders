using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Options;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Http;

[TestClass]
[DoNotParallelize]
public sealed class AuthenticationApiTests(TestContext testContext) : IDisposable
{
    private readonly ApiFactory factory = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    public void Dispose() => factory.Dispose();

    private HttpClient ClientWith(AuthenticationHeaderValue? authorization)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = authorization;
        return client;
    }

    [TestMethod]
    [DataRow("GET", "/api/orders")]
    [DataRow("GET", "/api/boards")]
    [DataRow("POST", "/api/components")]
    [DataRow("DELETE", "/api/orders/01a24f93-dc8d-7cd4-a0f4-0f5dffd8c1f9")]
    public async Task WithoutSigningIn_TheApiAnswers401(string method, string path)
    {
        using var client = ClientWith(null);
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        using var response = await client.SendAsync(request, CancellationToken);

        response.AssertProblem(HttpStatusCode.Unauthorized);
    }

    [TestMethod]
    public async Task SignedInWithoutThePermission_TheApiAnswers403()
    {
        using var client = ClientWith(new AuthenticationHeaderValue("Test", "read:something-else"));

        using var response = await client.GetAsync("/api/orders", CancellationToken);

        response.AssertProblem(HttpStatusCode.Forbidden);
    }

    [TestMethod]
    [DataRow("/health/live")]
    [DataRow("/health/ready")]
    public async Task HealthChecks_NeedNoSignIn(string path)
    {
        using var client = ClientWith(null);

        using var response = await client.GetAsync(path, CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task A401_StillCarriesTheCorsHeaderSoTheBrowserCanReadIt()
    {
        using var client = ClientWith(null);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/orders");
        request.Headers.Add("Origin", "https://localhost:5080");

        using var response = await client.SendAsync(request, CancellationToken);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.IsTrue(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [TestMethod]
    [DataRow("Auth0:Domain", "")]
    [DataRow("Auth0:Domain", "https://tenant.auth0.com")]
    [DataRow("Auth0:Audience", "")]
    public void MissingOrMalformedSettings_StopTheApiFromStarting(string key, string value)
    {
        using var broken = factory.WithWebHostBuilder(builder => builder.UseSetting(key, value));

        var failure = Assert.Throws<Exception>(() => broken.CreateClient());

        var causes = failure is AggregateException many ? many.InnerExceptions : [failure];
        Assert.IsTrue(causes.All(cause => cause is OptionsValidationException), failure.ToString());
        Assert.Contains(key["Auth0:".Length..], failure.Message);
    }
}
