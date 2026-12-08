using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SmtOrders.Client.Common.Api;
using SmtOrders.Client.Common.Auth;
using SmtOrders.Client.Common.Results;
using SmtOrders.Client.Features.Components;
using SmtOrders.Client.Tests.Support;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Tests.Common;

[TestClass]
public sealed class AuthenticationTests(TestContext testContext)
{
    private CancellationToken CancellationToken => testContext.CancellationToken;

    private async Task<ResultError?> ListComponentsAsync(FakeApiServer server)
    {
        await using var provider = new ServiceCollection().AddClientUnderTest(server).BuildServiceProvider();
        var result = await provider.GetRequiredService<GetComponentsHandler>().HandleAsync(new ListRequest(1, 5), null, CancellationToken);
        return result.Value as ResultError;
    }

    [TestMethod]
    public async Task ApiCalls_CarryTheAccessToken()
    {
        using var server = new FakeApiServer();
        server.Respond(HttpMethod.Get, "/api/components", HttpStatusCode.OK, Json.List());

        await ListComponentsAsync(server);

        Assert.AreEqual($"Bearer {FakeTokenProvider.Token}", Assert.ContainsSingle(server.Requests).Authorization);
    }

    [TestMethod]
    [DataRow(HttpStatusCode.Unauthorized, "Sign in again")]
    [DataRow(HttpStatusCode.Forbidden, "does not have access")]
    public async Task RefusedCalls_BecomeAnAccessError(HttpStatusCode status, string explanation)
    {
        using var server = new FakeApiServer();
        server.Respond(HttpMethod.Get, "/api/components", status);

        var error = await ListComponentsAsync(server);

        Assert.Contains(explanation, Assert.IsInstanceOfType<AccessError>(error).Title);
    }

    [TestMethod]
    public void MissingSettings_AreReportedAtStartup()
    {
        var services = new ServiceCollection();
        services.AddClientAuthentication(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        using var provider = services.BuildServiceProvider();

        var failure = Assert.ThrowsExactly<OptionsValidationException>(() => provider.GetRequiredService<IOptions<Auth0ClientOptions>>().Value);

        Assert.HasCount(3, failure.Failures);
    }
}
