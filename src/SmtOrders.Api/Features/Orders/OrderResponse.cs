using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;

namespace SmtOrders.Api.Features.Orders;

/// <summary>An order together with its boards and their components.</summary>
/// <param name="Id">The identifier of the order.</param>
/// <param name="Description">The description of the order.</param>
/// <param name="OrderDate">The date and time at which the order was placed.</param>
/// <param name="Boards">The boards included in the order.</param>
public sealed record OrderResponse(
    Guid Id,
    string Description,
    DateTimeOffset OrderDate,
    IReadOnlyList<BoardResponse> Boards);

internal static class OrderMapping
{
    public static OrderResponse ToResponse(this Order order) =>
        new(
            order.Id,
            order.Description,
            order.OrderDate,
            order.Boards.Select(board => board.ToResponse()).ToList());
}
