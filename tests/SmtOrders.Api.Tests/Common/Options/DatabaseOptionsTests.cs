using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SmtOrders.Api.Common.Options;
using SmtOrders.Api.Common.Persistence;

namespace SmtOrders.Api.Tests.Common.Options;

[TestClass]
public sealed class DatabaseOptionsTests(TestContext testContext)
{
    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public void Value_WithConnectionString_BindsFromConfiguration()
    {
        using var provider = BuildProvider("Server=.;Database=Test");

        var options = provider.GetRequiredService<IOptions<DatabaseOptions>>().Value;

        Assert.AreEqual("Server=.;Database=Test", options.ConnectionString);
    }

    [TestMethod]
    public void Value_WithoutMigrateOnStartup_DefaultsToTrue()
    {
        using var provider = BuildProvider("Server=.;Database=Test");

        Assert.IsTrue(provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.MigrateOnStartup);
    }

    [TestMethod]
    public void Value_WithMigrateOnStartupSetToFalse_BindsFalse()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:ConnectionString"] = "Server=.;Database=Test",
                ["Database:MigrateOnStartup"] = "false",
            })
            .Build();
        var services = new ServiceCollection();
        services.AddPersistence(configuration);
        using var provider = services.BuildServiceProvider();

        Assert.IsFalse(provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.MigrateOnStartup);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(null)]
    public void Value_WithMissingConnectionString_ThrowsValidationException(string? connectionString)
    {
        using var provider = BuildProvider(connectionString);

        Assert.ThrowsExactly<OptionsValidationException>(() => provider.GetRequiredService<IOptions<DatabaseOptions>>().Value);
    }

    [TestMethod]
    public async Task StartAsync_WithMissingConnectionString_FailsAtStartup()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Services.AddPersistence(builder.Configuration);
        using var host = builder.Build();

        await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => host.StartAsync(CancellationToken));
    }

    private static ServiceProvider BuildProvider(string? connectionString)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{DatabaseOptions.SectionName}:{nameof(DatabaseOptions.ConnectionString)}"] = connectionString,
            })
            .Build();

        var services = new ServiceCollection();
        services.AddPersistence(configuration);
        return services.BuildServiceProvider();
    }
}
