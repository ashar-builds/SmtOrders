using Microsoft.Extensions.Options;
using SmtOrders.Api.Common.Options;

namespace SmtOrders.Api.Common.Persistence;

public static class DatabaseMigrationExtensions
{
    public static async Task ApplyDevelopmentMigrationsAsync(this IHost host, CancellationToken cancellationToken = default)
    {
        var environment = host.Services.GetRequiredService<IHostEnvironment>();
        var options = host.Services.GetRequiredService<IOptions<DatabaseOptions>>().Value;

        if (!environment.IsDevelopment() || !options.MigrateOnStartup)
        {
            return;
        }

        await using var scope = host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IDatabaseMigrator>().MigrateAsync(cancellationToken);
    }
}
