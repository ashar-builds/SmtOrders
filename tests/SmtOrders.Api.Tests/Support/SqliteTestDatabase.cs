using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using SmtOrders.Api.Common.Persistence;

namespace SmtOrders.Api.Tests.Support;

internal sealed class SqliteTestDatabase : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:;Foreign Keys=True");

    public SqliteTestDatabase()
    {
        connection.Open();
        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).ReplaceService<IModelCustomizer, SqliteModelCustomizer>().Options);

    public void Dispose() => connection.Dispose();
}
