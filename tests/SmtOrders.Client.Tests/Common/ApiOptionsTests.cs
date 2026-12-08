using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SmtOrders.Client.Common.Api;
using SmtOrders.Client.Common.Options;
using SmtOrders.Client.Features.Components;
using SmtOrders.Client.Tests.Support;

namespace SmtOrders.Client.Tests.Common;

[TestClass]
public sealed class ApiOptionsTests(TestContext testContext)
{
    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public void Value_WithABaseAddress_BindsFromConfiguration()
    {
        using var provider = BuildProvider("https://localhost:5070");

        Assert.AreEqual("https://localhost:5070", provider.GetRequiredService<IOptions<ApiOptions>>().Value.BaseAddress);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("not a url")]
    [DataRow("localhost:5070")]
    public void Value_WithAMissingOrInvalidBaseAddress_ThrowsValidationException(string? baseAddress)
    {
        using var provider = BuildProvider(baseAddress);

        Assert.ThrowsExactly<OptionsValidationException>(() => provider.GetRequiredService<IOptions<ApiOptions>>().Value);
    }

    [TestMethod]
    public async Task ValidateAsync_WithoutABaseAddress_FailsLikeStartupDoes()
    {
        using var provider = BuildProvider(null);

        await Assert.ThrowsExactlyAsync<OptionsValidationException>(() =>
            provider.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(CancellationToken));
    }

    [TestMethod]
    public async Task ValidateAsync_WithABaseAddress_Succeeds()
    {
        using var provider = BuildProvider("https://localhost:5070");

        await provider.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(CancellationToken);
    }

    [TestMethod]
    public async Task AddApiClients_SendsRequestsToTheConfiguredBaseAddress()
    {
        using var server = new FakeApiServer().Respond(HttpMethod.Get, "/api/components", HttpStatusCode.OK, Json.List());
        using var provider = new ServiceCollection().AddClientUnderTest(server).BuildServiceProvider();

        await provider.GetRequiredService<IComponentsApi>().GetComponentsAsync(1, 20, null, null, null, null, CancellationToken);

        Assert.AreEqual(ClientServices.BaseAddress, Assert.ContainsSingle(server.Requests).Origin);
    }

    [TestMethod]
    public void AddApiClients_WithoutABaseAddress_FailsWhenTheClientIsResolved()
    {
        var services = new ServiceCollection();
        services.AddApiOptions(new ConfigurationBuilder().Build());
        services.AddApiClients();
        services.AddSingleton<Microsoft.AspNetCore.Components.WebAssembly.Authentication.IAccessTokenProvider>(new SmtOrders.Client.Tests.Support.FakeTokenProvider());
        using var provider = services.BuildServiceProvider();

        Assert.ThrowsExactly<OptionsValidationException>(() => provider.GetRequiredService<IComponentsApi>());
    }

    private static ServiceProvider BuildProvider(string? baseAddress)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [$"{ApiOptions.SectionName}:{nameof(ApiOptions.BaseAddress)}"] = baseAddress })
            .Build();

        var services = new ServiceCollection();
        services.AddApiOptions(configuration);
        return services.BuildServiceProvider();
    }
}
