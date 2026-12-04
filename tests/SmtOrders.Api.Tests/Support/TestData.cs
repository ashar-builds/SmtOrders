using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Tests.Support;

internal static class TestData
{
    public static Order NewOrder(string description = "Order") => new()
    {
        Description = description,
        OrderDate = new DateTimeOffset(2026, 12, 4, 8, 0, 0, TimeSpan.Zero),
    };

    public static Board NewBoard(Guid orderId, string description = "Board") => new()
    {
        OrderId = orderId,
        Description = description,
        Length = 100.5m,
        Width = 50.25m,
    };

    public static Component NewComponent(Guid boardId, string description = "Component", int quantity = 10) => new()
    {
        BoardId = boardId,
        Description = description,
        Quantity = quantity,
    };
}
