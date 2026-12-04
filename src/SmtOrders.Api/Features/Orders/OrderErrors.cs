using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Features.Orders;

internal static class OrderErrors
{
    public static NotFoundError NotFound(Guid id) => new($"Order {id} was not found.");

    public static ConflictError HasBoards(Order order) => new(
        "The order cannot be deleted because boards are associated with it.",
        order.Boards.Select(board => $"Board {board.Id} ('{board.Description}') is part of this order.").ToList());
}
