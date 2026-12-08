using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using SmtOrders.Api.Common.Health;
using SmtOrders.Api.Common.Persistence;

namespace SmtOrders.Api.Tests.Common.Health;

[TestClass]
public sealed class DatabaseHealthCheckTests(TestContext testContext)
{
    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task CheckHealthAsync_WithAReachableDatabase_IsHealthy()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        await using var database = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);

        var result = await new DatabaseHealthCheck(database).CheckHealthAsync(new HealthCheckContext(), CancellationToken);

        Assert.AreEqual(HealthStatus.Healthy, result.Status);
    }

    [TestMethod]
    public async Task CheckHealthAsync_WithAnUnreachableDatabase_IsUnhealthyWithoutConnectionDetails()
    {
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "missing.db");
        await using var database = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={missing};Mode=ReadOnly").Options);

        var result = await new DatabaseHealthCheck(database).CheckHealthAsync(new HealthCheckContext(), CancellationToken);

        Assert.AreEqual(HealthStatus.Unhealthy, result.Status);
        Assert.DoesNotContain(missing, result.Description!);
        Assert.IsNotNull(result.Exception);
    }
}
