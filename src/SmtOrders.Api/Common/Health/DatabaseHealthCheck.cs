using Microsoft.Extensions.Diagnostics.HealthChecks;
using SmtOrders.Api.Common.Persistence;

namespace SmtOrders.Api.Common.Health;

public sealed class DatabaseHealthCheck(AppDbContext database) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await database.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy("The database can be reached.")
            : HealthCheckResult.Unhealthy("The database cannot be reached.");
}
