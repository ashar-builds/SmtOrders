using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using SmtOrders.Api.Common.Persistence;

namespace SmtOrders.Api.Tests.Common.Persistence;

[TestClass]
public sealed class DatabaseMigrationExtensionsTests(TestContext testContext)
{
    private readonly IDatabaseMigrator migrator = Substitute.For<IDatabaseMigrator>();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task ApplyDevelopmentMigrationsAsync_InDevelopment_AppliesMigrationsOnce()
    {
        using var host = BuildHost(Environments.Development, migrateOnStartup: null);

        await host.ApplyDevelopmentMigrationsAsync(CancellationToken);

        await migrator.Received(1).MigrateAsync(CancellationToken);
    }

    [TestMethod]
    public async Task ApplyDevelopmentMigrationsAsync_InDevelopmentWithTheSwitchOn_AppliesMigrations()
    {
        using var host = BuildHost(Environments.Development, migrateOnStartup: true);

        await host.ApplyDevelopmentMigrationsAsync(CancellationToken);

        await migrator.Received(1).MigrateAsync(CancellationToken);
    }

    [TestMethod]
    public async Task ApplyDevelopmentMigrationsAsync_InDevelopmentWithTheSwitchOff_DoesNothing()
    {
        using var host = BuildHost(Environments.Development, migrateOnStartup: false);

        await host.ApplyDevelopmentMigrationsAsync(CancellationToken);

        await migrator.DidNotReceive().MigrateAsync(Arg.Any<CancellationToken>());
    }

    [TestMethod]
    [DataRow("Production")]
    [DataRow("Staging")]
    [DataRow("Testing")]
    public async Task ApplyDevelopmentMigrationsAsync_OutsideDevelopment_DoesNothingEvenWithTheSwitchOn(string environment)
    {
        using var host = BuildHost(environment, migrateOnStartup: true);

        await host.ApplyDevelopmentMigrationsAsync(CancellationToken);

        await migrator.DidNotReceive().MigrateAsync(Arg.Any<CancellationToken>());
    }

    [TestMethod]
    public async Task ApplyDevelopmentMigrationsAsync_WhenTheMigrationFails_TheExceptionReachesTheCaller()
    {
        migrator.MigrateAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException(new InvalidOperationException("migration failed")));
        using var host = BuildHost(Environments.Development, migrateOnStartup: null);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => host.ApplyDevelopmentMigrationsAsync(CancellationToken));

        Assert.AreEqual("migration failed", exception.Message);
    }

    [TestMethod]
    public async Task ApplyDevelopmentMigrationsAsync_UsesAScopedMigratorThatIsDisposedAfterwards()
    {
        var disposals = 0;
        using var host = BuildHost(Environments.Development, migrateOnStartup: null, configureServices: services =>
            services.AddScoped<IDatabaseMigrator>(_ => new TrackingMigrator(() => disposals++)));

        await host.ApplyDevelopmentMigrationsAsync(CancellationToken);

        Assert.AreEqual(1, disposals);
    }

    private IHost BuildHost(string environment, bool? migrateOnStartup, Action<IServiceCollection>? configureServices = null)
    {
        var settings = new Dictionary<string, string?> { ["Database:ConnectionString"] = "Server=.;Database=Unused" };

        if (migrateOnStartup is { } value)
        {
            settings["Database:MigrateOnStartup"] = value.ToString();
        }

        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = environment });
        builder.Configuration.AddInMemoryCollection(settings);
        builder.Services.AddPersistence(builder.Configuration);
        builder.Services.AddScoped(_ => migrator);
        configureServices?.Invoke(builder.Services);
        return builder.Build();
    }

    private sealed class TrackingMigrator(Action onDispose) : IDatabaseMigrator, IDisposable
    {
        public Task MigrateAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public void Dispose() => onDispose();
    }
}
