using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Contracts.Orders;

namespace SmtOrders.Api.Features.Orders;

internal static class OrderMapping
{
    public static OrderResponse ToResponse(this Order order) =>
        new(
            order.Id,
            order.Description,
            order.OrderDate,
            order.Boards.Select(board => board.ToResponse()).ToList());
}
