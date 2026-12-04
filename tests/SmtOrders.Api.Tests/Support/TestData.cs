using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Tests.Support;

internal static class TestData
{
    public static Component NewComponent(string description = "Component", int quantity = 10) => new()
    {
        Description = description,
        Quantity = quantity,
    };

    public static Board NewBoard(string description = "Board", params Component[] components)
    {
        var board = new Board { Description = description, Length = 100.5m, Width = 50.25m };

        foreach (var component in components)
        {
            board.Components.Add(component);
            component.Boards.Add(board);
        }

        return board;
    }

    public static Order NewOrder(string description = "Order", params Board[] boards)
    {
        var order = new Order
        {
            Description = description,
            OrderDate = new DateTimeOffset(2026, 12, 4, 8, 0, 0, TimeSpan.Zero),
        };

        foreach (var board in boards)
        {
            order.Boards.Add(board);
            board.Orders.Add(order);
        }

        return order;
    }
}
