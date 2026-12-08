using Microsoft.Extensions.Options;
using SmtOrders.Api.Common.Options;

namespace SmtOrders.Api.Common.Persistence;

public static partial class DatabaseMigrationExtensions
{
    public static async Task ApplyDevelopmentMigrationsAsync(this IHost host, CancellationToken cancellationToken = default)
    {
        var environment = host.Services.GetRequiredService<IHostEnvironment>();
        var options = host.Services.GetRequiredService<IOptions<DatabaseOptions>>().Value;

        if (!environment.IsDevelopment() || !options.MigrateOnStartup)
        {
            var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseMigrationExtensions).FullName!);
            LogSkipped(logger, environment.EnvironmentName, options.MigrateOnStartup);
            return;
        }

        await using var scope = host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IDatabaseMigrator>().MigrateAsync(cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Automatic database migration skipped (environment {Environment}, MigrateOnStartup {MigrateOnStartup})")]
    private static partial void LogSkipped(ILogger logger, string environment, bool migrateOnStartup);
}
