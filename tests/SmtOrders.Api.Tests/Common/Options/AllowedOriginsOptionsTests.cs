using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Options;

namespace SmtOrders.Api.Tests.Common.Options;

[TestClass]
public sealed class AllowedOriginsOptionsTests(TestContext testContext)
{
    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public void Value_WithOrigins_BindsEveryOriginFromConfiguration()
    {
        using var provider = BuildProvider("https://localhost:5080", "https://app.example.com");

        var options = provider.GetRequiredService<IOptions<AllowedOriginsOptions>>().Value;

        CollectionAssert.AreEqual(new[] { "https://localhost:5080", "https://app.example.com" }, options.AllowedOrigins);
    }

    [TestMethod]
    public void Value_WithOriginInAnyCasing_IsValid()
    {
        using var provider = BuildProvider("https://localhost:5080");

        Assert.HasCount(1, provider.GetRequiredService<IOptions<AllowedOriginsOptions>>().Value.AllowedOrigins);
    }

    [TestMethod]
    public void Value_WithNoOrigins_ThrowsValidationException()
    {
        using var provider = BuildProvider();

        Assert.ThrowsExactly<OptionsValidationException>(() => provider.GetRequiredService<IOptions<AllowedOriginsOptions>>().Value);
    }

    [TestMethod]
    [DataRow("localhost:5080")]
    [DataRow("https://localhost:5080/")]
    [DataRow("https://localhost:5080/app")]
    [DataRow("ftp://localhost:5080")]
    [DataRow("*")]
    [DataRow("")]
    public void Value_WithMalformedOrigin_ThrowsValidationExceptionNamingTheOrigin(string origin)
    {
        using var provider = BuildProvider("https://localhost:5080", origin);

        var failure = Assert.ThrowsExactly<OptionsValidationException>(() => provider.GetRequiredService<IOptions<AllowedOriginsOptions>>().Value);

        Assert.Contains($"'{origin}' is not an origin", failure.Message);
    }

    [TestMethod]
    public async Task StartAsync_WithNoOrigins_FailsAtStartup()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Services.AddClientCors(builder.Configuration);
        using var host = builder.Build();

        await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => host.StartAsync(CancellationToken));
    }

    private static ServiceProvider BuildProvider(params string[] origins)
    {
        var values = origins
            .Select((origin, index) => KeyValuePair.Create<string, string?>($"{AllowedOriginsOptions.SectionName}:{nameof(AllowedOriginsOptions.AllowedOrigins)}:{index}", origin))
            .ToList();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();

        var services = new ServiceCollection();
        services.AddClientCors(configuration);
        return services.BuildServiceProvider();
    }
}
