using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Features.Boards;

internal static class BoardErrors
{
    public static NotFoundError NotFound(Guid id) => new($"Board {id} was not found.");

    public static NotFoundError NotFound(IReadOnlyList<Guid> ids) =>
        new($"Boards were not found: {string.Join(", ", ids)}.");

    public static ConflictError InUse(Board board) => new(
        "The board cannot be deleted because it is used by orders.",
        board.Orders.Select(order => $"Order {order.Id} ('{order.Description}') uses this board.").ToList());
}
