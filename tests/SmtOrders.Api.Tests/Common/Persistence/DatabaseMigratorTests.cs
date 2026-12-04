using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using SmtOrders.Api.Common.Persistence;

namespace SmtOrders.Api.Tests.Common.Persistence;

[TestClass]
public sealed class DatabaseMigratorTests(TestContext testContext) : IDisposable
{
    private const string MigrationId = "20000101000000_CreateProbe";

    private readonly SqliteConnection connection = OpenConnection();

    private readonly FakeLogger<DatabaseMigrator> logger = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    public void Dispose() => connection.Dispose();

    [TestMethod]
    public async Task MigrateAsync_WithAPendingMigration_AppliesItAndLogsBothSteps()
    {
        await using var context = CreateContext();

        await new DatabaseMigrator(context, logger).MigrateAsync(CancellationToken);

        Assert.Contains(MigrationId, await context.Database.GetAppliedMigrationsAsync(CancellationToken));
        Assert.AreEqual(1, await ProbeTableCountAsync());
        var messages = logger.Collector.GetSnapshot().Select(record => record.Message).ToList();
        Assert.IsTrue(messages.Any(message => message.StartsWith("Applying 1 pending migrations", StringComparison.Ordinal) && message.Contains(MigrationId, StringComparison.Ordinal)));
        Assert.IsTrue(messages.Any(message => message.StartsWith("Applied 1 migrations", StringComparison.Ordinal)));
        Assert.IsTrue(logger.Collector.GetSnapshot().All(record => record.Level == LogLevel.Information));
    }

    [TestMethod]
    public async Task MigrateAsync_WhenNothingIsPending_LogsThatTheSchemaIsUpToDate()
    {
        await using (var first = CreateContext())
        {
            await new DatabaseMigrator(first, new FakeLogger<DatabaseMigrator>()).MigrateAsync(CancellationToken);
        }

        await using var second = CreateContext();
        await new DatabaseMigrator(second, logger).MigrateAsync(CancellationToken);

        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot());
        Assert.AreEqual("The database schema is up to date", record.Message);
        Assert.AreEqual(1, (await second.Database.GetAppliedMigrationsAsync(CancellationToken)).Count());
    }

    [TestMethod]
    public async Task MigrateAsync_RunTwice_DoesNotApplyTheMigrationAgain()
    {
        await using var context = CreateContext();
        var migrator = new DatabaseMigrator(context, logger);

        await migrator.MigrateAsync(CancellationToken);
        await migrator.MigrateAsync(CancellationToken);

        Assert.AreEqual(1, (await context.Database.GetAppliedMigrationsAsync(CancellationToken)).Count());
        Assert.AreEqual(1, logger.Collector.GetSnapshot().Count(record => record.Message.StartsWith("Applying", StringComparison.Ordinal)));
    }

    private static SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        return connection;
    }

    private AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection, sqlite => sqlite.MigrationsAssembly(typeof(DatabaseMigratorTests).Assembly.FullName))
            .ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.PendingModelChangesWarning))
            .Options);

    private async Task<long> ProbeTableCountAsync()
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'Probe'";
        return (long)(await command.ExecuteScalarAsync(CancellationToken))!;
    }

    [DbContext(typeof(AppDbContext))]
    [Migration(MigrationId)]
    public sealed class CreateProbeMigration : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder) =>
            migrationBuilder.CreateTable(
                name: "Probe",
                columns: table => new { Id = table.Column<int>(type: "INTEGER", nullable: false) },
                constraints: table => table.PrimaryKey("PK_Probe", probe => probe.Id));

        protected override void Down(MigrationBuilder migrationBuilder) =>
            migrationBuilder.DropTable(name: "Probe");
    }
}
