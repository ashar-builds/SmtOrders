using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Tests.Support;

/// <summary>
/// SQLite cannot sort by a DateTimeOffset. For the tests the value is stored as text that sorts by the instant and keeps the offset.
/// </summary>
internal sealed class SqliteModelCustomizer(ModelCustomizerDependencies dependencies) : ModelCustomizer(dependencies)
{
    public override void Customize(ModelBuilder modelBuilder, DbContext context)
    {
        base.Customize(modelBuilder, context);

        modelBuilder.Entity<Order>().Property(order => order.OrderDate).HasConversion(value => ToText(value), text => FromText(text));
    }

    private static string ToText(DateTimeOffset value) =>
        string.Create(CultureInfo.InvariantCulture, $"{value.UtcTicks:D19}|{(int)value.Offset.TotalMinutes}");

    private static DateTimeOffset FromText(string text)
    {
        var parts = text.Split('|');
        var offset = TimeSpan.FromMinutes(int.Parse(parts[1], CultureInfo.InvariantCulture));
        var instant = new DateTimeOffset(long.Parse(parts[0], CultureInfo.InvariantCulture), TimeSpan.Zero);

        return instant.ToOffset(offset);
    }
}
