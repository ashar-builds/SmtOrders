using Microsoft.EntityFrameworkCore;

namespace SmtOrders.Api.Common.Persistence;

public sealed partial class DatabaseMigrator(AppDbContext context, ILogger<DatabaseMigrator> logger) : IDatabaseMigrator
{
    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        var pending = (await context.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();

        if (pending.Count == 0)
        {
            LogUpToDate();
            return;
        }

        LogApplying(pending.Count, pending);
        await context.Database.MigrateAsync(cancellationToken);
        LogApplied(pending.Count);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "The database schema is up to date")]
    private partial void LogUpToDate();

    [LoggerMessage(Level = LogLevel.Information, Message = "Applying {Count} pending migrations: {Migrations}")]
    private partial void LogApplying(int count, IReadOnlyList<string> migrations);

    [LoggerMessage(Level = LogLevel.Information, Message = "Applied {Count} migrations")]
    private partial void LogApplied(int count);
}
